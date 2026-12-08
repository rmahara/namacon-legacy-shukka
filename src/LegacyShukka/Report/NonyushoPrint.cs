using System.ComponentModel;
using System.Drawing.Printing;
using LegacyShukka.Common;

namespace LegacyShukka.Report
{
    /// <summary>
    /// PDF 出力の結果
    /// </summary>
    /// <param name="IsSeiko">true: PDF ファイルができた（書き終わって保存先に置いた）</param>
    /// <param name="Message">利用者に見せるメッセージ</param>
    public sealed record NonyushoPdfKekka(bool IsSeiko, string Message);

    /// <summary>
    /// レディーミクストコンクリート納入書の描画（PrintDocument）と PDF 出力。
    /// A5 横、1伝票 1ページ。位置の計算は NonyushoLayout
    /// </summary>
    public sealed class NonyushoPrint : IDisposable
    {
        /// <summary>PDF 出力に使う Windows 標準のプリンター</summary>
        public const string PDF_PRINTER = "Microsoft Print to PDF";

        /// <summary>帳票のフォント（等幅。単位量計量印字記録と同じ）</summary>
        public const string FONT_MEI = TanniryoPrint.FONT_MEI;

        /// <summary>表の外枠などの太線</summary>
        private const float FUTOSEN_HABA = 1.6f;
        /// <summary>枠の罫線</summary>
        private const float KEISEN_HABA = 0.7f;

        /// <summary>PDF ファイルができるのを待つ時間の上限（ミリ秒）と、確かめる間隔</summary>
        private const int PDF_MATSU_MS = 10000;
        private const int PDF_KAKUNIN_MS = 200;

        /// <summary>PDF の拡張子</summary>
        public const string PDF_KAKUCHOSHI = ".pdf";

        /// <summary>出力中の一時ファイルの名前の頭（保存先と同じフォルダに作り、できてから保存先に置き換える）</summary>
        internal const string ICHIJI_FILE_ATAMA = "~nonyusho_";

        private readonly NonyushoData _data;

        /// <summary>印刷・プレビューに使う PrintDocument</summary>
        public PrintDocument Document { get; }

        /// <summary>
        /// 印字の準備をする
        /// </summary>
        /// <param name="data">1伝票分の印字する文字列</param>
        public NonyushoPrint(NonyushoData data)
        {
            ArgumentNullException.ThrowIfNull(data);
            _data = data;
            Document = new PrintDocument { DocumentName = NonyushoLayout.TITLE + "_" + data.DenpyoNo };
            Document.DefaultPageSettings.Landscape = true;
            Document.QueryPageSettings += Document_QueryPageSettings;
            Document.PrintPage += Document_PrintPage;
        }

        public void Dispose()
        {
            Document.QueryPageSettings -= Document_QueryPageSettings;
            Document.PrintPage -= Document_PrintPage;
            Document.Dispose();
        }

        /// <summary>
        /// PDF の初期ファイル名（納入書_{出荷日}_{出荷No-枝番}_{伝票No}.pdf。例: 納入書_2026-12-01_001-01_2.pdf）。
        /// 伝票No は予定ごとに 1 から、出荷No は日ごとに 001 からなので、出荷日と出荷No-枝番を付ける
        /// </summary>
        public static string GetPdfFileMei(DenpyoKey key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return "納入書_" + key.ShukkaBi + "_" + key.Yotei.Bangou + "_" + key.DenpyoNo + ".pdf";
        }

        /// <summary>
        /// PDF として保存してよいパスか（ファイル名の拡張子が .pdf。大文字小文字は区別しない）。
        /// ほかの拡張子（x.bat、shukka.db など）だと、既存のファイルを消したうえ、開くときにその拡張子の既定の動作で実行されるため認めない
        /// </summary>
        public static bool IsPdfPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }
            string fileMei = Path.GetFileName(path);
            // 「x.bat:y.pdf」（代替データストリーム）のような、ファイル名に使えない文字を含む名前は認めない
            if (fileMei.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return false;
            }
            return string.Equals(Path.GetExtension(fileMei), PDF_KAKUCHOSHI, StringComparison.OrdinalIgnoreCase);
        }

        // ============================================================
        // PDF 出力
        // ============================================================

        /// <summary>
        /// 「Microsoft Print to PDF」プリンターで filePath に PDF を書き出す。ファイルを開くのは呼ぶ側
        /// </summary>
        public NonyushoPdfKekka ShutsuryokuPdf(string filePath)
        {
            return ShutsuryokuPdf(filePath, PrinterSettings.InstalledPrinters.Cast<string>());
        }

        /// <summary>
        /// 「Microsoft Print to PDF」プリンターで filePath に PDF を書き出す（入っているプリンターを渡す版。テストで使う）
        /// </summary>
        /// <param name="filePath">保存先</param>
        /// <param name="installedPrinters">この PC に入っているプリンターの名前</param>
        public NonyushoPdfKekka ShutsuryokuPdf(string filePath, IEnumerable<string> installedPrinters)
        {
            return ShutsuryokuPdf(filePath, installedPrinters, InsatsuPdfFile, PDF_MATSU_MS);
        }

        /// <summary>
        /// filePath に PDF を書き出す（印刷の処理と待つ時間を渡す版。テストで使う）
        /// </summary>
        /// <param name="filePath">保存先</param>
        /// <param name="installedPrinters">この PC に入っているプリンターの名前</param>
        /// <param name="insatsu">引数のパスに PDF を書き出す処理（本番は「Microsoft Print to PDF」で印刷する）</param>
        /// <param name="matsuMs">PDF ファイルができるのを待つ時間の上限（ミリ秒）</param>
        internal NonyushoPdfKekka ShutsuryokuPdf(string filePath, IEnumerable<string> installedPrinters, Action<string> insatsu, int matsuMs)
        {
            ArgumentNullException.ThrowIfNull(installedPrinters);
            ArgumentNullException.ThrowIfNull(insatsu);
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return new NonyushoPdfKekka(false, "PDF の保存先を指定してください。");
            }
            // 拡張子が .pdf でなければ、何も消さず何も出力しない
            if (!IsPdfPath(filePath))
            {
                return new NonyushoPdfKekka(false,
                    "PDF の保存先は、拡張子が " + PDF_KAKUCHOSHI + " のファイル名にしてください。\n" + filePath);
            }
            if (!installedPrinters.Contains(PDF_PRINTER, StringComparer.OrdinalIgnoreCase))
            {
                return new NonyushoPdfKekka(false,
                    "この PC には「" + PDF_PRINTER + "」プリンターがないため、PDF を作れません。\n" +
                    "Windows の設定（プリンターとスキャナー、または Windows の機能）で「" + PDF_PRINTER + "」を有効にしてください。");
            }

            string fullPath = Path.GetFullPath(filePath);
            // 同じフォルダの一時ファイル（拡張子 .pdf）に出力し、できてから保存先に置き換える
            // （上書きのとき、失敗しても古い PDF を残すため）
            string ichijiPath = GetIchijiPath(fullPath);
            try
            {
                insatsu(ichijiPath);
            }
            catch (Exception ex) when (ex is InvalidPrinterException || ex is Win32Exception || ex is IOException || ex is UnauthorizedAccessException)
            {
                return new NonyushoPdfKekka(false, "PDF を作れませんでした。\n" + ex.Message + DeleteIchiji(ichijiPath));
            }

            if (!MatsuFile(ichijiPath, matsuMs))
            {
                return new NonyushoPdfKekka(false, "PDF を作れませんでした（ファイルができませんでした）。\n" + fullPath + DeleteIchiji(ichijiPath));
            }
            try
            {
                File.Move(ichijiPath, fullPath, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return new NonyushoPdfKekka(false,
                    "PDF を保存できませんでした（同じ名前のファイルをほかのアプリで開いていないか確かめてください）。\n" +
                    fullPath + "\n" + ex.Message + DeleteIchiji(ichijiPath));
            }
            return new NonyushoPdfKekka(true, "PDF を保存しました。\n" + fullPath);
        }

        /// <summary>出力中の一時ファイルのパス（保存先と同じフォルダ、拡張子 .pdf）</summary>
        private static string GetIchijiPath(string fullPath)
        {
            string folder = Path.GetDirectoryName(fullPath) ?? "";
            return Path.Combine(folder, ICHIJI_FILE_ATAMA + Guid.NewGuid().ToString("N") + PDF_KAKUCHOSHI);
        }

        /// <summary>
        /// 失敗したときに一時ファイルを消す。消せたとき（もともとないとき）は空文字、
        /// 消せなかったとき（スプーラーがまだ書いているなど）は、そのことを知らせる文を返す
        /// </summary>
        private static string DeleteIchiji(string ichijiPath)
        {
            try
            {
                if (File.Exists(ichijiPath))
                {
                    File.Delete(ichijiPath);
                }
                return "";
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return "\n作りかけの一時ファイルを消せませんでした。あとで消してください。\n" + ichijiPath;
            }
        }

        /// <summary>
        /// 「Microsoft Print to PDF」プリンターで path に印刷する（PrinterSettings などは元に戻す）
        /// </summary>
        private void InsatsuPdfFile(string path)
        {
            PrinterSettings moto = Document.PrinterSettings;
            PrintController motoController = Document.PrintController;
            try
            {
                Document.PrinterSettings = new PrinterSettings
                {
                    PrinterName = PDF_PRINTER,
                    PrintToFile = true,
                    PrintFileName = path,
                };
                // 「印刷中」の小さな画面を出さない
                Document.PrintController = new StandardPrintController();
                Document.Print();
            }
            finally
            {
                Document.PrinterSettings = moto;
                Document.PrintController = motoController;
            }
        }

        /// <summary>
        /// プリンターがファイルを書き終わるまで待つ（印刷はスプーラーを通るので、Print から戻った直後はまだないことがある）。
        /// 書き終わったかは、排他で開けて 0 バイトより大きいかで決める（書いている途中は排他で開けない）
        /// </summary>
        private static bool MatsuFile(string path, int matsuMs)
        {
            for (int keika = 0; keika <= matsuMs; keika += PDF_KAKUNIN_MS)
            {
                if (IsKakiowari(path))
                {
                    return true;
                }
                Thread.Sleep(PDF_KAKUNIN_MS);
            }
            return false;
        }

        /// <summary>
        /// ファイルを書き終わっているか。排他（FileShare.None）で開けて、0 バイトより大きいときだけ true
        /// （ほかのプロセスが開いている間は開けないので false）
        /// </summary>
        private static bool IsKakiowari(string path)
        {
            if (!File.Exists(path))
            {
                return false;
            }
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
                return fs.Length > 0;
            }
            catch (IOException)
            {
                // スプーラーが書いている途中（共有違反）。次の確認まで待つ
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        // ============================================================
        // PrintDocument のイベント
        // ============================================================

        private void Document_QueryPageSettings(object? sender, QueryPageSettingsEventArgs e)
        {
            // 印刷ダイアログでプリンターを変えても A5 横にする
            e.PageSettings.Landscape = true;
            ChohyoHojo.SetYoshi(e.PageSettings, PaperKind.A5);
        }

        private void Document_PrintPage(object? sender, PrintPageEventArgs e)
        {
            e.HasMorePages = false;
            if (e.Graphics == null)
            {
                return;
            }
            // プリンターでは原点が印刷できる範囲の左上になるので、紙の左上に戻す（プレビューは紙の左上が原点）
            ChohyoHojo.HoseiGenten(Document, e);
            DrawPage(e.Graphics, e.PageBounds);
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
        public void DrawPage(Graphics g, RectangleF kami)
        {
            ArgumentNullException.ThrowIfNull(g);
            NonyushoLayout layout = NonyushoLayout.Keisan(kami, _data);
            using var fonts = new NonyushoFontSet();
            using var keisen = new Pen(Color.Black, KEISEN_HABA);
            using var futosen = new Pen(Color.Black, FUTOSEN_HABA);

            foreach (NonyushoSeru s in layout.Seru)
            {
                if (s.IsWaku)
                {
                    g.DrawRectangle(keisen, s.Rect.X, s.Rect.Y, s.Rect.Width, s.Rect.Height);
                }
                var mojiRect = RectangleF.Inflate(s.Rect, -NonyushoLayout.SERU_YOHAKU, 0f);
                ChohyoHojo.DrawMoji(g, s.Moji, fonts.Get(s.Shurui), mojiRect, s.Yoko, NonyushoLayout.FONT_SIZE_MIN);
            }

            // 表と右上の枠は太線で囲む。宛先には下線を引く
            g.DrawRectangle(futosen, layout.HyoRect.X, layout.HyoRect.Y, layout.HyoRect.Width, layout.HyoRect.Height);
            g.DrawRectangle(futosen, layout.UeRect.X, layout.UeRect.Y, layout.UeRect.Width, layout.UeRect.Height);
            g.DrawLine(keisen, layout.AtesakiRect.Left, layout.AtesakiRect.Bottom, layout.AtesakiRect.Right, layout.AtesakiRect.Bottom);
        }
    }

    /// <summary>
    /// 納入書の1ページで使うフォントのまとまり（文字の種類ごとに1つ作って使い回す）
    /// </summary>
    internal sealed class NonyushoFontSet : IDisposable
    {
        private readonly Dictionary<NonyushoMojiShurui, Font> _fonts = new();

        /// <summary>文字の種類のフォント</summary>
        public Font Get(NonyushoMojiShurui shurui)
        {
            if (!_fonts.TryGetValue(shurui, out Font? font))
            {
                font = new Font(NonyushoPrint.FONT_MEI, NonyushoLayout.GetFontSize(shurui), FontStyle.Regular, GraphicsUnit.Point);
                _fonts.Add(shurui, font);
            }
            return font;
        }

        public void Dispose()
        {
            foreach (Font font in _fonts.Values)
            {
                font.Dispose();
            }
            _fonts.Clear();
        }
    }
}
