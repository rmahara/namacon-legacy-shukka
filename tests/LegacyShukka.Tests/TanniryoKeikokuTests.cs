using LegacyShukka.Report;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 動荷重に値があるのに帳票に出さないビン（区分の列に入りきらない・計量ビンマスタで未使用）の警告と、
/// 「値がある」の決まり（設定値か計量値。表面水率だけでは値があるとしない）を確かめる（設計書 5 M_BIN）
/// </summary>
public class TanniryoKeikokuTests
{
    [Fact]
    public void 配合にないビンに表面水率だけの動荷重があっても列を足さない()
    {
        // 配合は G2 だけ。G1 は表面水率だけ → 列に出さない（設定値・計量値がある G3 は後ろに足す）
        var haigo = new[] { new HaigoTanniJoho(BIN_SO2, 1000m) };
        var nyuryoku = Tanjun(new[] { D(BIN_SO1, null, null, 3.0m), D(BIN_SO2, 1000m, 1000m), D(BIN_SO3, 10m, null) })
            with { HaigoTanni = haigo };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(BIN_SO2, kekka.Retsu[RETSU_SO1].BinNo);
        Assert.Equal(BIN_SO3, kekka.Retsu[RETSU_SO2].BinNo);
        Assert.Null(kekka.Retsu[RETSU_SO3].BinNo);
        Assert.Empty(kekka.Keikoku);
    }

    [Fact]
    public void 未使用のビンに動荷重の値があれば計に入れず警告を残す()
    {
        // 細骨材② を計量ビンマスタで未使用にした。動荷重には値がある → 帳票に出さず、警告で知らせる
        var haigo = new[] { new HaigoTanniJoho(BIN_SAI1, 800m) };
        var nyuryoku = Tanjun(new[] { D(BIN_SAI1, 800m, 810m), D(BIN_SAI2, 50m, 51m) }, bins: HyojunBins(BIN_SAI2))
            with { HaigoTanni = haigo };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(800.0m, kekka.TanniA[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.DoesNotContain(kekka.Retsu, r => r.BinNo == BIN_SAI2);
        string keikoku = Assert.Single(kekka.Keikoku);
        Assert.Equal("ビン " + BIN_SAI2 + "（細骨材）は計量ビンマスタで未使用のため、帳票に出していません。", keikoku);
    }

    [Fact]
    public void 未使用のビンに表面水率だけなら警告しない()
    {
        var haigo = new[] { new HaigoTanniJoho(BIN_SAI1, 800m) };
        var nyuryoku = Tanjun(new[] { D(BIN_SAI1, 800m, 810m), D(BIN_SAI2, null, null, 4.0m) }, bins: HyojunBins(BIN_SAI2))
            with { HaigoTanni = haigo };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Empty(kekka.Keikoku);
    }

    [Fact]
    public void 計量ビンマスタにないビンに動荷重の値があれば計に入れずビンごとに一つ警告を残す()
    {
        // ビン 99 は計量ビンマスタにない（ビンを消した後の動荷重など）。2バッチ分あっても警告は1つ
        var haigo = new[] { new HaigoTanniJoho(BIN_SAI1, 800m) };
        var nyuryoku = Tanjun(new[] { D(BIN_SAI1, 800m, 810m), D(99, 50m, 51m), new DokajuJoho(2, 99, 1m, 50m, 51m, null) })
            with { HaigoTanni = haigo };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(800.0m, kekka.TanniA[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.DoesNotContain(kekka.Retsu, r => r.BinNo == 99);
        string keikoku = Assert.Single(kekka.Keikoku);
        Assert.Equal("ビン 99 は計量ビンマスタにないため、帳票に出していません。", keikoku);
    }

    [Fact]
    public void プレビューの警告は警告のある伝票の出荷日と伝票Noと警告をまとめる()
    {
        var bins = new[] { new BinJoho(3, 1, "セメントA", 0, true), new BinJoho(9, 1, "セメントB", 0, true) };
        var haigo = new[] { new HaigoTanniJoho(9, 300m) };
        var afure = Tanjun(new[] { D(3, 50m, 50m), D(9, 300m, 303m) }, bins: bins) with { HaigoTanni = haigo };
        afure = afure with { Header = afure.Header with { ShukkaBi = "2026-12-01", ShukkaNo = "001-01", RuikeiDaisu = 2 } };
        var futsu = Tanjun(new[] { D(9, 300m, 303m) }, bins: bins) with { HaigoTanni = haigo };
        futsu = futsu with { Header = futsu.Header with { ShukkaBi = "2026-12-01", ShukkaNo = "001-02", RuikeiDaisu = 1 } };

        string? msg = FrmTanniryoPreview.GetKeikokuMessage(new[] { TanniryoCalc.Keisan(afure), TanniryoCalc.Keisan(futsu) });

        Assert.NotNull(msg);
        // 出荷日と出荷No-枝番と伝票No（その予定の累計台数）で伝票がわかる
        Assert.Contains("2026-12-01 出荷No 001-01 の伝票No 2: ビン 3（セメント）は", msg);
        Assert.DoesNotContain("001-02-01", msg);
    }

    [Fact]
    public void プレビューの警告は警告がなければ出さない()
    {
        var nyuryoku = Tanjun(new[] { D(BIN_CEMENT, 300m, 303m) });

        Assert.Null(FrmTanniryoPreview.GetKeikokuMessage(new[] { TanniryoCalc.Keisan(nyuryoku) }));
    }
}
