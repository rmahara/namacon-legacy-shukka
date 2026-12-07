using LegacyShukka.Report;

namespace LegacyShukka.Tests;

/// <summary>
/// 帳票のレイアウト計算（Graphics を使わない）を確かめる
/// </summary>
public class TanniryoLayoutTests
{
    private static (TanniryoKekka Kekka, IReadOnlyList<TanniryoInjiGyo> Gyo, TanniryoLayout Layout) Make90102(bool isKijunInji = true)
    {
        var kekka = TanniryoCalc.Keisan(TestData.Shukka90102());
        var gyo = TanniryoPrint.GetInjiGyo(kekka, isKijunInji);
        return (kekka, gyo, TanniryoLayout.KeisanA4(gyo, kekka.Retsu));
    }

    /// <summary>バッチ数を指定して 901-02 と同じ配合の入力を作る</summary>
    private static TanniryoNyuryoku MakeBatch(int batchSu)
    {
        var moto = TestData.Shukka90102();
        var dokaju = Enumerable.Range(1, batchSu)
            .SelectMany(b => moto.Dokaju.Where(d => d.BatchNo == 1).Select(d => d with { BatchNo = b }))
            .ToList();
        return moto with { Dokaju = dokaju };
    }

    [Fact]
    public void 十五列がA4横の紙面に収まる()
    {
        var (_, _, layout) = Make90102();

        Assert.Equal(TanniryoCalc.RETSU_SU, layout.RetsuX.Count);
        Assert.True(layout.RetsuX[0] >= layout.Naka.Left + TanniryoLayout.MIDASHI_RETSU_HABA - 0.01f);
        Assert.True(layout.RetsuX[^1] + layout.RetsuHaba <= layout.Naka.Right + 0.01f);
        Assert.True(layout.Naka.Right <= TanniryoLayout.A4_YOKO_HABA);
        for (int i = 1; i < layout.RetsuX.Count; i++)
        {
            Assert.Equal(layout.RetsuHaba, layout.RetsuX[i] - layout.RetsuX[i - 1], 3);
        }
    }

    [Fact]
    public void 値と列見出しが列の幅からはみ出さない()
    {
        var (kekka, gyo, layout) = Make90102();
        float haba = layout.RetsuHaba - TanniryoLayout.SERU_YOHAKU * 2;

        var mojiretsu = gyo.SelectMany(g => g.Atai).Concat(kekka.Retsu.Select(r => r.Midashi)).Append("不合格");

        Assert.All(mojiretsu, s => Assert.True(TanniryoLayout.SuiteiHaba(s, layout.HonbunFontSize) <= haba, s));
        Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE, layout.HonbunFontSize);
    }

    [Fact]
    public void 小見出しと大見出しが見出しの幅からはみ出さない()
    {
        var (_, gyo, layout) = Make90102();
        float size = layout.HonbunFontSize;
        var ichi = layout.Gyo[0];
        float shoHaba = layout.GetShomidashi(ichi).Width;
        float daiHaba = layout.GetDaimidashi(ichi, true).Width;

        Assert.All(gyo, g => Assert.True(TanniryoLayout.SuiteiHaba(g.Shomidashi, size) <= shoHaba, g.Shomidashi));
        foreach (var g in gyo.Where(g => g.Shomidashi.Length > 0))
        {
            var bunkatsu = TanniryoLayout.WakeMidashi(g.Daimidashi, daiHaba, s => TanniryoLayout.SuiteiHaba(s, size));
            Assert.All(bunkatsu, s => Assert.True(TanniryoLayout.SuiteiHaba(s, size) <= daiHaba, s));
        }
    }

    [Fact]
    public void 行は上から順に重ならず表の下端は紙面の下端より上()
    {
        // フッターは利用者の要望で廃止した。表の下の限りは紙面（余白を除く）の下端
        var (_, gyo, layout) = Make90102();

        Assert.Equal(gyo.Count, layout.Gyo.Count);
        Assert.True(layout.Gyo[0].Top >= layout.MidashiRect.Bottom);
        for (int i = 1; i < layout.Gyo.Count; i++)
        {
            Assert.True(layout.Gyo[i].Top >= layout.Gyo[i - 1].Bottom - 0.01f);
        }
        Assert.True(layout.HyoBottom <= layout.Naka.Bottom + 0.01f);
        Assert.True(layout.HeaderRect.Bottom <= layout.MidashiRect.Top);
    }

    [Fact]
    public void フッターがなくなっても標準のサンプルデータの行の位置は変わらない()
    {
        var (_, gyo, layout) = Make90102();

        // 行の高さを広げない（標準の高さのまま、見出しの下から並ぶ）
        Assert.All(layout.Gyo, i => Assert.Equal(TanniryoLayout.GYO_TAKASA, i.Takasa, 3));
        float hitsuyo = gyo.Count * TanniryoLayout.GYO_TAKASA + layout.BlockSu * TanniryoLayout.BLOCK_YOHAKU * 2;
        Assert.Equal(layout.MidashiRect.Bottom + hitsuyo, layout.HyoBottom, 3);
    }

    [Fact]
    public void ブロックの区切りの点線はブロックの数より1本少ない()
    {
        var (_, _, layout) = Make90102();

        // 混合比率、配合計画値、表面水率、平均値、設定値、設定計、A、計量値、計量値計、B、許容差、戻し量、戻し後、逆算後
        Assert.Equal(14, layout.BlockSu);
        Assert.Equal(layout.BlockSu - 1, layout.TensenY.Count);
        Assert.All(layout.TensenY, y => Assert.InRange(y, layout.MidashiRect.Bottom, layout.HyoBottom));
    }

    [Fact]
    public void 許容差の3行とバッチごとの行は同じブロック()
    {
        var (_, gyo, layout) = Make90102();

        int BlockOf(TanniryoGyoShubetsu s) => layout.Gyo[gyo.ToList().FindIndex(g => g.Shubetsu == s)].BlockNo;
        Assert.Equal(BlockOf(TanniryoGyoShubetsu.Sa), BlockOf(TanniryoGyoShubetsu.HanteiKijun));
        Assert.Equal(BlockOf(TanniryoGyoShubetsu.Sa), BlockOf(TanniryoGyoShubetsu.Hantei));
        var settei = layout.Gyo.Where(i => gyo[i.GyoNo].Shubetsu == TanniryoGyoShubetsu.SetteiChi).ToList();
        Assert.Equal(2, settei.Count);
        Assert.Equal(settei[0].BlockNo, settei[1].BlockNo);
        Assert.Equal(new[] { 0, 1 }, settei.Select(i => i.BlockNaiNo));
        Assert.NotEqual(BlockOf(TanniryoGyoShubetsu.HyomensuiRitsu), BlockOf(TanniryoGyoShubetsu.HyomensuiRitsuHeikin));
    }

    [Fact]
    public void 基準を印字しないと行が1行減る()
    {
        var (_, ari, layoutAri) = Make90102(true);
        var (_, nashi, layoutNashi) = Make90102(false);

        Assert.Equal(ari.Count - 1, nashi.Count);
        Assert.Equal(layoutAri.BlockSu, layoutNashi.BlockSu);
        Assert.True(layoutNashi.HyoBottom < layoutAri.HyoBottom);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(10)]
    public void バッチが多くても1ページに収まる(int batchSu)
    {
        var kekka = TanniryoCalc.Keisan(MakeBatch(batchSu));
        var gyo = TanniryoPrint.GetInjiGyo(kekka, true);

        var layout = TanniryoLayout.KeisanA4(gyo, kekka.Retsu);

        Assert.True(layout.HyoBottom <= layout.Naka.Bottom + 0.01f);
        Assert.True(layout.HonbunFontSize >= TanniryoLayout.HONBUN_FONT_SIZE_MIN);
        // 行の高さが文字の高さ（ポイント → 1/100 インチ）より小さくならない
        Assert.All(layout.Gyo, i => Assert.True(i.Takasa >= layout.HonbunFontSize / 72f * 100f));
    }

    [Fact]
    public void バッチが10あると文字を小さくする()
    {
        var kekka = TanniryoCalc.Keisan(MakeBatch(10));

        var layout = TanniryoLayout.KeisanA4(TanniryoPrint.GetInjiGyo(kekka, true), kekka.Retsu);

        Assert.True(layout.HonbunFontSize < TanniryoLayout.HONBUN_FONT_SIZE);
    }

    [Fact]
    public void 長い値があると文字を小さくして列に入れる()
    {
        var kekka = TanniryoCalc.Keisan(TestData.Shukka90102());
        var gyo = TanniryoPrint.GetInjiGyo(kekka, true).ToList();
        var nagai = Enumerable.Repeat<string?>("12345678.1234", TanniryoCalc.RETSU_SU).ToList();
        gyo[0] = gyo[0] with { Atai = nagai };

        var layout = TanniryoLayout.KeisanA4(gyo, kekka.Retsu);

        float haba = layout.RetsuHaba - TanniryoLayout.SERU_YOHAKU * 2;
        Assert.True(layout.HonbunFontSize < TanniryoLayout.HONBUN_FONT_SIZE);
        Assert.True(TanniryoLayout.SuiteiHaba("12345678.1234", layout.HonbunFontSize) <= haba + 0.01f);
    }

    /// <summary>材料名の上限（全角 20 文字）</summary>
    private const string ZAIRYO_MEI_20 = "高性能ＡＥ減水剤標準形Ｉ種遅延形第一工場";

    /// <summary>901-02 の列見出しを入れ替えた列情報</summary>
    private static List<TanniryoRetsuJoho> RetsuMidashiKae(TanniryoKekka kekka, string midashi, params int[] retsu)
    {
        return kekka.Retsu.Select(r => retsu.Contains(r.Index) ? r with { Midashi = midashi } : r).ToList();
    }

    [Fact]
    public void 長い列見出しがあっても表の文字は縮めない()
    {
        var (kekka, gyo, _) = Make90102();
        var retsu = RetsuMidashiKae(kekka, ZAIRYO_MEI_20, 0, 12);

        var layout = TanniryoLayout.KeisanA4(gyo, retsu);

        Assert.Equal(20, ZAIRYO_MEI_20.Length);
        Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE, layout.HonbunFontSize);
    }

    [Theory]
    [InlineData("高性能AE減水剤①")]
    [InlineData("セメント混和材")]
    [InlineData(ZAIRYO_MEI_20)]
    public void 長い列見出しは2行以内に分けて列の幅と見出しの高さに入れる(string midashi)
    {
        var (kekka, gyo, _) = Make90102();
        var layout = TanniryoLayout.KeisanA4(gyo, RetsuMidashiKae(kekka, midashi, 0));
        float haba = layout.RetsuHaba - TanniryoLayout.SERU_YOHAKU * 2;

        TanniryoRetsuMidashi m = layout.RetsuMidashi[0];

        Assert.InRange(m.Gyo.Count, 1, 2);
        Assert.Equal(midashi, string.Concat(m.Gyo));
        Assert.All(m.Gyo, s => Assert.True(TanniryoLayout.SuiteiHaba(s, m.FontSize) <= haba + 0.01f, s));
        Assert.True(m.FontSize / 72f * 100f * TanniryoLayout.GYO_TAKASA_BAIRITSU * m.Gyo.Count <= layout.MidashiRect.Height + 0.01f);
        Assert.True(m.FontSize <= TanniryoLayout.HONBUN_FONT_SIZE);
        // 見出しの各行のセルは列の中に収まる
        for (int i = 0; i < m.Gyo.Count; i++)
        {
            var seru = layout.GetMidashiSeru(0, i, m.Gyo.Count);
            Assert.True(seru.Left >= layout.RetsuX[0] && seru.Right <= layout.RetsuX[1]);
            Assert.True(seru.Top >= layout.MidashiRect.Top - 0.01f && seru.Bottom <= layout.MidashiRect.Bottom + 0.01f);
        }
    }

    [Fact]
    public void 標準の列見出しは1行で標準の大きさのまま()
    {
        var (kekka, _, layout) = Make90102();

        Assert.All(layout.RetsuMidashi, m => Assert.Single(m.Gyo));
        Assert.All(layout.RetsuMidashi, m => Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE, m.FontSize));
        Assert.Equal(kekka.Retsu.Select(r => r.Midashi), layout.RetsuMidashi.Select(m => m.Gyo[0]));
        Assert.Equal(layout.GetMidashiSeru(0, 0, 1),
            new System.Drawing.RectangleF(layout.RetsuX[0] + TanniryoLayout.SERU_YOHAKU, layout.MidashiRect.Top,
                layout.RetsuHaba - TanniryoLayout.SERU_YOHAKU * 2, layout.MidashiRect.Height));
    }

    [Fact]
    public void 英字の続きの途中では見出しを分けない()
    {
        var (kekka, gyo, _) = Make90102();

        // 幅だけで分けると「高性能A」「E減水剤」になる
        var layout = TanniryoLayout.KeisanA4(gyo, RetsuMidashiKae(kekka, "高性能AE減水剤", 0));

        Assert.Equal(2, layout.RetsuMidashi[0].Gyo.Count);
        Assert.DoesNotContain(layout.RetsuMidashi[0].Gyo, s => s.EndsWith('A'));
    }

    [Fact]
    public void 長い大見出しは空白の位置で分ける()
    {
        float size = TanniryoLayout.HONBUN_FONT_SIZE;

        var bunkatsu = TanniryoLayout.WakeMidashi("許容差 (B-A)÷A×100", TanniryoLayout.DAIMIDASHI_HABA - TanniryoLayout.SERU_YOHAKU,
            s => TanniryoLayout.SuiteiHaba(s, size));

        Assert.Equal(new[] { "許容差", "(B-A)÷A×100" }, bunkatsu);
    }

    [Fact]
    public void 入る大見出しと空白のない大見出しは分けない()
    {
        Func<string, float> hakaru = s => TanniryoLayout.SuiteiHaba(s, 8f);

        Assert.Equal(new[] { "設定値" }, TanniryoLayout.WakeMidashi("設定値", 100f, hakaru));
        Assert.Equal(new[] { "運搬車1台分平均単位量〔B〕" }, TanniryoLayout.WakeMidashi("運搬車1台分平均単位量〔B〕", 50f, hakaru));
        Assert.Equal(new[] { "" }, TanniryoLayout.WakeMidashi("", 50f, hakaru));
    }

    [Fact]
    public void 文字の幅の見積りは半角を全角の半分で数える()
    {
        float zenkaku = TanniryoLayout.SuiteiHaba("水", 72f);

        Assert.Equal(100f, zenkaku, 3);
        Assert.Equal(50f, TanniryoLayout.SuiteiHaba("1", 72f), 3);
        Assert.Equal(100f, TanniryoLayout.SuiteiHaba("ｱｲ", 72f), 3);
        Assert.Equal(0f, TanniryoLayout.SuiteiHaba(null, 72f));
    }

    [Fact]
    public void ヘッダーの項目は紙面の中に並ぶ()
    {
        var (_, _, layout) = Make90102();

        for (int k = 0; k < TanniryoLayout.HEADER_X_WARIAI.Length; k++)
        {
            var r = layout.GetHeaderKomoku(k, 1);
            Assert.True(r.Left >= layout.Naka.Left - 0.01f && r.Right <= layout.Naka.Right + 0.01f);
            Assert.True(r.Width > TanniryoLayout.HEADER_KOMOKU_HABA);
            Assert.True(r.Bottom <= layout.HeaderRect.Bottom + 0.01f);
        }
    }
}
