namespace LegacyShukka.Report
{
    /// <summary>
    /// 単位量計量印字記録の描画のうち、表の行（見出しと15列の値）の部分
    /// </summary>
    public sealed partial class TanniryoPrint
    {
        /// <summary>不合格の文字を囲む枠の、文字との間</summary>
        private const float FUGOKAKU_WAKU_SUKIMA = 1.5f;
        /// <summary>不合格の文字を囲む枠の太さ</summary>
        private const float FUGOKAKU_WAKU_HABA = 1f;

        /// <summary>合否の判定で目立たせる文字</summary>
        private const string FUGOKAKU = "不合格";

        /// <summary>表の行をブロックごとに描く</summary>
        private static void DrawHyo(Graphics g, TanniryoLayout layout, FontSet fonts, IReadOnlyList<TanniryoInjiGyo> gyo)
        {
            foreach (var block in layout.Gyo.GroupBy(i => i.BlockNo))
            {
                var ichiList = block.ToList();
                DrawDaimidashi(g, layout, fonts, gyo, ichiList);
                foreach (TanniryoGyoIchi ichi in ichiList)
                {
                    DrawGyo(g, layout, fonts, gyo[ichi.GyoNo], ichi);
                }
            }
        }

        /// <summary>
        /// 1行を描く。合否の判定の行だけ、不合格を目立たせる描き方にする
        /// </summary>
        private static void DrawGyo(Graphics g, TanniryoLayout layout, FontSet fonts, TanniryoInjiGyo gyo, TanniryoGyoIchi ichi)
        {
            switch (gyo.Shubetsu)
            {
                case TanniryoGyoShubetsu.Hantei:
                    DrawHanteiGyo(g, layout, fonts, gyo, ichi);
                    break;
                default:
                    DrawAtaiGyo(g, layout, fonts, gyo, ichi);
                    break;
            }
        }

        /// <summary>
        /// ブロックの大見出しを描く。小見出しのあるブロックで大見出しが長いときは、空白の位置で分けて次の行に続ける
        /// </summary>
        private static void DrawDaimidashi(Graphics g, TanniryoLayout layout, FontSet fonts,
            IReadOnlyList<TanniryoInjiGyo> gyo, IReadOnlyList<TanniryoGyoIchi> block)
        {
            TanniryoInjiGyo sentou = gyo[block[0].GyoNo];
            bool hasShomidashi = block.Any(i => gyo[i.GyoNo].Shomidashi.Length > 0);
            RectangleF rect0 = layout.GetDaimidashi(block[0], hasShomidashi);

            IReadOnlyList<string> bunkatsu = TanniryoLayout.WakeMidashi(sentou.Daimidashi, rect0.Width, s => ChohyoHojo.Hakaru(g, s, fonts.Honbun));
            if (bunkatsu.Count > block.Count)
            {
                // 行が足りないときは1行に縮めて書く
                DrawMoji(g, sentou.Daimidashi, fonts.Honbun, rect0, StringAlignment.Near);
                return;
            }
            for (int i = 0; i < bunkatsu.Count; i++)
            {
                DrawMoji(g, bunkatsu[i], fonts.Honbun, layout.GetDaimidashi(block[i], hasShomidashi), StringAlignment.Near);
            }
        }

        /// <summary>
        /// 値の行（合否の判定以外）。小見出し（「1バッチ目 練量 2.25」「平均値」「差」など）があれば書き、15列の値を右寄せで書く
        /// </summary>
        private static void DrawAtaiGyo(Graphics g, TanniryoLayout layout, FontSet fonts, TanniryoInjiGyo gyo, TanniryoGyoIchi ichi)
        {
            DrawMoji(g, gyo.Shomidashi, fonts.Honbun, layout.GetShomidashi(ichi), StringAlignment.Near);
            DrawAtai(g, layout, fonts.Honbun, gyo, ichi);
        }

        /// <summary>
        /// 許容差の「合否の判定」の行。不合格は太字にして枠で囲む（白黒で印刷しても目立つように）
        /// </summary>
        private static void DrawHanteiGyo(Graphics g, TanniryoLayout layout, FontSet fonts, TanniryoInjiGyo gyo, TanniryoGyoIchi ichi)
        {
            DrawMoji(g, gyo.Shomidashi, fonts.Honbun, layout.GetShomidashi(ichi), StringAlignment.Near);
            for (int i = 0; i < gyo.Atai.Count && i < layout.RetsuX.Count; i++)
            {
                string? atai = gyo.Atai[i];
                RectangleF seru = layout.GetSeru(i, ichi);
                if (atai != FUGOKAKU)
                {
                    DrawMoji(g, atai, fonts.Honbun, seru, StringAlignment.Far);
                    continue;
                }
                float haba = DrawMoji(g, atai, fonts.HonbunBold, seru, StringAlignment.Far);
                DrawFugokakuWaku(g, seru, haba, fonts.HonbunBold.GetHeight(g));
            }
        }

        /// <summary>右寄せで書いた文字（幅 haba）を枠で囲む</summary>
        private static void DrawFugokakuWaku(Graphics g, RectangleF seru, float haba, float takasa)
        {
            float s = FUGOKAKU_WAKU_SUKIMA;
            float h = Math.Min(seru.Height, takasa) + s;
            float x = seru.Right - haba - s;
            float y = seru.Top + (seru.Height - h) / 2f;
            using var pen = new Pen(Color.Black, FUGOKAKU_WAKU_HABA);
            g.DrawRectangle(pen, x, y, haba + s * 2f, h);
        }

        /// <summary>15列の値を右寄せで書く（空欄は書かない）</summary>
        private static void DrawAtai(Graphics g, TanniryoLayout layout, Font font, TanniryoInjiGyo gyo, TanniryoGyoIchi ichi)
        {
            for (int i = 0; i < gyo.Atai.Count && i < layout.RetsuX.Count; i++)
            {
                DrawMoji(g, gyo.Atai[i], font, layout.GetSeru(i, ichi), StringAlignment.Far);
            }
        }
    }
}
