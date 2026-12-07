using LegacyShukka.Report;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 設計書9「1件目の期待値」（出荷No 901-02）をすべて確かめる
/// </summary>
public class TanniryoCalcKitaichiTests
{
    private static readonly TanniryoKekka Kekka = TanniryoCalc.Keisan(TestData.Shukka90102());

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
    public void 既定のビンの並びでは材料が配合表の順の列に入る()
    {
        // ビン 8 セメント → 列 0、ビン 7 水 → 列 3、ビン 4〜6 細骨材 → 列 4〜6、ビン 1・2 粗骨材 → 列 8・9。
        // この配合（A04163）で使わないビン（混和材、粗骨材 G3、混和剤 AE3）の列は空ける
        Assert.Equal(BIN_CEMENT, Kekka.Retsu[RETSU_CEMENT].BinNo);
        Assert.Equal(BIN_MIZU, Kekka.Retsu[RETSU_MIZU].BinNo);
        Assert.Equal(BIN_SAI1, Kekka.Retsu[RETSU_SAI1].BinNo);
        Assert.Equal(BIN_SAI3, Kekka.Retsu[RETSU_SAI3].BinNo);
        Assert.Equal(BIN_SO1, Kekka.Retsu[RETSU_SO1].BinNo);
        Assert.Equal(BIN_SO2, Kekka.Retsu[RETSU_SO2].BinNo);
        Assert.Equal(BIN_EKI1, Kekka.Retsu[RETSU_EKI1].BinNo);
        Assert.Equal(BIN_EKI2, Kekka.Retsu[RETSU_EKI2].BinNo);
        foreach (int retsu in new[] { RETSU_ZAI1, RETSU_ZAI2, RETSU_SO3, RETSU_EKI3, SAI, SO })
        {
            Assert.Null(Kekka.Retsu[retsu].BinNo);
        }
    }

    [Fact]
    public void 列は15列で見出しはビンの材料名と計()
    {
        Assert.Equal(15, Kekka.Retsu.Count);
        string[] expected =
        {
            "セメント", "混和材①", "混和材②", "水", "細骨材①", "細骨材②", "細骨材③", "細骨材計",
            "粗骨材①", "粗骨材②", "粗骨材③", "粗骨材計", "混和剤①", "混和剤②", "混和剤③",
        };
        Assert.Equal(expected, Kekka.Retsu.Select(r => r.Midashi).ToArray());
        Assert.True(Kekka.Retsu[SAI].IsKei);
        Assert.True(Kekka.Retsu[SO].IsKei);
    }

    [Fact]
    public void 設定計()
    {
        AssertBins(Kekka.SetteiKei, 1149m, 516.3m, 1314m, 1159m, 842m, 2072m, 1706m, 11.49m, 5.75m);
    }

    [Fact]
    public void 設定値の単位量A()
    {
        AssertBins(Kekka.TanniA, 301.9m, 135.6m, 345.2m, 304.5m, 221.2m, 544.4m, 448.2m, 3.0187m, 1.5107m);
        Assert.Equal(870.9m, Kekka.TanniA[SAI]);
        Assert.Equal(992.6m, Kekka.TanniA[SO]);
    }

    [Fact]
    public void 計量値計()
    {
        AssertBins(Kekka.KeiryoKei, 1149m, 515.5m, 1300m, 1158m, 826m, 2065m, 1722m, 11.46m, 5.69m);
    }

    [Fact]
    public void 運搬車1台分平均単位量B()
    {
        AssertBins(Kekka.TanniB, 301.9m, 135.4m, 341.5m, 304.2m, 217.0m, 542.5m, 452.4m, 3.0108m, 1.4949m);
        // 丸める前の合計なら 862.8 になる。丸めた後の合計で 862.7
        Assert.Equal(862.7m, Kekka.TanniB[SAI]);
        Assert.Equal(994.9m, Kekka.TanniB[SO]);
    }

    [Fact]
    public void 表面水率の平均()
    {
        Assert.Equal(2.4m, Kekka.HyomensuiRitsuHeikin[RETSU_SAI1]);
        Assert.Equal(3.2m, Kekka.HyomensuiRitsuHeikin[RETSU_SAI2]);
        Assert.Equal(4.9m, Kekka.HyomensuiRitsuHeikin[RETSU_SAI3]);
        Assert.Equal(0.6m, Kekka.HyomensuiRitsuHeikin[RETSU_SO1]);
        Assert.Equal(1.2m, Kekka.HyomensuiRitsuHeikin[RETSU_SO2]);
        Assert.Null(Kekka.HyomensuiRitsuHeikin[RETSU_CEMENT]);
        Assert.Null(Kekka.HyomensuiRitsuHeikin[RETSU_MIZU]);
        Assert.Null(Kekka.HyomensuiRitsuHeikin[SAI]);
    }

    [Fact]
    public void 差()
    {
        Assert.Equal(0m, Kekka.Sa[RETSU_CEMENT]);
        Assert.Equal(0m, Kekka.Sa[RETSU_MIZU]);
        Assert.Equal(-1m, Kekka.Sa[SAI]);
        Assert.Equal(0m, Kekka.Sa[SO]);
        Assert.Equal(0m, Kekka.Sa[RETSU_EKI1]);
        Assert.Equal(-1m, Kekka.Sa[RETSU_EKI2]);
    }

    [Fact]
    public void 差の表示()
    {
        var sa = Kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.Sa);
        Assert.Equal("0%", sa.Atai[RETSU_CEMENT]);
        Assert.Equal("0%", sa.Atai[RETSU_MIZU]);
        Assert.Equal("-1%", sa.Atai[SAI]);
        Assert.Equal("0%", sa.Atai[SO]);
        Assert.Equal("0%", sa.Atai[RETSU_EKI1]);
        Assert.Equal("-1%", sa.Atai[RETSU_EKI2]);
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
        Assert.Equal("合格", hantei.Atai[RETSU_CEMENT]);
        Assert.Equal("合格", hantei.Atai[SAI]);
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
        Assert.Equal("±1%", kijun.Atai[RETSU_CEMENT]);
        Assert.Equal("±3%", kijun.Atai[SAI]);
        Assert.Null(kijun.Atai[RETSU_SAI1]);
    }

    [Fact]
    public void 骨材の表面水戻し量()
    {
        Assert.Equal(36.3m, Kekka.ModoshiRyo[RETSU_MIZU]);
        Assert.Equal(-8.1m, Kekka.ModoshiRyo[RETSU_SAI1]);
        Assert.Equal(-9.4m, Kekka.ModoshiRyo[RETSU_SAI2]);
        Assert.Equal(-10.3m, Kekka.ModoshiRyo[RETSU_SAI3]);
        Assert.Equal(-3.2m, Kekka.ModoshiRyo[RETSU_SO1]);
        Assert.Equal(-5.3m, Kekka.ModoshiRyo[RETSU_SO2]);
        Assert.Null(Kekka.ModoshiRyo[RETSU_CEMENT]);
        Assert.Null(Kekka.ModoshiRyo[RETSU_EKI1]);
        Assert.Null(Kekka.ModoshiRyo[SAI]);
        Assert.Null(Kekka.ModoshiRyo[SO]);
    }

    [Fact]
    public void 骨材の表面水戻し後と逆算後()
    {
        AssertBins(Kekka.ModoshiGo, 301.9m, 171.7m, 333.4m, 294.8m, 206.7m, 539.3m, 447.1m, 3.0108m, 1.4949m);
        AssertBins(Kekka.GyakusanGo, 301.9m, 171.7m, 333.4m, 294.8m, 206.7m, 539.3m, 447.1m, 3.0108m, 1.4949m);
        Assert.Null(Kekka.ModoshiGo[SAI]);
        Assert.Null(Kekka.ModoshiGo[SO]);
        Assert.Null(Kekka.GyakusanGo[SAI]);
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
            Assert.Null(Kekka.SetteiKei[retsu]);
            Assert.Null(Kekka.TanniA[retsu]);
            Assert.Null(Kekka.TanniB[retsu]);
            Assert.Null(Kekka.Sa[retsu]);
            Assert.Null(Kekka.HanteiKijun[retsu]);
            Assert.Null(Kekka.ModoshiGo[retsu]);
            Assert.Null(Kekka.HaigoKeikakuChi[retsu]);
        }
    }

    [Fact]
    public void 配合計画値と混合比率()
    {
        Assert.Equal(302m, Kekka.HaigoKeikakuChi[RETSU_CEMENT]);
        Assert.Equal(3.02m, Kekka.HaigoKeikakuChi[RETSU_EKI1]);
        Assert.Equal(40m, Kekka.KongoHiritsu[RETSU_SAI1]);
        Assert.Equal(45m, Kekka.KongoHiritsu[RETSU_SO2]);
        Assert.Null(Kekka.KongoHiritsu[RETSU_CEMENT]);
    }

    [Fact]
    public void バッチごとの行()
    {
        Assert.Equal(2, Kekka.SetteiChi.Count);
        Assert.Equal(1, Kekka.SetteiChi[0].BatchNo);
        Assert.Equal(2.00m, Kekka.SetteiChi[0].NeriRyo);
        Assert.Equal(613m, Kekka.SetteiChi[0].Atai[RETSU_CEMENT]);
        Assert.Equal(1.75m, Kekka.SetteiChi[1].NeriRyo);
        Assert.Equal(2.68m, Kekka.SetteiChi[1].Atai[RETSU_EKI2]);
        Assert.Equal(804m, Kekka.KeiryoChi[1].Atai[RETSU_SO2]);
        Assert.Equal(5.1m, Kekka.HyomensuiRitsu[0].Atai[RETSU_SAI3]);
        Assert.Null(Kekka.SetteiChi[0].Atai[SAI]);
    }

    [Fact]
    public void 印字行の見出しと桁()
    {
        var gyo = Kekka.ToInjiGyo();

        var settei1 = gyo.First(g => g.Shubetsu == TanniryoGyoShubetsu.SetteiChi);
        Assert.Equal("設定値", settei1.Daimidashi);
        Assert.Equal("1バッチ目 練量 2.00", settei1.Shomidashi);
        Assert.Equal("613", settei1.Atai[RETSU_CEMENT]);
        Assert.Equal("6.13", settei1.Atai[RETSU_EKI1]);
        Assert.Equal("270.9", settei1.Atai[RETSU_MIZU]);

        var a = gyo.Single(g => g.Shubetsu == TanniryoGyoShubetsu.TanniA);
        Assert.Equal("301.9", a.Atai[RETSU_CEMENT]);
        Assert.Equal("135.6", a.Atai[RETSU_MIZU]);
        Assert.Equal("3.0187", a.Atai[RETSU_EKI1]);
        Assert.Equal("870.9", a.Atai[SAI]);
        Assert.Null(a.Atai[RETSU_ZAI1]);

        var heikin = gyo.Single(g => g.Shubetsu == TanniryoGyoShubetsu.HyomensuiRitsuHeikin);
        Assert.Equal("2.4", heikin.Atai[RETSU_SAI1]);

        var modoshi = gyo.Single(g => g.Shubetsu == TanniryoGyoShubetsu.ModoshiRyo);
        Assert.Equal("36.3", modoshi.Atai[RETSU_MIZU]);
        Assert.Equal("-10.3", modoshi.Atai[RETSU_SAI3]);
    }

    [Fact]
    public void 何バッチ目はバッチ数の値をそのまま出し値は変わらない()
    {
        // バッチ数が 3、4 の伝票として同じデータを計算する（当日累計バッチ数は帳票に出さない）
        var moto = TestData.Shukka90102();
        var nyuryoku = moto with { Dokaju = moto.Dokaju.Select(d => d with { BatchNo = d.BatchNo + 2 }).ToList() };

        var gyo = TanniryoCalc.Keisan(nyuryoku).ToInjiGyo();
        var motoGyo = Kekka.ToInjiGyo();

        Assert.Equal(motoGyo.Select(g => string.Join("|", g.Atai)), gyo.Select(g => string.Join("|", g.Atai)));
        var settei = gyo.Where(g => g.Shubetsu == TanniryoGyoShubetsu.SetteiChi).ToArray();
        Assert.Equal("3バッチ目 練量 2.00", settei[0].Shomidashi);
        Assert.Equal("4バッチ目 練量 1.75", settei[1].Shomidashi);
    }

    [Fact]
    public void バッチの行はバッチ数の小さい順に並べる()
    {
        // 入力の並びがバッチ数の順でなくても、小さい順に並べる。見出しはバッチ数の値
        var moto = TestData.Shukka90102();
        var dokaju = moto.Dokaju.Select(d => d with { BatchNo = d.BatchNo == 1 ? 7 : 5 }).Reverse().ToList();

        var settei = TanniryoCalc.Keisan(moto with { Dokaju = dokaju }).ToInjiGyo()
            .Where(g => g.Shubetsu == TanniryoGyoShubetsu.SetteiChi).ToArray();

        // バッチ数 5（元のバッチ2、練量 1.75）が先
        Assert.Equal("5バッチ目 練量 1.75", settei[0].Shomidashi);
        Assert.Equal("7バッチ目 練量 2.00", settei[1].Shomidashi);
    }

    [Fact]
    public void 印字行の順番()
    {
        var shubetsu = Kekka.ToInjiGyo().Select(g => g.Shubetsu).ToArray();
        var expected = new[]
        {
            TanniryoGyoShubetsu.KongoHiritsu,
            TanniryoGyoShubetsu.HaigoKeikakuChi,
            TanniryoGyoShubetsu.HyomensuiRitsu,
            TanniryoGyoShubetsu.HyomensuiRitsu,
            TanniryoGyoShubetsu.HyomensuiRitsuHeikin,
            TanniryoGyoShubetsu.SetteiChi,
            TanniryoGyoShubetsu.SetteiChi,
            TanniryoGyoShubetsu.SetteiKei,
            TanniryoGyoShubetsu.TanniA,
            TanniryoGyoShubetsu.KeiryoChi,
            TanniryoGyoShubetsu.KeiryoChi,
            TanniryoGyoShubetsu.KeiryoKei,
            TanniryoGyoShubetsu.TanniB,
            TanniryoGyoShubetsu.Sa,
            TanniryoGyoShubetsu.HanteiKijun,
            TanniryoGyoShubetsu.Hantei,
            TanniryoGyoShubetsu.ModoshiRyo,
            TanniryoGyoShubetsu.ModoshiGo,
            TanniryoGyoShubetsu.GyakusanGo,
        };
        Assert.Equal(expected, shubetsu);
        Assert.All(Kekka.ToInjiGyo(), g => Assert.Equal(15, g.Atai.Count));
    }
}
