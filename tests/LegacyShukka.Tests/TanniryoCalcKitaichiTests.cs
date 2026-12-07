using LegacyShukka.Report;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 設計書9「1件目の期待値」（12/01 の伝票No 001-01-01）の判定まわり（〔A〕、計量値計、〔B〕、差、合否）を確かめる。
/// 順算・逆算の行は TanniryoJunsanGyakusanTests、印字行は TanniryoInjiGyoTests
/// </summary>
public class TanniryoCalcKitaichiTests
{
    private static readonly TanniryoKekka Kekka = TanniryoCalc.Keisan(TestData.Shukka1201_001_01_01());

    private const int SAI = TanniryoCalc.RETSU_SAIKOTSUZAI_KEI;
    private const int SO = TanniryoCalc.RETSU_SOKOTSUZAI_KEI;

    /// <summary>
    /// 期待値の列: セメント、水、細①、細②、細③、粗①、粗②、混和剤①、混和剤②。
    /// 帳票の列（配合表の順）で持つ。ビン番号は貯蔵ビンの並びなので使わない
    /// </summary>
    private static readonly int[] KitaiRetsu =
    {
        RETSU_CEMENT, RETSU_MIZU, RETSU_SAI1, RETSU_SAI2, RETSU_SAI3, RETSU_SO1, RETSU_SO2, RETSU_EKI1, RETSU_EKI2,
    };

    private static void AssertBins(IReadOnlyList<decimal?> actual, params decimal[] expected)
    {
        for (int i = 0; i < KitaiRetsu.Length; i++)
        {
            Assert.True(expected[i] == actual[KitaiRetsu[i]],
                $"列{KitaiRetsu[i]}: 期待値 {expected[i]}、実際 {actual[KitaiRetsu[i]]?.ToString() ?? "null"}");
        }
    }

    [Fact]
    public void 設定値の単位量A()
    {
        // 桁はビンの計量値の小数桁（水 1、混和剤 2、ほか 0）
        AssertBins(Kekka.TanniA, 302m, 136.7m, 343m, 304m, 221m, 544m, 448m, 3.02m, 1.51m);
        // 細骨材計は丸めた後の各骨材の合計（343 ＋ 304 ＋ 221）
        Assert.Equal(868m, Kekka.TanniA[SAI]);
        Assert.Equal(992m, Kekka.TanniA[SO]);
    }

    [Fact]
    public void 計量値計()
    {
        AssertBins(Kekka.KeiryoKei, 1149m, 515.5m, 1300m, 1158m, 826m, 2065m, 1722m, 11.46m, 5.69m);
    }

    [Fact]
    public void 運搬車1台分平均単位量B()
    {
        AssertBins(Kekka.TanniB, 302m, 135.4m, 342m, 304m, 217m, 543m, 452m, 3.01m, 1.49m);
        Assert.Equal(863m, Kekka.TanniB[SAI]);
        Assert.Equal(995m, Kekka.TanniB[SO]);
    }

    [Fact]
    public void 差()
    {
        Assert.Equal(0m, Kekka.Sa[RETSU_CEMENT]);
        Assert.Equal(-1m, Kekka.Sa[RETSU_MIZU]);
        Assert.Equal(-1m, Kekka.Sa[SAI]);
        Assert.Equal(0m, Kekka.Sa[SO]);
        Assert.Equal(0m, Kekka.Sa[RETSU_EKI1]);
        Assert.Equal(-1m, Kekka.Sa[RETSU_EKI2]);
    }

    [Fact]
    public void すべて合格()
    {
        int[] keisanRetsu = { RETSU_CEMENT, RETSU_MIZU, SAI, SO, RETSU_EKI1, RETSU_EKI2 };
        foreach (int r in keisanRetsu)
        {
            Assert.True(Kekka.Gohi[r], $"列{r} が合格でない");
        }

        var hantei = Kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.Hantei);
        Assert.Equal("合格", hantei.Atai[0]);
        Assert.Equal("合格", hantei.Atai[2]);
    }

    [Fact]
    public void 合否判定基準は差を計算した列だけ()
    {
        Assert.Equal(1m, Kekka.HanteiKijun[RETSU_CEMENT]);
        Assert.Equal(1m, Kekka.HanteiKijun[RETSU_MIZU]);
        Assert.Equal(3m, Kekka.HanteiKijun[SAI]);
        Assert.Equal(3m, Kekka.HanteiKijun[SO]);
        Assert.Equal(3m, Kekka.HanteiKijun[RETSU_EKI1]);
        Assert.Null(Kekka.HanteiKijun[RETSU_SAI1]);
        Assert.Null(Kekka.HanteiKijun[RETSU_ZAI1]);

        var kijun = Kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.HanteiKijun);
        Assert.Equal("±1%", kijun.Atai[0]);
        Assert.Equal("±3%", kijun.Atai[2]);
        Assert.Null(kijun.Atai[3]);
    }

    [Fact]
    public void 骨材の個別の列は差を出さない()
    {
        foreach (int retsu in new[] { RETSU_SAI1, RETSU_SAI2, RETSU_SAI3, RETSU_SO1, RETSU_SO2, RETSU_SO3 })
        {
            Assert.Null(Kekka.Sa[retsu]);
            Assert.Null(Kekka.Gohi[retsu]);
        }
    }

    [Fact]
    public void データがない列は空欄()
    {
        foreach (int retsu in new[] { RETSU_ZAI1, RETSU_ZAI2, RETSU_SO3, RETSU_EKI3 })
        {
            Assert.Null(Kekka.TanniA[retsu]);
            Assert.Null(Kekka.TanniB[retsu]);
            Assert.Null(Kekka.Sa[retsu]);
            Assert.Null(Kekka.HanteiKijun[retsu]);
            Assert.Null(Kekka.GyakusanHaigoChi[retsu]);
            Assert.Null(Kekka.HaigoKeikakuChi[retsu]);
            Assert.Null(Kekka.ShukkaShijiChi[retsu]);
        }
    }

    [Fact]
    public void 配合計画値()
    {
        AssertBins(Kekka.HaigoKeikakuChi, 302m, 172.0m, 337m, 295m, 211m, 541m, 443m, 3.02m, 1.51m);
        Assert.Null(Kekka.HaigoKeikakuChi[SAI]);
    }

    [Fact]
    public void バッチごとの行()
    {
        Assert.Equal(2, Kekka.SetteiChi.Count);
        Assert.Equal(1, Kekka.SetteiChi[0].BatchNo);
        Assert.Equal(2.00m, Kekka.SetteiChi[0].NeriRyo);
        Assert.Equal(614m, Kekka.SetteiChi[0].Atai[RETSU_CEMENT]);
        Assert.Equal(1.75m, Kekka.SetteiChi[1].NeriRyo);
        Assert.Equal(2.68m, Kekka.SetteiChi[1].Atai[RETSU_EKI2]);
        Assert.Equal(804m, Kekka.KeiryoChi[1].Atai[RETSU_SO2]);
        Assert.Equal(5.1m, Kekka.HyomensuiRitsu[0].Atai[RETSU_SAI3]);
        Assert.Null(Kekka.SetteiChi[0].Atai[SAI]);
    }

    [Fact]
    public void バッチの行はバッチ数の小さい順に並べる()
    {
        // 入力の並びがバッチ数の順でなくても、小さい順に並べる。見出しはバッチ数の値
        var moto = TestData.Shukka1201_001_01_01();
        var dokaju = moto.Dokaju.Select(d => d with { BatchNo = d.BatchNo == 1 ? 7 : 5 }).Reverse().ToList();

        var yoryo = TanniryoCalc.Keisan(moto with { Dokaju = dokaju }).ToInjiGyo()
            .Where(g => g.Shubetsu == TanniryoGyoShubetsu.YoryoHenko).ToArray();

        // バッチ数 5（元のバッチ2、練量 1.75）が先
        Assert.Equal(new int?[] { 5, 7 }, yoryo.Select(g => g.BatchNo));
        Assert.Equal(new[] { "(1.75m3)", "(2.00m3)" }, yoryo.Select(g => g.Shomidashi));
    }
}
