using System.Drawing.Printing;

namespace LegacyShukka.Report
{
    /// <summary>
    /// 帳票（単位量計量印字記録・納入書）で共通に使う描画と用紙の処理
    /// </summary>
    internal static class ChohyoHojo
    {
        /// <summary>
        /// 矩形の中に1行で文字を書く（縦は中央）。幅に入らないときは文字を小さくして入れる（minSize ポイントまで）
        /// </summary>
        /// <returns>書いた文字の幅（何も書かなかったときは 0）</returns>
        internal static float DrawMoji(Graphics g, string? moji, Font font, RectangleF rect, StringAlignment yoko, float minSize)
        {
            if (string.IsNullOrEmpty(moji) || rect.Width <= 0f)
            {
                return 0f;
            }
            using var format = MakeFormat(yoko);
            float haba = Hakaru(g, moji, font);
            if (haba <= rect.Width)
            {
                g.DrawString(moji, font, Brushes.Black, rect, format);
                return haba;
            }

            float size = Math.Max(minSize, font.SizeInPoints * rect.Width / haba);
            using var chisai = new Font(font.FontFamily, size, font.Style, GraphicsUnit.Point);
            g.DrawString(moji, chisai, Brushes.Black, rect, format);
            return Math.Min(rect.Width, Hakaru(g, moji, chisai));
        }

        /// <summary>文字列の幅（余白を含まない）</summary>
        internal static float Hakaru(Graphics g, string moji, Font font)
        {
            return g.MeasureString(moji, font, PointF.Empty, StringFormat.GenericTypographic).Width;
        }

        /// <summary>1行で書く（折り返さない）書式。縦は中央</summary>
        internal static StringFormat MakeFormat(StringAlignment yoko)
        {
            var format = (StringFormat)StringFormat.GenericTypographic.Clone();
            format.Alignment = yoko;
            format.LineAlignment = StringAlignment.Center;
            format.FormatFlags |= StringFormatFlags.NoWrap;
            return format;
        }

        /// <summary>プリンターの用紙から kind の用紙を選ぶ。見つからないときはプリンターの既定のまま</summary>
        internal static void SetYoshi(PageSettings pageSettings, PaperKind kind)
        {
            try
            {
                foreach (PaperSize size in pageSettings.PrinterSettings.PaperSizes)
                {
                    if (size.Kind == kind)
                    {
                        pageSettings.PaperSize = size;
                        return;
                    }
                }
            }
            catch (InvalidPrinterException)
            {
                // プリンターがないときは用紙を変えない（プレビューは既定の用紙で表示する）
            }
        }

        /// <summary>
        /// プリンターでは原点が印刷できる範囲の左上になるので、紙の左上に戻す（プレビューは紙の左上が原点なので何もしない）
        /// </summary>
        internal static void HoseiGenten(PrintDocument document, PrintPageEventArgs e)
        {
            if (e.Graphics != null && !document.PrintController.IsPreview)
            {
                e.Graphics.TranslateTransform(-e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY);
            }
        }
    }
}
