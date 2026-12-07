using System.Drawing.Printing;
using System.Globalization;

namespace LegacyShukka.Report
{
    /// <summary>
    /// 単位量計量印字記録の描画（PrintDocument）。
    /// A4 横、1出荷 1ページ。渡された計算結果の順（出荷No 順）に印字する。
    /// 位置の計算は TanniryoLayout、表の部分の描画は TanniryoPrint.Hyo.cs
    /// </summary>
    public sealed partial class TanniryoPrint : IDisposable
    {
        /// <summary>帳票のフォント（等幅）</summary>
        public const string FONT_MEI = "MS Gothic";

        /// <summary>帳票のタイトル</summary>
        public const string TITLE = "単位量計量印字記録";

        /// <summary>実線の太さ</summary>
        private const float JISSEN_HABA = 1.2f;
        /// <summary>点線の太さ</summary>
        private const float TENSEN_HABA = 0.8f;

        private readonly IReadOnlyList<TanniryoKekka> _kekkaList;
        private readonly string _kaishaMei;
        private readonly bool _isKijunInji;

        /// <summary>次に印字するページ（0 始まり）</summary>
        private int _pageIndex;

        /// <summary>印刷・プレビューに使う PrintDocument</summary>
        public PrintDocument Document { get; }

        /// <summary>全ページ数（＝出荷の件数）</summary>
        public int PageSu => _kekkaList.Count;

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

            Document = new PrintDocument { DocumentName = TITLE };
            Document.DefaultPageSettings.Landscape = true;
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
            _pageIndex = 0;
            if (_kekkaList.Count == 0)
            {
                e.Cancel = true;
            }
        }

        private void Document_QueryPageSettings(object? sender, QueryPageSettingsEventArgs e)
        {
            // 印刷ダイアログでプリンターを変えても A4 横にする
            e.PageSettings.Landscape = true;
            ChohyoHojo.SetYoshi(e.PageSettings, PaperKind.A4);
        }

        private void Document_PrintPage(object? sender, PrintPageEventArgs e)
        {
            if (_pageIndex >= _kekkaList.Count || e.Graphics == null)
            {
                e.HasMorePages = false;
                return;
            }

            // プリンターでは原点が印刷できる範囲の左上になるので、紙の左上に戻す（プレビューは紙の左上が原点）
            ChohyoHojo.HoseiGenten(Document, e);

            DrawPage(e.Graphics, e.PageBounds, _kekkaList[_pageIndex], _pageIndex + 1);
            _pageIndex++;
            e.HasMorePages = _pageIndex < _kekkaList.Count;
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
        /// <param name="pageNo">ページ番号（1 始まり）</param>
        public void DrawPage(Graphics g, RectangleF kami, TanniryoKekka kekka, int pageNo)
        {
            ArgumentNullException.ThrowIfNull(g);
            ArgumentNullException.ThrowIfNull(kekka);

            IReadOnlyList<TanniryoInjiGyo> gyo = GetInjiGyo(kekka, _isKijunInji);
            TanniryoLayout layout = TanniryoLayout.Keisan(kami, gyo, kekka.Retsu);
            using var fonts = new FontSet(layout.HonbunFontSize);

            DrawTitle(g, layout, fonts, pageNo);
            DrawHeader(g, layout, fonts, kekka.Header);
            DrawRetsuMidashi(g, layout, fonts);
            DrawHyo(g, layout, fonts, gyo);
            DrawKeisen(g, layout);
        }

        /// <summary>タイトル（中央）、ページと会社名（右上）</summary>
        private void DrawTitle(Graphics g, TanniryoLayout layout, FontSet fonts, int pageNo)
        {
            RectangleF r = layout.TitleRect;
            DrawMoji(g, TITLE, fonts.Title, r, StringAlignment.Center);

            float han = r.Height / 2f;
            var pageRect = new RectangleF(r.Left, r.Top, r.Width, han);
            var kaishaRect = new RectangleF(r.Left, r.Top + han, r.Width, han);
            DrawMoji(g, "P. " + pageNo.ToString(CultureInfo.InvariantCulture), fonts.Header, pageRect, StringAlignment.Far);
            DrawMoji(g, _kaishaMei, fonts.Header, kaishaRect, StringAlignment.Far);
        }

        /// <summary>ヘッダー（出荷日付〜容積割増）。項目名を左、値をその右に書く</summary>
        private static void DrawHeader(Graphics g, TanniryoLayout layout, FontSet fonts, TanniryoHeader h)
        {
            var komoku = new (int Retsu, int Gyo, string Mei, string? Atai)[]
            {
                (0, 0, "出荷日付", FormatHizuke(h.ShukkaBi)),
                (0, 1, "出荷No", h.ShukkaNo),
                (1, 0, "施工者名", h.SekoshaMei),
                (1, 1, "現 場 名", h.GenbaMei),
                (2, 0, "配合番号", h.HaigoNo),
                (2, 1, "呼 び 方", h.Yobikata),
                (3, 0, "車    番", h.ShaBan),
                (3, 1, "製 造 量", TanniryoCalc.FormatSuchi(h.SeizoRyo, 2)),
                (4, 0, "累計台数", h.RuikeiDaisu?.ToString(CultureInfo.InvariantCulture)),
                (4, 1, "発 時 刻", h.HatsuJikoku),
                (5, 1, "容積割増", TanniryoCalc.FormatSuchi(h.YosekiWarimashi, 3)),
            };

            foreach (var k in komoku)
            {
                RectangleF r = layout.GetHeaderKomoku(k.Retsu, k.Gyo);
                var meiRect = new RectangleF(r.Left, r.Top, TanniryoLayout.HEADER_KOMOKU_HABA, r.Height);
                var ataiRect = RectangleF.FromLTRB(meiRect.Right, r.Top, r.Right - TanniryoLayout.SERU_YOHAKU, r.Bottom);
                DrawMoji(g, k.Mei, fonts.Header, meiRect, StringAlignment.Near);
                DrawMoji(g, k.Atai, fonts.Header, ataiRect, StringAlignment.Near);
            }
        }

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
        /// 15列の列見出し（中央）。表の文字とは別に、レイアウトで決めた行と大きさで書く（長い見出しは2行・小さい文字）
        /// </summary>
        private static void DrawRetsuMidashi(Graphics g, TanniryoLayout layout, FontSet fonts)
        {
            for (int i = 0; i < layout.RetsuMidashi.Count && i < layout.RetsuX.Count; i++)
            {
                TanniryoRetsuMidashi midashi = layout.RetsuMidashi[i];
                Font font = fonts.GetMidashi(midashi.FontSize);
                for (int j = 0; j < midashi.Gyo.Count; j++)
                {
                    // 見積りより実際の幅が広いときも隣の列に出さないように、表の文字の下限を使わずに縮める
                    DrawMoji(g, midashi.Gyo[j], font, layout.GetMidashiSeru(i, j, midashi.Gyo.Count), StringAlignment.Center, 0f);
                }
            }
        }

        /// <summary>罫線。ヘッダーの下・列見出しの下・表の下は実線、ブロックの区切りは点線</summary>
        private static void DrawKeisen(Graphics g, TanniryoLayout layout)
        {
            float left = layout.Naka.Left;
            float right = layout.Naka.Right;
            using var jissen = new Pen(Color.Black, JISSEN_HABA);
            using var tensen = new Pen(Color.Black, TENSEN_HABA) { DashPattern = new[] { 2f, 2f } };

            g.DrawLine(jissen, left, layout.MidashiRect.Top, right, layout.MidashiRect.Top);
            g.DrawLine(jissen, left, layout.MidashiRect.Bottom, right, layout.MidashiRect.Bottom);
            foreach (float y in layout.TensenY)
            {
                g.DrawLine(tensen, left, y, right, y);
            }
            g.DrawLine(jissen, left, layout.HyoBottom, right, layout.HyoBottom);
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
            public Font Honbun { get; }
            public Font HonbunBold { get; }

            /// <summary>列見出しのフォント（大きさごとに1つ作って使い回す）</summary>
            private readonly Dictionary<float, Font> _midashi = new();

            public FontSet(float honbunSize)
            {
                Honbun = new Font(FONT_MEI, honbunSize, FontStyle.Regular, GraphicsUnit.Point);
                HonbunBold = new Font(FONT_MEI, honbunSize, FontStyle.Bold, GraphicsUnit.Point);
            }

            /// <summary>列見出しのフォント（size ポイント）</summary>
            public Font GetMidashi(float size)
            {
                if (!_midashi.TryGetValue(size, out Font? font))
                {
                    font = new Font(FONT_MEI, size, FontStyle.Regular, GraphicsUnit.Point);
                    _midashi.Add(size, font);
                }
                return font;
            }

            public void Dispose()
            {
                Title.Dispose();
                Header.Dispose();
                Honbun.Dispose();
                HonbunBold.Dispose();
                foreach (Font font in _midashi.Values)
                {
                    font.Dispose();
                }
            }
        }
    }
}
