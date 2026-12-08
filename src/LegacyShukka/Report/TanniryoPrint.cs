using System.Drawing.Printing;
using System.Globalization;

namespace LegacyShukka.Report
{
    /// <summary>
    /// 単位量計量印字記録の描画（PrintDocument）。
    /// A4 縦、1出荷 1ページ（行が入らない伝票は2ページ以上）。渡された計算結果の順（出荷No 順）に印字する。
    /// 位置の計算は TanniryoLayout、表の部分の描画は TanniryoPrint.Hyo.cs
    /// </summary>
    public sealed partial class TanniryoPrint : IDisposable
    {
        /// <summary>帳票のフォント（等幅）</summary>
        public const string FONT_MEI = "MS Gothic";

        /// <summary>帳票のタイトル</summary>
        public const string TITLE = "単位量計量印字記録";

        /// <summary>表の外枠と列見出しの下の線の太さ</summary>
        private const float WAKU_HABA = 1.2f;
        /// <summary>ブロックの区切りと欄の区切りの線の太さ</summary>
        private const float SEN_HABA = 0.6f;
        /// <summary>ブロックの中の行の区切り（点線）の太さ</summary>
        private const float TENSEN_HABA = 0.4f;

        /// <summary>2ページ目からのタイトルに添える文字</summary>
        private const string TSUZUKI = "（つづき）";

        private readonly IReadOnlyList<TanniryoKekka> _kekkaList;
        private readonly string _kaishaMei;
        private readonly bool _isKijunInji;

        /// <summary>伝票ごとのページ数（A4 縦で計算した値）</summary>
        private readonly IReadOnlyList<int> _kekkaPageSu;

        /// <summary>次に印字する伝票（0 始まり）</summary>
        private int _kekkaIndex;
        /// <summary>次に印字する、伝票の中のページ（0 始まり）</summary>
        private int _kekkaPage;
        /// <summary>次に印字するページの通し番号（1 始まり）</summary>
        private int _pageNo;

        /// <summary>印刷・プレビューに使う PrintDocument</summary>
        public PrintDocument Document { get; }

        /// <summary>全ページ数（伝票ごとのページ数の合計。行が1ページに入らない伝票は2ページ以上）</summary>
        public int PageSu => _kekkaPageSu.Sum();

        /// <summary>
        /// 印字の準備をする
        /// </summary>
        /// <param name="kekkaList">1ページ分ずつの計算結果（出荷No 順）</param>
        /// <param name="kaishaMei">会社名（右上に印字）</param>
        /// <param name="isKijunInji">true: 合否判定基準の行を印字する</param>
        public TanniryoPrint(IReadOnlyList<TanniryoKekka> kekkaList, string kaishaMei, bool isKijunInji)
        {
            ArgumentNullException.ThrowIfNull(kekkaList);
            _kekkaList = kekkaList;
            _kaishaMei = kaishaMei ?? "";
            _isKijunInji = isKijunInji;
            _kekkaPageSu = kekkaList
                .Select(k => TanniryoLayout.KeisanA4(GetInjiGyo(k, isKijunInji), k.HyojiRetsu, TanniryoCalc.KEISAN_SHIKI.Count).PageSu)
                .ToList();

            Document = new PrintDocument { DocumentName = TITLE };
            Document.DefaultPageSettings.Landscape = false;
            Document.BeginPrint += Document_BeginPrint;
            Document.QueryPageSettings += Document_QueryPageSettings;
            Document.PrintPage += Document_PrintPage;
        }

        public void Dispose()
        {
            Document.BeginPrint -= Document_BeginPrint;
            Document.QueryPageSettings -= Document_QueryPageSettings;
            Document.PrintPage -= Document_PrintPage;
            Document.Dispose();
        }

        /// <summary>
        /// 印字する行を返す。合否判定基準を印字しないときは、その行を除く
        /// </summary>
        public static IReadOnlyList<TanniryoInjiGyo> GetInjiGyo(TanniryoKekka kekka, bool isKijunInji)
        {
            ArgumentNullException.ThrowIfNull(kekka);
            return kekka.ToInjiGyo()
                .Where(g => isKijunInji || g.Shubetsu != TanniryoGyoShubetsu.HanteiKijun)
                .ToList();
        }

        // ============================================================
        // PrintDocument のイベント
        // ============================================================

        private void Document_BeginPrint(object? sender, PrintEventArgs e)
        {
            // プレビューと印刷のたびに1ページ目から
            _kekkaIndex = 0;
            _kekkaPage = 0;
            _pageNo = 1;
            if (_kekkaList.Count == 0)
            {
                e.Cancel = true;
            }
        }

        private void Document_QueryPageSettings(object? sender, QueryPageSettingsEventArgs e)
        {
            // 印刷ダイアログでプリンターを変えても A4 縦にする
            e.PageSettings.Landscape = false;
            ChohyoHojo.SetYoshi(e.PageSettings, PaperKind.A4);
        }

        private void Document_PrintPage(object? sender, PrintPageEventArgs e)
        {
            if (_kekkaIndex >= _kekkaList.Count || e.Graphics == null)
            {
                e.HasMorePages = false;
                return;
            }

            // プリンターでは原点が印刷できる範囲の左上になるので、紙の左上に戻す（プレビューは紙の左上が原点）
            ChohyoHojo.HoseiGenten(Document, e);

            int pageSu = DrawPage(e.Graphics, e.PageBounds, _kekkaList[_kekkaIndex], _pageNo, _kekkaPage);
            _pageNo++;
            _kekkaPage++;
            if (_kekkaPage >= pageSu)
            {
                _kekkaIndex++;
                _kekkaPage = 0;
            }
            e.HasMorePages = _kekkaIndex < _kekkaList.Count;
        }

        // ============================================================
        // 1ページの描画
        // ============================================================

        /// <summary>
        /// 1ページを描く。Graphics の単位は 1/100 インチにしておくこと
        /// （PrintDocument の Graphics は既定でそうなっている。Bitmap に描くときは PageUnit = Inch、PageScale = 0.01）
        /// </summary>
        /// <param name="g">描く先</param>
        /// <param name="kami">紙全体の矩形（1/100 インチ）</param>
        /// <param name="kekka">1出荷分の計算結果</param>
        /// <param name="pageNo">ページ番号（通し番号。1 始まり）</param>
        /// <param name="kekkaPage">その伝票の中の何ページ目を描くか（0 始まり）</param>
        /// <returns>その伝票のページ数</returns>
        public int DrawPage(Graphics g, RectangleF kami, TanniryoKekka kekka, int pageNo, int kekkaPage = 0)
        {
            ArgumentNullException.ThrowIfNull(g);
            ArgumentNullException.ThrowIfNull(kekka);

            IReadOnlyList<TanniryoInjiGyo> gyo = GetInjiGyo(kekka, _isKijunInji);
            IReadOnlyList<TanniryoRetsuJoho> retsu = kekka.HyojiRetsu;
            TanniryoLayout layout = TanniryoLayout.Keisan(kami, gyo, retsu, TanniryoCalc.KEISAN_SHIKI.Count);
            using var fonts = new FontSet(layout.HonbunFontSize, layout.RetsuMidashiFontSize);

            DrawTitle(g, layout, fonts, pageNo, kekkaPage > 0);
            DrawHeader(g, layout, fonts, kekka);
            // 計算式の説明だけのページには表を描かない
            if (kekkaPage < layout.HyoPageSu)
            {
                DrawRetsuMidashi(g, layout, fonts, retsu);
                DrawHyo(g, layout, fonts, gyo, kekka.KetsugoHani, kekkaPage);
                DrawKeisen(g, layout, gyo, kekka.KetsugoHani, kekkaPage);
            }
            if (kekkaPage == layout.ShikiPageNo)
            {
                DrawShiki(g, layout, fonts);
            }
            return layout.PageSu;
        }

        /// <summary>
        /// 計算式の説明（行の見出しの記号で書いた式）。見出し「計算式」の下に、説明を上から順に2列に分けて書く
        /// </summary>
        private static void DrawShiki(Graphics g, TanniryoLayout layout, FontSet fonts)
        {
            RectangleF r = layout.ShikiRect;
            DrawMoji(g, "計算式", fonts.Shiki, new RectangleF(r.Left, r.Top, r.Width, TanniryoLayout.SHIKI_MIDASHI_TAKASA), StringAlignment.Near);
            IReadOnlyList<string> shiki = TanniryoCalc.KEISAN_SHIKI;
            int gyoSu = (shiki.Count + TanniryoLayout.SHIKI_RETSU_SU - 1) / TanniryoLayout.SHIKI_RETSU_SU;
            float haba = r.Width / TanniryoLayout.SHIKI_RETSU_SU;
            for (int i = 0; i < shiki.Count; i++)
            {
                float x = r.Left + haba * (i / gyoSu) + TanniryoLayout.SERU_YOHAKU;
                float y = r.Top + TanniryoLayout.SHIKI_MIDASHI_TAKASA + TanniryoLayout.SHIKI_GYO_TAKASA * (i % gyoSu);
                DrawMoji(g, shiki[i], fonts.Shiki, new RectangleF(x, y, haba - TanniryoLayout.SERU_YOHAKU * 2, TanniryoLayout.SHIKI_GYO_TAKASA),
                    StringAlignment.Near);
            }
        }

        /// <summary>タイトル（中央）、ページと会社名（右上）。伝票の2ページ目からはタイトルに「（つづき）」を添える</summary>
        private void DrawTitle(Graphics g, TanniryoLayout layout, FontSet fonts, int pageNo, bool isTsuzuki)
        {
            RectangleF r = layout.TitleRect;
            DrawMoji(g, TITLE + (isTsuzuki ? TSUZUKI : ""), fonts.Title, r, StringAlignment.Center);

            float han = r.Height / 2f;
            var pageRect = new RectangleF(r.Left, r.Top, r.Width, han);
            var kaishaRect = new RectangleF(r.Left, r.Top + han, r.Width, han);
            DrawMoji(g, "P. " + pageNo.ToString(CultureInfo.InvariantCulture), fonts.Header, pageRect, StringAlignment.Far);
            DrawMoji(g, _kaishaMei, fonts.Header, kaishaRect, StringAlignment.Far);
        }

        /// <summary>
        /// ヘッダーの項目（4行）。位置は紙面の中の幅に対する割合（左端、右端）と行。
        /// 出荷No は出荷No-枝番、伝票No はその予定の累計台数の数字（累計台数は伝票No と同じ値なので別の欄にしない）。
        /// 「時刻」はバッチごとの計量時刻を並べる
        /// </summary>
        internal static (float Hidari, float Migi, int Gyo, string Mei, string? Atai)[] GetHeaderKomoku(TanniryoKekka kekka)
        {
            TanniryoHeader h = kekka.Header;
            return new (float Hidari, float Migi, int Gyo, string Mei, string? Atai)[]
            {
                (0f, 0.25f, 0, "出荷日付", FormatHizuke(h.ShukkaBi)),
                (0.25f, 0.75f, 0, "施工者名", h.SekoshaMei),
                (0.75f, 1f, 0, "配合番号", h.HaigoNo),
                (0f, 0.25f, 1, "出荷No", h.ShukkaNo),
                (0.25f, 0.75f, 1, "現 場 名", h.GenbaMei),
                (0.75f, 1f, 1, "呼 び 方", h.Yobikata),
                (0f, 0.25f, 2, "伝票No", h.DenpyoNo),
                (0.25f, 0.5f, 2, "車    番", h.ShaBan),
                (0.5f, 0.75f, 2, "製 造 量", TanniryoCalc.FormatSuchi(h.SeizoRyo, 2)),
                (0.75f, 1f, 2, "容積割増", TanniryoCalc.FormatSuchi(h.YosekiWarimashi, 3)),
                (0.25f, 0.5f, 3, "発 時 刻", h.HatsuJikoku),
                (0.5f, 1f, 3, "時    刻", string.Join("  ", kekka.BatchJikoku)),
            };
        }

        /// <summary>
        /// ヘッダー（GetHeaderKomoku の項目）。項目名を左、値をその右に書く
        /// </summary>
        private static void DrawHeader(Graphics g, TanniryoLayout layout, FontSet fonts, TanniryoKekka kekka)
        {
            foreach (var k in GetHeaderKomoku(kekka))
            {
                RectangleF r = layout.GetHeaderKomoku(k.Hidari, k.Migi, k.Gyo);
                var meiRect = new RectangleF(r.Left, r.Top, HEADER_KOMOKU_HABA, r.Height);
                var ataiRect = RectangleF.FromLTRB(meiRect.Right, r.Top, r.Right - TanniryoLayout.SERU_YOHAKU, r.Bottom);
                DrawMoji(g, k.Mei, fonts.Header, meiRect, StringAlignment.Near);
                DrawMoji(g, k.Atai, fonts.Header, ataiRect, StringAlignment.Near);
            }
        }

        /// <summary>ヘッダーの項目名の幅</summary>
        private const float HEADER_KOMOKU_HABA = 56f;

        /// <summary>yyyy-MM-dd を yyyy/MM/dd にする。日付でなければそのまま</summary>
        private static string FormatHizuke(string hizuke)
        {
            if (DateTime.TryParseExact(hizuke, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
            {
                return d.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
            }
            return hizuke;
        }

        /// <summary>
        /// 列見出し。左の欄は「材料」「単位」「バッチ」、材料の列は材料の名前（例: 細骨材①）とその下にビン記号（例: S1）
        /// </summary>
        private static void DrawRetsuMidashi(Graphics g, TanniryoLayout layout, FontSet fonts, IReadOnlyList<TanniryoRetsuJoho> retsu)
        {
            RectangleF m = layout.MidashiRect;
            DrawMoji(g, "材料", fonts.Honbun, RectangleF.FromLTRB(m.Left, m.Top, layout.TanniX, m.Bottom), StringAlignment.Center);
            DrawMoji(g, "単位", fonts.Honbun, RectangleF.FromLTRB(layout.TanniX, m.Top, layout.BatchX, m.Bottom), StringAlignment.Center, 0f);
            DrawMoji(g, "ﾊﾞｯﾁ", fonts.Honbun, RectangleF.FromLTRB(layout.BatchX, m.Top, layout.RetsuX.FirstOrDefault(layout.HyoRight), m.Bottom),
                StringAlignment.Center, 0f);
            for (int i = 0; i < retsu.Count && i < layout.RetsuX.Count; i++)
            {
                // 見積りより実際の幅が広いときも隣の列に出さないように、表の文字の下限を使わずに縮める
                DrawMoji(g, retsu[i].Midashi, fonts.Midashi, layout.GetRetsuMidashiSeru(i, 0), StringAlignment.Center, 0f);
                DrawMoji(g, retsu[i].BinKigo, fonts.Midashi, layout.GetRetsuMidashiSeru(i, 1), StringAlignment.Center, 0f);
            }
        }

        // ============================================================
        // 文字の描画の補助
        // ============================================================

        /// <summary>
        /// 矩形の中に1行で文字を書く（縦は中央）。幅に入らないときは文字を小さくして入れる（表の文字の下限まで）
        /// </summary>
        /// <returns>書いた文字の幅（何も書かなかったときは 0）</returns>
        private static float DrawMoji(Graphics g, string? moji, Font font, RectangleF rect, StringAlignment yoko)
        {
            return DrawMoji(g, moji, font, rect, yoko, TanniryoLayout.HONBUN_FONT_SIZE_MIN);
        }

        /// <summary>
        /// 矩形の中に1行で文字を書く（縦は中央）。幅に入らないときは文字を小さくして入れる（minSize ポイントまで）
        /// </summary>
        /// <returns>書いた文字の幅（何も書かなかったときは 0）</returns>
        private static float DrawMoji(Graphics g, string? moji, Font font, RectangleF rect, StringAlignment yoko, float minSize)
        {
            return ChohyoHojo.DrawMoji(g, moji, font, rect, yoko, minSize);
        }

        /// <summary>
        /// 1ページで使うフォントのまとまり
        /// </summary>
        private sealed class FontSet : IDisposable
        {
            public Font Title { get; } = new Font(FONT_MEI, TanniryoLayout.TITLE_FONT_SIZE, FontStyle.Regular, GraphicsUnit.Point);
            public Font Header { get; } = new Font(FONT_MEI, TanniryoLayout.HEADER_FONT_SIZE, FontStyle.Regular, GraphicsUnit.Point);
            /// <summary>計算式の説明</summary>
            public Font Shiki { get; } = new Font(FONT_MEI, TanniryoLayout.SHIKI_FONT_SIZE, FontStyle.Regular, GraphicsUnit.Point);
            public Font Honbun { get; }
            public Font HonbunBold { get; }
            /// <summary>列見出し（材料の名前とビン記号）</summary>
            public Font Midashi { get; }

            public FontSet(float honbunSize, float midashiSize)
            {
                Honbun = new Font(FONT_MEI, honbunSize, FontStyle.Regular, GraphicsUnit.Point);
                HonbunBold = new Font(FONT_MEI, honbunSize, FontStyle.Bold, GraphicsUnit.Point);
                Midashi = new Font(FONT_MEI, midashiSize, FontStyle.Regular, GraphicsUnit.Point);
            }

            public void Dispose()
            {
                Title.Dispose();
                Header.Dispose();
                Shiki.Dispose();
                Honbun.Dispose();
                HonbunBold.Dispose();
                Midashi.Dispose();
            }
        }
    }
}
