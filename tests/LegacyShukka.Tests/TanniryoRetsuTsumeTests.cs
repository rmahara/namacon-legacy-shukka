using LegacyShukka.Report;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 帳票の列（①②③）を配合ごとに詰める決まりを確かめる。
/// 区分の中は、配合に単位量があるビンをビン番号の順に①②③へ詰め、
/// 配合にないのに動荷重に値があるビンはその後ろにビン番号の順で足す
/// </summary>
public class TanniryoRetsuTsumeTests
{
    private static readonly int[] KOTEI = { BIN_CEMENT, BIN_MIZU };

    [Fact]
    public void 粗骨材がG2だけの配合はG2を粗骨材1に詰める()
    {
        var taio = TanniryoCalc.GetBinRetsu(HyojunBins(), KOTEI.Concat(new[] { BIN_SAI1, BIN_SO2 }));

        Assert.Equal(RETSU_SO1, taio.Retsu[BIN_SO2]);
        Assert.False(taio.Retsu.ContainsKey(BIN_SO1));
        Assert.DoesNotContain(RETSU_SO2, taio.Retsu.Values);
    }

    [Fact]
    public void 列に入りきらないビンは出さずに残す()
    {
        // セメントの列は1つ。配合はビン 9、動荷重にはビン 3 と 9 → 3 は入らない
        var bins = new[] { new BinJoho(3, 1, "セメントA", 0, true), new BinJoho(9, 1, "セメントB", 0, true) };

        var taio = TanniryoCalc.GetBinRetsu(bins, new[] { 9 }, new[] { 3, 9 });

        Assert.Equal(RETSU_CEMENT, taio.Retsu[9]);
        Assert.False(taio.Retsu.ContainsKey(3));
        Assert.Equal(new[] { 3 }, taio.AfureBinNo);
    }

    [Fact]
    public void 未使用のビンと区分が不正なビンは詰めない()
    {
        var bins = HyojunBins(BIN_SAI1).Append(new BinJoho(20, 0, "区分なし", 0, true)).ToList();

        var taio = TanniryoCalc.GetBinRetsu(bins, new[] { BIN_SAI1, BIN_SAI2, 20 });

        Assert.False(taio.Retsu.ContainsKey(BIN_SAI1));
        Assert.Equal(RETSU_SAI1, taio.Retsu[BIN_SAI2]);
        Assert.False(taio.Retsu.ContainsKey(20));
        Assert.Empty(taio.AfureBinNo);
    }

    [Fact]
    public void 配合ごとに配合表の列の名前を引ける()
    {
        var mei = TanniryoCalc.GetBinRetsuMei(HyojunBins(), new[] { BIN_SO1, BIN_SO3, BIN_SAI2 });

        Assert.Equal("粗骨材①", mei[BIN_SO1]);
        Assert.Equal("粗骨材②", mei[BIN_SO3]);
        Assert.Equal("細骨材①", mei[BIN_SAI2]);
        Assert.False(mei.ContainsKey(BIN_SO2));
    }

    [Fact]
    public void S1とS3の伝票は細骨材12に詰めて計算する()
    {
        var haigo = new[]
        {
            new HaigoTanniJoho(BIN_SAI1, 480m), new HaigoTanniJoho(BIN_SAI3, 320m),
            new HaigoTanniJoho(BIN_SAI2, null),
        };
        var nyuryoku = Tanjun(new[] { D(BIN_SAI1, 480m, 490m, 3.0m), D(BIN_SAI3, 320m, 330m, 5.0m) }) with { HaigoTanni = haigo };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(BIN_SAI1, kekka.Retsu[RETSU_SAI1].BinNo);
        Assert.Equal(BIN_SAI3, kekka.Retsu[RETSU_SAI2].BinNo);
        Assert.Null(kekka.Retsu[RETSU_SAI3].BinNo);
        Assert.False(kekka.Retsu[RETSU_SAI3].Shiyo);
        Assert.Equal("細骨材③", kekka.Retsu[RETSU_SAI3].Midashi);
        Assert.Equal(new decimal?[] { 480m, 320m, null }, kekka.HaigoKeikakuChi.Skip(RETSU_SAI1).Take(3));
        Assert.Equal(new decimal?[] { 3.0m, 5.0m, null }, kekka.HyomensuiRitsu[0].Atai.Skip(RETSU_SAI1).Take(3));
        Assert.Equal(new decimal?[] { 480m, 320m, null }, kekka.SetteiChi[0].Atai.Skip(RETSU_SAI1).Take(3));
        Assert.Equal(new decimal?[] { 490m, 330m, null }, kekka.KeiryoChi[0].Atai.Skip(RETSU_SAI1).Take(3));
        Assert.Equal(330.0m, kekka.TanniB[RETSU_SAI2]);
        Assert.Equal(800.0m, kekka.TanniA[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.Equal(820.0m, kekka.TanniB[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.NotNull(kekka.GyakuHyomensuiHosei[0].Atai[RETSU_SAI2]);
        Assert.Equal(new[] { 0, 2 }, new[] { kekka.KetsugoHani[0].Kaishi, kekka.KetsugoHani[0].Su });
        Assert.Empty(kekka.Keikoku);
    }

    [Fact]
    public void 配合にない骨材の動荷重は配合のビンの後ろの列に出す()
    {
        // 配合は G2 だけ。動荷重には G1 にも値がある → G2 が粗骨材①、G1 が粗骨材②
        var haigo = new[] { new HaigoTanniJoho(BIN_SO2, 1000m) };
        var nyuryoku = Tanjun(new[] { D(BIN_SO1, 10m, 10m), D(BIN_SO2, 1000m, 1000m) }) with { HaigoTanni = haigo };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(BIN_SO2, kekka.Retsu[RETSU_SO1].BinNo);
        Assert.Equal(BIN_SO1, kekka.Retsu[RETSU_SO2].BinNo);
        Assert.Equal(1000m, kekka.HaigoKeikakuChi[RETSU_SO1]);
        Assert.Null(kekka.HaigoKeikakuChi[RETSU_SO2]);
        Assert.Equal(10.0m, kekka.TanniA[RETSU_SO2]);
        Assert.Equal(1010.0m, kekka.TanniA[TanniryoCalc.RETSU_SOKOTSUZAI_KEI]);
    }

    [Fact]
    public void 列に入りきらない動荷重は計に入れず警告を残す()
    {
        var bins = new[]
        {
            new BinJoho(3, 1, "セメントA", 0, true), new BinJoho(9, 1, "セメントB", 0, true),
        };
        var haigo = new[] { new HaigoTanniJoho(9, 300m) };
        var nyuryoku = Tanjun(new[] { D(3, 50m, 50m), D(9, 300m, 303m) }, bins: bins) with { HaigoTanni = haigo };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(9, kekka.Retsu[RETSU_CEMENT].BinNo);
        Assert.Equal(300.0m, kekka.TanniA[RETSU_CEMENT]);
        Assert.Equal(1m, kekka.Sa[RETSU_CEMENT]);
        var keikoku = Assert.Single(kekka.Keikoku);
        Assert.Contains("ビン 3", keikoku);
        Assert.Contains("セメント", keikoku);
    }

    [Fact]
    public void 納入書の配合表も配合ごとに列を詰める()
    {
        var nyuryoku = new NonyushoNyuryoku(
            ShukkaNo: "T-01", ShukkaBi: "2026-12-01", SekoshaMei: "テスト施工", GenbaMei: "テスト現場", ShaBan: "100",
            HatsuJikoku: "08:00", SeizoRyo: 3.75m, Ruikei: 3.75m, Yobikata: "普通 21-15-20 N", YobiKyodo: 21, Slump: 15,
            SaidaiSunpo: 20, SaikotsuzaiRitsu: null, HaigoBiko: "", Bins: HyojunBins(),
            HaigoTanni: new[]
            {
                new HaigoTanniJoho(BIN_CEMENT, 300m), new HaigoTanniJoho(BIN_SAI1, 480m),
                new HaigoTanniJoho(BIN_SAI3, 320m), new HaigoTanniJoho(BIN_SO2, 1000m),
            },
            KaishaMei: "会社", KojoMei: "工場");

        var data = NonyushoData.Kumitate(nyuryoku);

        // 配合表の13列: セメント、混和材①②、水、細骨材①②③、粗骨材①②③、混和剤①②③
        Assert.Equal(("細骨材①", "480"), (data.HaigoRetsu[4].Midashi, data.HaigoRetsu[4].Atai));
        Assert.Equal(("細骨材②", "320"), (data.HaigoRetsu[5].Midashi, data.HaigoRetsu[5].Atai));
        Assert.Equal(("細骨材③", ""), (data.HaigoRetsu[6].Midashi, data.HaigoRetsu[6].Atai));
        Assert.Equal(("粗骨材①", "1000"), (data.HaigoRetsu[7].Midashi, data.HaigoRetsu[7].Atai));
        Assert.Equal(("粗骨材②", ""), (data.HaigoRetsu[8].Midashi, data.HaigoRetsu[8].Atai));
    }
}
