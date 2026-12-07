using System.Globalization;

namespace LegacyShukka.Report
{
    /// <summary>
    /// 計量印字記録の描画のうち、表の行（見出し・単位・バッチと材料の列の値）と罫線の部分
    /// </summary>
    public sealed partial class TanniryoPrint
    {
        /// <summary>不合格の文字を囲む枠の、文字との間</summary>
        private const float FUGOKAKU_WAKU_SUKIMA = 1.5f;
        /// <summary>不合格の文字を囲む枠の太さ</summary>
        private const float FUGOKAKU_WAKU_HABA = 1f;

        /// <summary>合否判定で目立たせる文字</summary>
        private const string FUGOKAKU = "不合格";

        /// <summary>
        /// 表の行のうち、伝票の中の kekkaPage ページ目の行を描く。
        /// 見出しは前の行と違うときだけ（バッチごとの行は最初のバッチの行。ページの先頭の行は必ず）書き、
        /// 容量変更の「(練量m3)」と単位・バッチはすべての行に書く
        /// </summary>
        private static void DrawHyo(Graphics g, TanniryoLayout layout, FontSet fonts, IReadOnlyList<TanniryoInjiGyo> gyo,
            IReadOnlyList<TanniryoKetsugo> ketsugo, int kekkaPage)
        {
            var page = layout.Gyo.Where(i => i.PageNo == kekkaPage).ToList();
            for (int n = 0; n < page.Count; n++)
            {
                TanniryoGyoIchi ichi = page[n];
                TanniryoInjiGyo g1 = gyo[ichi.GyoNo];
                RectangleF zairyo = layout.GetZairyoSeru(ichi);
                if (n == 0 || gyo[page[n - 1].GyoNo].Daimidashi != g1.Daimidashi || ichi.BlockNaiNo == 0)
                {
                    DrawMoji(g, g1.Daimidashi, fonts.Honbun, zairyo, StringAlignment.Near);
                }
                DrawMoji(g, g1.Shomidashi, fonts.Honbun, zairyo, StringAlignment.Far);
                DrawMoji(g, g1.Tanni, fonts.Honbun, layout.GetTanniSeru(ichi), StringAlignment.Center, 0f);
                DrawMoji(g, g1.BatchNo?.ToString(CultureInfo.InvariantCulture), fonts.Honbun, layout.GetBatchSeru(ichi), StringAlignment.Far);
                DrawAtai(g, layout, fonts, g1, ichi, ketsugo);
            }
        }

        /// <summary>
        /// 材料の列の値。ふつうの列は右寄せ。結合する行の骨材は、結合したセルの中央に1つだけ書く。
        /// 合否判定の不合格は太字にして枠で囲む（白黒で印刷しても目立つように）
        /// </summary>
        private static void DrawAtai(Graphics g, TanniryoLayout layout, FontSet fonts, TanniryoInjiGyo gyo, TanniryoGyoIchi ichi,
            IReadOnlyList<TanniryoKetsugo> ketsugo)
        {
            for (int i = 0; i < gyo.Atai.Count && i < layout.RetsuX.Count; i++)
            {
                TanniryoKetsugo? k = gyo.IsKetsugo ? ketsugo.FirstOrDefault(x => x.Kaishi <= i && i < x.Kaishi + x.Su) : null;
                if (k != null && k.Kaishi != i)
                {
                    continue;
                }
                RectangleF seru = k != null ? layout.GetKetsugoSeru(k, ichi) : layout.GetSeru(i, ichi);
                StringAlignment yoko = k != null ? StringAlignment.Center : StringAlignment.Far;
                string? atai = gyo.Atai[i];
                if (gyo.Shubetsu != TanniryoGyoShubetsu.Hantei || atai != FUGOKAKU)
                {
                    DrawMoji(g, atai, fonts.Honbun, seru, yoko);
                    continue;
                }
                float haba = DrawMoji(g, atai, fonts.HonbunBold, seru, yoko);
                DrawFugokakuWaku(g, seru, haba, fonts.HonbunBold.GetHeight(g), yoko);
            }
        }

        /// <summary>書いた文字（幅 haba。右寄せか中央）を枠で囲む</summary>
        private static void DrawFugokakuWaku(Graphics g, RectangleF seru, float haba, float takasa, StringAlignment yoko)
        {
            float s = FUGOKAKU_WAKU_SUKIMA;
            float h = Math.Min(seru.Height, takasa) + s;
            float x = yoko == StringAlignment.Center ? seru.Left + (seru.Width - haba) / 2f - s : seru.Right - haba - s;
            float y = seru.Top + (seru.Height - h) / 2f;
            using var pen = new Pen(Color.Black, FUGOKAKU_WAKU_HABA);
            g.DrawRectangle(pen, x, y, haba + s * 2f, h);
        }

        /// <summary>
        /// 罫線（伝票の中の kekkaPage ページ目）。表の外枠と列見出しの下、順算・判定・逆算の区切りは太線、ブロックの区切りと欄の区切りは細線、
        /// ブロックの中の行の区切りは点線。材料の列の区切りは、骨材を結合する行では結合の範囲の中に引かない
        /// </summary>
        private static void DrawKeisen(Graphics g, TanniryoLayout layout, IReadOnlyList<TanniryoInjiGyo> gyo,
            IReadOnlyList<TanniryoKetsugo> ketsugo, int kekkaPage)
        {
            float left = layout.Naka.Left;
            float right = layout.HyoRight;
            float top = layout.MidashiRect.Top;
            float bottom = layout.HyoBottom[Math.Min(kekkaPage, layout.HyoBottom.Count - 1)];
            using var waku = new Pen(Color.Black, WAKU_HABA);
            using var sen = new Pen(Color.Black, SEN_HABA);
            using var tensen = new Pen(Color.Black, TENSEN_HABA) { DashPattern = new[] { 2f, 2f } };

            var page = layout.Gyo.Where(i => i.PageNo == kekkaPage).ToList();
            for (int n = 0; n + 1 < page.Count; n++)
            {
                TanniryoGyoShubetsu tsugi = gyo[page[n + 1].GyoNo].Shubetsu;
                // 判定と逆算の区切りは、その種別の最初の行の上だけ太線にする
                bool isKugiri = tsugi is TanniryoGyoShubetsu.TanniA or TanniryoGyoShubetsu.GyakuYoryoHenko
                    && gyo[page[n].GyoNo].Shubetsu != tsugi;
                bool isSakai = page[n + 1].BlockNo != page[n].BlockNo;
                g.DrawLine(isKugiri ? waku : isSakai ? sen : tensen, left, page[n].Bottom, right, page[n].Bottom);
            }

            // 左の欄の区切りと、材料の列の左端は表の上から下まで
            foreach (float x in new[] { layout.TanniX, layout.BatchX, layout.RetsuX.FirstOrDefault(right) })
            {
                g.DrawLine(sen, x, top, x, bottom);
            }
            for (int i = 1; i < layout.RetsuX.Count; i++)
            {
                float x = layout.RetsuX[i];
                g.DrawLine(sen, x, top, x, layout.MidashiRect.Bottom);
                foreach (TanniryoGyoIchi ichi in page)
                {
                    bool isKetsugoNaka = gyo[ichi.GyoNo].IsKetsugo && ketsugo.Any(k => k.Kaishi < i && i < k.Kaishi + k.Su);
                    if (!isKetsugoNaka)
                    {
                        g.DrawLine(sen, x, ichi.Top, x, ichi.Bottom);
                    }
                }
            }

            g.DrawLine(waku, left, layout.MidashiRect.Bottom, right, layout.MidashiRect.Bottom);
            g.DrawRectangle(waku, left, top, right - left, bottom - top);
        }
    }
}
