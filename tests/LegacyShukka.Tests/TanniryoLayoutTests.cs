using LegacyShukka.Report;

namespace LegacyShukka.Tests;

/// <summary>
/// 計量印字記録（A4 縦）のレイアウト計算（Graphics を使わない）を確かめる
/// </summary>
public class TanniryoLayoutTests
{
    private static (TanniryoKekka Kekka, IReadOnlyList<TanniryoInjiGyo> Gyo, TanniryoLayout Layout) Make(
        TanniryoNyuryoku nyuryoku, bool isKijunInji = true)
    {
        var kekka = TanniryoCalc.Keisan(nyuryoku);
        var gyo = TanniryoPrint.GetInjiGyo(kekka, isKijunInji);
        return (kekka, gyo, TanniryoLayout.KeisanA4(gyo, kekka.HyojiRetsu, TanniryoCalc.KEISAN_SHIKI.Count));
    }

    /// <summary>バッチ数を指定して 12/01 の伝票No 001-01-01 と同じ配合の入力を作る</summary>
    internal static TanniryoNyuryoku MakeBatch(int batchSu)
    {
        var moto = TestData.Shukka1201_001_01_01();
        var dokaju = Enumerable.Range(1, batchSu)
            .SelectMany(b => moto.Dokaju.Where(d => d.BatchNo == 1).Select(d => d with { BatchNo = b }))
            .ToList();
        return moto with { Dokaju = dokaju };
    }

    /// <summary>13ビン全部を使う入力（列が一番多い）</summary>
    private static TanniryoNyuryoku MakeZenbin()
    {
        var bins = TestData.HyojunBins();
        var haigo = bins.Select(b => new HaigoTanniJoho(b.BinNo, b.KeiryoKeta == 2 ? 3.25m : 1234m)).ToList();
        var dokaju = bins.SelectMany(b => new[] { 1, 2 }.Select(n =>
            new DokajuJoho(n, b.BinNo, 2.25m, b.KeiryoKeta == 2 ? 7.42m : 2817m, b.KeiryoKeta == 2 ? 7.40m : 2815m, 5.5m))).ToList();
        return new TanniryoNyuryoku(TestData.Header(4.5m, 1.015m), bins, haigo, dokaju, TestData.HyojunKijun(), 0);
    }

    [Fact]
    public void A4縦で使う材料の列だけが紙面に収まる()
    {
        var (kekka, _, layout) = Make(TestData.Shukka1201_001_01_01());

        Assert.Equal(TanniryoLayout.A4_TATE_HABA, layout.Kami.Width);
        Assert.Equal(TanniryoLayout.A4_TATE_TAKASA, layout.Kami.Height);
        Assert.Equal(kekka.HyojiRetsu.Count, layout.RetsuX.Count);
        Assert.Equal(9, layout.RetsuX.Count);
        float hidari = TanniryoLayout.ZAIRYO_HABA + TanniryoLayout.TANNI_HABA + TanniryoLayout.BATCH_HABA;
        Assert.Equal(layout.Naka.Left + hidari, layout.RetsuX[0], 3);
        Assert.Equal(layout.RetsuX[^1] + layout.RetsuHaba, layout.HyoRight, 3);
        Assert.True(layout.HyoRight <= layout.Naka.Right + 0.01f);
        for (int i = 1; i < layout.RetsuX.Count; i++)
        {
            Assert.Equal(layout.RetsuHaba, layout.RetsuX[i] - layout.RetsuX[i - 1], 3);
        }
    }

    [Fact]
    public void 列が少ないときは列の幅を広げすぎない()
    {
        var moto = TestData.Shukka1201_001_01_01();
        int[] tsukau = { TestData.BIN_CEMENT, TestData.BIN_MIZU, TestData.BIN_SAI1 };
        var (_, _, layout) = Make(moto with
        {
            HaigoTanni = moto.HaigoTanni.Where(h => tsukau.Contains(h.BinNo)).ToList(),
            Dokaju = moto.Dokaju.Where(d => tsukau.Contains(d.BinNo)).ToList(),
        });

        Assert.Equal(3, layout.RetsuX.Count);
        Assert.Equal(TanniryoLayout.RETSU_HABA_MAX, layout.RetsuHaba, 3);
        Assert.True(layout.HyoRight < layout.Naka.Right);
    }

    [Fact]
    public void 値と列見出しとビン記号が列の幅からはみ出さない()
    {
        var (kekka, gyo, layout) = Make(TestData.Shukka1201_001_01_01());
        float haba = layout.RetsuHaba - TanniryoLayout.SERU_YOHAKU * 2;

        var atai = gyo.SelectMany(g => g.Atai).Append("不合格");
        Assert.All(atai, s => Assert.True(TanniryoLayout.SuiteiHaba(s, layout.HonbunFontSize) <= haba, s));
        var midashi = kekka.HyojiRetsu.SelectMany(r => new[] { r.Midashi, r.BinKigo });
        Assert.All(midashi, s => Assert.True(TanniryoLayout.SuiteiHaba(s, layout.RetsuMidashiFontSize) <= haba, s));
        Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE, layout.HonbunFontSize);
    }

    [Fact]
    public void 見出しと単位とバッチが見出しの欄からはみ出さない()
    {
        var (_, gyo, layout) = Make(TestData.Shukka1201_001_01_01());
        float size = layout.HonbunFontSize;
        var ichi = layout.Gyo[0];

        Assert.All(gyo, g => Assert.True(
            TanniryoLayout.SuiteiHaba(g.Daimidashi + " " + g.Shomidashi, size) <= layout.GetZairyoSeru(ichi).Width, g.Daimidashi));
        Assert.All(gyo, g => Assert.True(TanniryoLayout.SuiteiHaba(g.Tanni, size) <= layout.GetTanniSeru(ichi).Width, g.Tanni));
        Assert.True(TanniryoLayout.SuiteiHaba("10", size) <= layout.GetBatchSeru(ichi).Width);
    }

    [Fact]
    public void 標準の伝票は1ページに標準の行の高さで収まる()
    {
        var (_, gyo, layout) = Make(TestData.Shukka1201_001_01_01());

        Assert.Equal(1, layout.PageSu);
        Assert.Equal(gyo.Count, layout.Gyo.Count);
        Assert.All(layout.Gyo, i => Assert.Equal(0, i.PageNo));
        Assert.All(layout.Gyo, i => Assert.Equal(TanniryoLayout.GYO_TAKASA, i.Takasa, 3));
        Assert.Equal(layout.MidashiRect.Bottom + gyo.Count * TanniryoLayout.GYO_TAKASA, layout.HyoBottom[0], 3);
        Assert.True(layout.HyoBottom[0] <= layout.Naka.Bottom + 0.01f);
        Assert.True(layout.HeaderRect.Bottom <= layout.MidashiRect.Top);
    }

    [Fact]
    public void 計算式の説明は表の下に入れば同じページに2列で置く()
    {
        var (_, _, layout) = Make(TestData.Shukka1201_001_01_01());
        int gyoSu = (TanniryoCalc.KEISAN_SHIKI.Count + 1) / 2;

        Assert.Equal(0, layout.ShikiPageNo);
        Assert.True(layout.ShikiRect.Top >= layout.HyoBottom[0] + 0.01f);
        Assert.True(layout.ShikiRect.Bottom <= layout.Naka.Bottom + 0.01f);
        Assert.Equal(TanniryoLayout.SHIKI_MIDASHI_TAKASA + gyoSu * TanniryoLayout.SHIKI_GYO_TAKASA, layout.ShikiRect.Height, 3);
        // どの説明も、2列に分けた1列の幅に入る
        float haba = layout.ShikiRect.Width / 2f - TanniryoLayout.SERU_YOHAKU * 2;
        Assert.All(TanniryoCalc.KEISAN_SHIKI, s => Assert.True(TanniryoLayout.SuiteiHaba(s, TanniryoLayout.SHIKI_FONT_SIZE) <= haba, s));
    }

    [Fact]
    public void 計算式の説明が表の下に入らないときは次のページに置く()
    {
        var (_, _, layout) = Make(MakeBatch(4));

        Assert.Equal(1, layout.HyoPageSu);
        Assert.Equal(2, layout.PageSu);
        Assert.Equal(1, layout.ShikiPageNo);
        Assert.Equal(layout.MidashiRect.Top, layout.ShikiRect.Top, 3);
    }

    [Fact]
    public void 計算式の行数を渡さなければ説明は置かない()
    {
        var kekka = TanniryoCalc.Keisan(TestData.Shukka1201_001_01_01());
        var layout = TanniryoLayout.KeisanA4(TanniryoPrint.GetInjiGyo(kekka, true), kekka.HyojiRetsu);

        Assert.Equal(-1, layout.ShikiPageNo);
        Assert.Equal(1, layout.PageSu);
    }

    [Fact]
    public void 行は上から順に重ならない()
    {
        var (_, _, layout) = Make(TestData.Shukka1201_001_01_01());

        Assert.True(layout.Gyo[0].Top >= layout.MidashiRect.Bottom - 0.01f);
        for (int i = 1; i < layout.Gyo.Count; i++)
        {
            Assert.True(layout.Gyo[i].Top >= layout.Gyo[i - 1].Bottom - 0.01f);
        }
    }

    [Fact]
    public void 同じ種類の行と許容差の3行は同じブロック()
    {
        var (_, gyo, layout) = Make(TestData.Shukka1201_001_01_01());

        for (int i = 1; i < gyo.Count; i++)
        {
            bool onaji = TanniryoLayout.BlockKey(gyo[i].Shubetsu) == TanniryoLayout.BlockKey(gyo[i - 1].Shubetsu);
            Assert.Equal(onaji, layout.Gyo[i].BlockNo == layout.Gyo[i - 1].BlockNo);
        }
        int sa = gyo.ToList().FindIndex(g => g.Shubetsu == TanniryoGyoShubetsu.Sa);
        Assert.Equal(layout.Gyo[sa].BlockNo, layout.Gyo[sa + 2].BlockNo);
    }

    [Fact]
    public void バッチが4つまでは縮めずに1ページに入る()
    {
        var (_, gyo, layout) = Make(MakeBatch(4));

        Assert.Equal(9 + 15 * 4, gyo.Count);
        Assert.Equal(1, layout.HyoPageSu);
        Assert.Equal(TanniryoLayout.GYO_TAKASA, layout.Gyo[0].Takasa, 3);
        Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE, layout.HonbunFontSize);
    }

    [Fact]
    public void バッチが5つまでは行を縮めて1ページに収める()
    {
        var (_, gyo, layout) = Make(MakeBatch(5));

        Assert.Equal(9 + 15 * 5, gyo.Count);
        Assert.Equal(1, layout.HyoPageSu);
        Assert.True(layout.Gyo[0].Takasa < TanniryoLayout.GYO_TAKASA);
        Assert.True(layout.Gyo[0].Takasa >= TanniryoLayout.GYO_TAKASA * TanniryoLayout.TATE_BAIRITSU_MIN - 0.01f);
        Assert.True(layout.HonbunFontSize < TanniryoLayout.HONBUN_FONT_SIZE);
        Assert.True(layout.HyoBottom[0] <= layout.Naka.Bottom + 0.01f);
    }

    [Fact]
    public void バッチが多いときは次のページに送りブロックの途中では分けない()
    {
        var (_, gyo, layout) = Make(MakeBatch(10));

        Assert.True(layout.HyoPageSu >= 2);
        Assert.Equal(gyo.Count, layout.Gyo.Count);
        Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE * TanniryoLayout.TATE_BAIRITSU_MIN, layout.HonbunFontSize, 3);
        foreach (var block in layout.Gyo.GroupBy(i => i.BlockNo))
        {
            Assert.Single(block.Select(i => i.PageNo).Distinct());
        }
        for (int p = 0; p < layout.HyoPageSu; p++)
        {
            var page = layout.Gyo.Where(i => i.PageNo == p).ToList();
            Assert.NotEmpty(page);
            Assert.Equal(layout.MidashiRect.Bottom, page[0].Top, 3);
            Assert.True(page[^1].Bottom <= layout.Naka.Bottom + 0.01f);
            Assert.Equal(page[^1].Bottom, layout.HyoBottom[p], 3);
        }
        // ページの順と行の順は同じ
        for (int i = 1; i < layout.Gyo.Count; i++)
        {
            Assert.True(layout.Gyo[i].PageNo >= layout.Gyo[i - 1].PageNo);
        }
    }

    [Fact]
    public void 十三列でも紙面に収め文字を小さくして値を列に入れる()
    {
        var (kekka, gyo, layout) = Make(MakeZenbin());
        float haba = layout.RetsuHaba - TanniryoLayout.SERU_YOHAKU * 2;

        Assert.Equal(13, kekka.HyojiRetsu.Count);
        Assert.True(layout.HyoRight <= layout.Naka.Right + 0.01f);
        Assert.True(layout.HonbunFontSize < TanniryoLayout.HONBUN_FONT_SIZE);
        Assert.True(layout.HonbunFontSize >= TanniryoLayout.HONBUN_FONT_SIZE_MIN);
        Assert.All(gyo.SelectMany(g => g.Atai), s => Assert.True(TanniryoLayout.SuiteiHaba(s, layout.HonbunFontSize) <= haba + 0.01f, s));
    }

    [Fact]
    public void ヘッダーの項目は紙面の中に並ぶ()
    {
        var (_, _, layout) = Make(TestData.Shukka1201_001_01_01());

        for (int gyo = 0; gyo < TanniryoLayout.HEADER_GYO_SU; gyo++)
        {
            var r = layout.GetHeaderKomoku(0f, 1f, gyo);
            Assert.True(r.Left >= layout.Naka.Left - 0.01f && r.Right <= layout.Naka.Right + 0.01f);
            Assert.True(r.Top >= layout.HeaderRect.Top - 0.01f && r.Bottom <= layout.HeaderRect.Bottom + 0.01f);
        }
    }

    [Fact]
    public void 文字の幅の見積りは半角を全角の半分で数える()
    {
        float zenkaku = TanniryoLayout.SuiteiHaba("あ", 8f);
        Assert.Equal(zenkaku / 2f, TanniryoLayout.SuiteiHaba("A", 8f), 3);
        Assert.Equal(zenkaku * 2f, TanniryoLayout.SuiteiHaba("AAああ", 8f) - zenkaku, 3);
        Assert.Equal(0f, TanniryoLayout.SuiteiHaba(null, 8f));
    }
}
