using LegacyShukka.Common;
using LegacyShukka.Report;
using Xunit;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 計量印字記録の順算（配合計画値 → 設定値）と逆算（計量値 → 逆算した配合値）の値（印字の文字・桁と行の並びは TanniryoInjiGyoTests）。
/// 期待値は 12/01 の伝票No 001-01-01（設計書9の1件目）を手で計算した値（出荷指示配合値は水 173.0、細骨材① 335。ほかは配合計画値）
/// </summary>
public class TanniryoJunsanGyakusanTests
{
    private static readonly TanniryoKekka Kekka = TanniryoCalc.Keisan(Shukka1201_001_01_01());

    private static decimal? Batch(IReadOnlyList<TanniryoBatchGyo> gyo, int batchNo, int retsu)
        => gyo.Single(g => g.BatchNo == batchNo).Atai[retsu];

    private static decimal? Yon(decimal? v) => Marume.Round(v, 4);

    [Fact]
    public void 出荷指示配合値は指示した値で指示のないビンは配合計画値()
    {
        Assert.Equal(172.0m, Kekka.HaigoKeikakuChi[RETSU_MIZU]);
        Assert.Equal(173.0m, Kekka.ShukkaShijiChi[RETSU_MIZU]);
        Assert.Equal(335m, Kekka.ShukkaShijiChi[RETSU_SAI1]);
        Assert.Equal(302m, Kekka.ShukkaShijiChi[RETSU_CEMENT]);

        // 指示を持たない入力（ShijiRyo が null）は配合計画値をそのまま使う
        var nyuryoku = Shukka1201_001_01_01();
        nyuryoku = nyuryoku with { HaigoTanni = nyuryoku.HaigoTanni.Select(h => h with { ShijiRyo = null }).ToList() };
        TanniryoKekka k = TanniryoCalc.Keisan(nyuryoku);
        Assert.Equal(172.0m, k.ShukkaShijiChi[RETSU_MIZU]);
        Assert.Equal(337m, k.ShukkaShijiChi[RETSU_SAI1]);
    }

    [Fact]
    public void 容積保証は出荷指示配合値に容積割増を掛けて計量値の桁に丸める()
    {
        Assert.Equal(306.53m, Kekka.YosekiHosho[RETSU_CEMENT]);
        Assert.Equal(175.595m, Kekka.YosekiHosho[RETSU_MIZU]);
        Assert.Equal(340.025m, Kekka.YosekiHosho[RETSU_SAI1]);
        Assert.Equal(3.0653m, Kekka.YosekiHosho[RETSU_EKI1]);
        // 丸めは KEIRYO_KETA（水 1、混和剤 2、ほか 0）
        Assert.Equal(307m, Kekka.JunsanMarume[RETSU_CEMENT]);
        Assert.Equal(175.6m, Kekka.JunsanMarume[RETSU_MIZU]);
        Assert.Equal(340m, Kekka.JunsanMarume[RETSU_SAI1]);
        Assert.Equal(450m, Kekka.JunsanMarume[RETSU_SO2]);
        Assert.Equal(3.07m, Kekka.JunsanMarume[RETSU_EKI1]);
        Assert.Equal(1.53m, Kekka.JunsanMarume[RETSU_EKI2]);
    }

    [Fact]
    public void 表面水補正は骨材に表面水を足し水から骨材の表面水の合計を引く()
    {
        // 1バッチ目: 細① 340 × 1.026 = 348.84。水 175.6 −（340×0.026 + 299×0.034 + 214×0.051 + 549×0.006 + 450×0.013）= 136.536
        Assert.Equal(348.84m, Batch(Kekka.HyomensuiHosei, 1, RETSU_SAI1));
        Assert.Equal(552.294m, Batch(Kekka.HyomensuiHosei, 1, RETSU_SO1));
        Assert.Equal(136.536m, Batch(Kekka.HyomensuiHosei, 1, RETSU_MIZU));
        Assert.Equal(141.298m, Batch(Kekka.HyomensuiHosei, 2, RETSU_MIZU));
        // セメント・混和剤は表面水補正の行は空欄
        Assert.Null(Batch(Kekka.HyomensuiHosei, 1, RETSU_CEMENT));
        Assert.Null(Batch(Kekka.HyomensuiHosei, 1, RETSU_EKI1));
    }

    [Fact]
    public void 表面水補正値は骨材がプラスで水がマイナスの補正する量()
    {
        // 1バッチ目: 細① 340 × 0.026 = 8.84。水 −（8.84 + 10.166 + 10.914 + 3.294 + 5.85）= −39.064
        Assert.Equal(8.84m, Batch(Kekka.HyomensuiHoseiChi, 1, RETSU_SAI1));
        Assert.Equal(10.166m, Batch(Kekka.HyomensuiHoseiChi, 1, RETSU_SAI2));
        Assert.Equal(5.85m, Batch(Kekka.HyomensuiHoseiChi, 1, RETSU_SO2));
        Assert.Equal(-39.064m, Batch(Kekka.HyomensuiHoseiChi, 1, RETSU_MIZU));
        Assert.Equal(-34.302m, Batch(Kekka.HyomensuiHoseiChi, 2, RETSU_MIZU));
        Assert.Null(Batch(Kekka.HyomensuiHoseiChi, 1, RETSU_CEMENT));
        Assert.Null(Batch(Kekka.HyomensuiHoseiChi, 1, RETSU_EKI1));
        // 表面水補正 ＝ 丸め ＋ 表面水補正値
        foreach (int retsu in new[] { RETSU_MIZU, RETSU_SAI1, RETSU_SAI3, RETSU_SO1 })
        {
            Assert.Equal(Batch(Kekka.HyomensuiHosei, 2, retsu), Kekka.JunsanMarume[retsu] + Batch(Kekka.HyomensuiHoseiChi, 2, retsu));
        }
    }

    [Fact]
    public void 容量変更はバッチの練量を掛け丸めると設定値()
    {
        // 表面水補正がない列は出荷指示配合値に練量を掛ける
        Assert.Equal(614m, Batch(Kekka.YoryoHenko, 1, RETSU_CEMENT));
        Assert.Equal(273.072m, Batch(Kekka.YoryoHenko, 1, RETSU_MIZU));
        Assert.Equal(537.25m, Batch(Kekka.YoryoHenko, 2, RETSU_CEMENT));
        Assert.Equal(608.09m, Batch(Kekka.YoryoHenko, 2, RETSU_SAI1));
        Assert.Equal(5.3725m, Batch(Kekka.YoryoHenko, 2, RETSU_EKI1));

        Assert.Equal(new decimal?[] { 614m, 273.1m, 698m, 618m, 450m, 1105m, 912m, 6.14m, 3.06m },
            Junban(Kekka.JunsanSetteiChi.Single(g => g.BatchNo == 1).Atai));
        Assert.Equal(new decimal?[] { 537m, 247.3m, 608m, 539m, 392m, 967m, 795m, 5.37m, 2.68m },
            Junban(Kekka.JunsanSetteiChi.Single(g => g.BatchNo == 2).Atai));
    }

    [Fact]
    public void 設定値単位量は設定値を練量と容積割増で割る()
    {
        // 614 ÷ 2.00 ÷ 1.015 = 302.46…
        Assert.Equal(302.4631m, Yon(Batch(Kekka.SetteiTanni, 1, RETSU_CEMENT)));
        Assert.Equal(134.5320m, Yon(Batch(Kekka.SetteiTanni, 1, RETSU_MIZU)));
        Assert.Equal(139.2259m, Yon(Batch(Kekka.SetteiTanni, 2, RETSU_MIZU)));
    }

    [Fact]
    public void 逆算の容量変更と表面水補正()
    {
        // 計量値 ÷ 練量。1バッチ目の水 269.7 ÷ 2.00 = 134.85
        Assert.Equal(134.85m, Batch(Kekka.GyakuYoryoHenko, 1, RETSU_MIZU));
        Assert.Equal(346.5m, Batch(Kekka.GyakuYoryoHenko, 1, RETSU_SAI1));
        Assert.Equal(305.7143m, Yon(Batch(Kekka.GyakuYoryoHenko, 2, RETSU_CEMENT)));
        // 骨材は表面水を除き、除いた分を水に戻す
        Assert.Equal(337.7193m, Yon(Batch(Kekka.GyakuHyomensuiHosei, 1, RETSU_SAI1)));
        Assert.Equal(173.6591m, Yon(Batch(Kekka.GyakuHyomensuiHosei, 1, RETSU_MIZU)));
        Assert.Equal(174.6255m, Yon(Batch(Kekka.GyakuHyomensuiHosei, 2, RETSU_MIZU)));
        Assert.Null(Batch(Kekka.GyakuHyomensuiHosei, 1, RETSU_CEMENT));
    }

    [Fact]
    public void 逆算の表面水補正値は骨材がマイナスで水がプラス()
    {
        // 1バッチ目: 細① 346.5 ÷ 1.026 − 346.5 = −8.7807…。水は骨材から除いた分の合計 38.8091…
        Assert.Equal(-8.7807m, Yon(Batch(Kekka.GyakuHyomensuiHoseiChi, 1, RETSU_SAI1)));
        Assert.Equal(-5.8904m, Yon(Batch(Kekka.GyakuHyomensuiHoseiChi, 1, RETSU_SO2)));
        Assert.Equal(38.8091m, Yon(Batch(Kekka.GyakuHyomensuiHoseiChi, 1, RETSU_MIZU)));
        Assert.Equal(34.1684m, Yon(Batch(Kekka.GyakuHyomensuiHoseiChi, 2, RETSU_MIZU)));
        Assert.Null(Batch(Kekka.GyakuHyomensuiHoseiChi, 1, RETSU_CEMENT));
        // 表面水補正 ＝ 容量変更 ＋ 表面水補正値
        foreach (int retsu in new[] { RETSU_MIZU, RETSU_SAI2, RETSU_SO1 })
        {
            Assert.Equal(Batch(Kekka.GyakuHyomensuiHosei, 1, retsu),
                Batch(Kekka.GyakuYoryoHenko, 1, retsu) + Batch(Kekka.GyakuHyomensuiHoseiChi, 1, retsu));
        }
    }

    [Fact]
    public void 逆算の丸めと容積保証()
    {
        Assert.Equal(new decimal?[] { 307m, 173.7m, 338m, 298m, 210m, 548m, 453m, 3.04m, 1.52m },
            Junban(Kekka.GyakuMarume.Single(g => g.BatchNo == 1).Atai));
        Assert.Equal(302.4631m, Yon(Batch(Kekka.GyakuYosekiHosho, 1, RETSU_CEMENT)));
        Assert.Equal(171.1330m, Yon(Batch(Kekka.GyakuYosekiHosho, 1, RETSU_MIZU)));
        Assert.Equal(new decimal?[] { 302m, 171.1m, 333m, 294m, 207m, 540m, 446m, 3.00m, 1.50m },
            Junban(Kekka.GyakuMarume2.Single(g => g.BatchNo == 1).Atai));
        Assert.Equal(new decimal?[] { 301m, 172.0m, 334m, 297m, 207m, 539m, 448m, 3.02m, 1.49m },
            Junban(Kekka.GyakuMarume2.Single(g => g.BatchNo == 2).Atai));
    }

    [Fact]
    public void 練量がないバッチと指示のないビンは順算と逆算が空欄()
    {
        var nyuryoku = Shukka1201_001_01_01();
        var dokaju = nyuryoku.Dokaju.Select(d => d.BatchNo == 2 ? d with { NeriRyo = null } : d).ToList();
        var haigo = nyuryoku.HaigoTanni.Where(h => h.BinNo != BIN_EKI2).ToList();
        TanniryoKekka k = TanniryoCalc.Keisan(nyuryoku with { Dokaju = dokaju, HaigoTanni = haigo });

        Assert.Null(Batch(k.YoryoHenko, 2, RETSU_CEMENT));
        Assert.Null(Batch(k.JunsanSetteiChi, 2, RETSU_CEMENT));
        Assert.Null(Batch(k.GyakuYoryoHenko, 2, RETSU_CEMENT));
        Assert.NotNull(Batch(k.YoryoHenko, 1, RETSU_CEMENT));
        // 混和剤②は配合にないが動荷重に値があるので列はある。指示がないので順算は空欄、計量値からの逆算は出す
        Assert.Null(k.ShukkaShijiChi[RETSU_EKI2]);
        Assert.Null(Batch(k.JunsanSetteiChi, 1, RETSU_EKI2));
        Assert.Equal(1.52m, Batch(k.GyakuMarume, 1, RETSU_EKI2));
    }

    [Fact]
    public void バッチごとの計量時刻()
    {
        Assert.Equal(new[] { "08:12", "08:16" }, Kekka.BatchJikoku);
    }

    /// <summary>001-01-01 の9列（セメント、水、細①②③、粗①②、混和剤①②）の順に並べる</summary>
    private static decimal?[] Junban(IReadOnlyList<decimal?> atai)
    {
        int[] retsu = { RETSU_CEMENT, RETSU_MIZU, RETSU_SAI1, RETSU_SAI2, RETSU_SAI3, RETSU_SO1, RETSU_SO2, RETSU_EKI1, RETSU_EKI2 };
        return retsu.Select(r => atai[r]).ToArray();
    }
}
