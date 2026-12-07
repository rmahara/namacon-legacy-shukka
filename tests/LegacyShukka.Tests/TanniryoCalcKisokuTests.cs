using LegacyShukka.Report;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 計算の決まり（境界値、丸め、空欄の扱い、戻し量）を確かめる
/// 製造量 1、容積割増 1 なので、設定値と計量値がそのまま A と B になる
/// </summary>
public class TanniryoCalcKisokuTests
{
    /// <summary>既定の13ビンをすべて使う配合で、ビン番号の列の位置</summary>
    private static int R(int binNo) => TanniryoCalc.GetBinRetsu(HyojunBins(), ZENBIN).Retsu[binNo];

    /// <summary>既定の13ビンのビン番号</summary>
    private static readonly int[] ZENBIN = HyojunBins().Select(b => b.BinNo).ToArray();

    // ビン番号（既定の並び）
    private const int CEMENT = BIN_CEMENT;  // 判定基準 ±1%
    private const int MIZU = BIN_MIZU;      // 判定基準 ±1%
    private const int SAI1 = BIN_SAI1;
    private const int SAI2 = BIN_SAI2;
    private const int SO1 = BIN_SO1;
    private const int ZAI1 = BIN_EKI1;      // 混和剤① 判定基準 ±3%

    [Theory]
    [InlineData(100.0, 101.0, 1, true)]    // ちょうど +基準 は合格
    [InlineData(100.0, 99.0, -1, true)]    // ちょうど -基準 は合格
    [InlineData(100.0, 102.0, 2, false)]   // 超えたら不合格
    [InlineData(100.0, 98.0, -2, false)]
    [InlineData(100.0, 100.0, 0, true)]
    public void 合否の境界値(double a, double b, int sa, bool gokaku)
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, (decimal)a, (decimal)b) }));

        Assert.Equal((decimal)sa, kekka.Sa[R(CEMENT)]);
        Assert.Equal(gokaku, kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void 丸めた後の差で判定する_切り捨てで合格()
    {
        // 差 1.4% → 丸めて 1% → 合格
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100.0m, 101.4m) }));

        Assert.Equal(1m, kekka.Sa[R(CEMENT)]);
        Assert.True(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void 丸めた後の差で判定する_切り上げで不合格()
    {
        // 差 1.5% → 丸めて 2% → 不合格（四捨五入）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100.0m, 101.5m) }));

        Assert.Equal(2m, kekka.Sa[R(CEMENT)]);
        Assert.False(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void マイナスの差も丸めた後の差で判定する_切り捨てで合格()
    {
        // 差 -1.4% → 丸めて -1% → 判定基準 ±1% で合格
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100.0m, 98.6m) }));

        Assert.Equal(-1m, kekka.Sa[R(CEMENT)]);
        Assert.Equal(1m, kekka.HanteiKijun[R(CEMENT)]);
        Assert.True(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void マイナスの差も丸めた後の差で判定する_切り上げで不合格()
    {
        // 差 -1.5% → 丸めて -2% → 不合格（四捨五入。0 から遠い方へ丸める）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100.0m, 98.5m) }));

        Assert.Equal(-2m, kekka.Sa[R(CEMENT)]);
        Assert.False(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void マイナスの差のちょうど半分は0から遠い方へ丸めて合格()
    {
        // 差 -0.5% → 丸めて -1% → 判定基準 ±1% で合格
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 200.0m, 199.0m) }));

        Assert.Equal(-1m, kekka.Sa[R(CEMENT)]);
        Assert.True(kekka.Gohi[R(CEMENT)]);
        var sa = kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.Sa);
        Assert.Equal("-1%", sa.Atai[R(CEMENT)]);
    }

    [Fact]
    public void 差の桁を1にすると小数1桁で判定する()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100.0m, 101.04m) }, gosaInjiKeta: 1));

        // B = 101.0（TANNI_KETA 1）、差 = 1.0
        Assert.Equal(1.0m, kekka.Sa[R(CEMENT)]);
        Assert.True(kekka.Gohi[R(CEMENT)]);
        var sa = kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.Sa);
        Assert.Equal("+1.0%", sa.Atai[R(CEMENT)]);
    }

    [Fact]
    public void 差は丸めた後のAとBで計算する()
    {
        // 丸める前: A 100.04、B 101.46 → 差 1.419% → 1%（合格）
        // 丸めた後: A 100.0、B 101.5 → 差 1.5% → 2%（不合格）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100.04m, 101.46m) }));

        Assert.Equal(100.0m, kekka.TanniA[R(CEMENT)]);
        Assert.Equal(101.5m, kekka.TanniB[R(CEMENT)]);
        Assert.Equal(2m, kekka.Sa[R(CEMENT)]);
        Assert.False(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void 差の表示は正にプラスを付ける()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100m, 101m), D(MIZU, 100m, 99m), D(ZAI1, 1m, 1m) }));
        var sa = kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.Sa);

        Assert.Equal("+1%", sa.Atai[R(CEMENT)]);
        Assert.Equal("-1%", sa.Atai[R(MIZU)]);
        Assert.Equal("0%", sa.Atai[R(ZAI1)]);
    }

    [Fact]
    public void 負の小さい差は0パーセントと表示する()
    {
        // 差 -0.2% → 丸めて 0（-0 と表示しない）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 1000m, 998m) }));
        var sa = kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.Sa);

        Assert.Equal("0%", sa.Atai[R(CEMENT)]);
    }

    [Fact]
    public void Aが0のときは差を計算しない()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 0m, 5m) }));

        Assert.Equal(0m, kekka.TanniA[R(CEMENT)]);
        Assert.Null(kekka.Sa[R(CEMENT)]);
        Assert.Null(kekka.HanteiKijun[R(CEMENT)]);
        Assert.Null(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void Aが空欄のときは差を計算しない()
    {
        // 設定値がなく計量値だけある
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, null, 100m) }));

        Assert.Null(kekka.TanniA[R(CEMENT)]);
        Assert.Equal(100.0m, kekka.TanniB[R(CEMENT)]);
        Assert.Null(kekka.Sa[R(CEMENT)]);
        Assert.Null(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void Bが空欄のときは差を計算しない()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100m, null) }));

        Assert.Equal(100.0m, kekka.TanniA[R(CEMENT)]);
        Assert.Null(kekka.TanniB[R(CEMENT)]);
        Assert.Null(kekka.Sa[R(CEMENT)]);
        Assert.Null(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void 値0と空欄を区別する()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 0m, 0m) }));
        var a = kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.TanniA);

        Assert.Equal("0.0", a.Atai[R(CEMENT)]);
        Assert.Null(a.Atai[R(MIZU)]);
    }

    [Fact]
    public void 骨材の個別の列は差を出さず計の列だけ差を出す()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[]
        {
            D(SAI1, 100m, 110m), D(SAI2, 100m, 100m), D(SO1, 200m, 200m),
        }));

        Assert.Null(kekka.Sa[R(SAI1)]);
        Assert.Null(kekka.Sa[R(SAI2)]);
        Assert.Null(kekka.Sa[R(SO1)]);
        Assert.Null(kekka.HanteiKijun[R(SAI1)]);
        Assert.Null(kekka.Gohi[R(SAI1)]);

        // 細骨材計 A 200.0、B 210.0 → +5% → 基準 ±3% を超えて不合格
        Assert.Equal(200.0m, kekka.TanniA[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.Equal(210.0m, kekka.TanniB[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.Equal(5m, kekka.Sa[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.False(kekka.Gohi[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.Equal(0m, kekka.Sa[TanniryoCalc.RETSU_SOKOTSUZAI_KEI]);
        Assert.True(kekka.Gohi[TanniryoCalc.RETSU_SOKOTSUZAI_KEI]);
    }

    [Fact]
    public void 表面水戻し量はAから計算する()
    {
        // A 100.0、B 110.0、表面水率 5%
        // A から: -(100 - 100 / 1.05) = -4.76 → -4.8
        // B から計算すると -5.2 になる（誤り）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[]
        {
            D(MIZU, 150m, 150m),
            D(SAI1, 100m, 110m, 5m),
        }));

        Assert.Equal(-4.8m, kekka.ModoshiRyo[R(SAI1)]);
        Assert.Equal(4.8m, kekka.ModoshiRyo[R(MIZU)]);
        Assert.Equal(105.2m, kekka.ModoshiGo[R(SAI1)]);
        Assert.Equal(154.8m, kekka.ModoshiGo[R(MIZU)]);
        Assert.Equal(105.2m, kekka.GyakusanGo[R(SAI1)]);
    }

    [Fact]
    public void 水の戻し量は丸めた後の骨材の戻し量の合計の符号を逆にした値()
    {
        // 細①: -(100 - 100/1.05) = -4.76 → -4.8
        // 細②: -(100 - 100/1.05) = -4.76 → -4.8
        // 丸めた後の合計 -9.6 → 水 +9.6（丸める前の合計なら 9.5）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[]
        {
            D(MIZU, 150m, 150m),
            D(SAI1, 100m, 100m, 5m),
            D(SAI2, 100m, 100m, 5m),
        }));

        Assert.Equal(9.6m, kekka.ModoshiRyo[R(MIZU)]);
    }

    [Fact]
    public void 戻し量がない列は戻し後がBのまま()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100m, 101.04m), D(ZAI1, 1.000m, 1.0004m) }));

        Assert.Null(kekka.ModoshiRyo[R(CEMENT)]);
        Assert.Equal(101.0m, kekka.ModoshiGo[R(CEMENT)]);
        Assert.Equal(1.0004m, kekka.ModoshiGo[R(ZAI1)]);
    }

    [Fact]
    public void 表面水率の平均は小数1桁に四捨五入する()
    {
        var dokaju = new[]
        {
            new DokajuJoho(1, SAI1, 1m, 100m, 100m, 2.0m),
            new DokajuJoho(2, SAI1, 1m, 100m, 100m, 2.1m),
        };
        var kekka = TanniryoCalc.Keisan(Tanjun(dokaju));

        // 平均 2.05 → 2.1（AwayFromZero）
        Assert.Equal(2.1m, kekka.HyomensuiRitsuHeikin[R(SAI1)]);
    }

    [Fact]
    public void 未使用のビンは列に入れず空欄()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100m, 100m), D(SAI1, 100m, 100m, 3m) }, bins: HyojunBins(CEMENT, SAI1)));

        Assert.Equal(15, kekka.Retsu.Count);
        Assert.False(kekka.Retsu[R(CEMENT)].Shiyo);
        Assert.Equal("セメント", kekka.Retsu[R(CEMENT)].Midashi);
        Assert.Null(kekka.SetteiKei[R(CEMENT)]);
        Assert.Null(kekka.TanniA[R(CEMENT)]);
        Assert.Null(kekka.Sa[R(CEMENT)]);
        Assert.Null(kekka.ModoshiGo[R(CEMENT)]);
        Assert.Null(kekka.TanniA[R(SAI1)]);
        Assert.Null(kekka.TanniA[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
    }

    [Fact]
    public void 製造量が0のときはAとBを計算しない()
    {
        var nyuryoku = Tanjun(new[] { D(CEMENT, 100m, 100m) });
        nyuryoku = nyuryoku with { Header = nyuryoku.Header with { SeizoRyo = 0m } };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(100m, kekka.SetteiKei[R(CEMENT)]);
        Assert.Null(kekka.TanniA[R(CEMENT)]);
        Assert.Null(kekka.TanniB[R(CEMENT)]);
        Assert.Null(kekka.Sa[R(CEMENT)]);
    }

    [Fact]
    public void 既定のビンの並びと帳票の列の対応()
    {
        var map = TanniryoCalc.GetBinRetsu(HyojunBins(), ZENBIN).Retsu;

        Assert.Equal(13, map.Count);
        Assert.Equal(RETSU_SO1, map[BIN_SO1]);
        Assert.Equal(RETSU_SO3, map[BIN_SO3]);
        Assert.Equal(RETSU_SAI1, map[BIN_SAI1]);
        Assert.Equal(RETSU_SAI3, map[BIN_SAI3]);
        Assert.Equal(RETSU_MIZU, map[BIN_MIZU]);
        Assert.Equal(RETSU_CEMENT, map[BIN_CEMENT]);
        Assert.Equal(RETSU_ZAI1, map[BIN_ZAI1]);
        Assert.Equal(RETSU_ZAI2, map[BIN_ZAI2]);
        Assert.Equal(RETSU_EKI1, map[BIN_EKI1]);
        Assert.Equal(RETSU_EKI3, map[BIN_EKI3]);
        // 計の列にはビンを入れない
        Assert.DoesNotContain(TanniryoCalc.RETSU_SAIKOTSUZAI_KEI, map.Values);
        Assert.DoesNotContain(TanniryoCalc.RETSU_SOKOTSUZAI_KEI, map.Values);
    }

    [Fact]
    public void ビン番号が配合表の順と逆でも材料区分で正しい列に入る()
    {
        // ビン 1 が混和剤③ … ビン 13 がセメント（配合表の順と逆）
        var bins = new[]
        {
            new BinJoho(1, 6, "混和剤C", 3, 4, true), new BinJoho(2, 6, "混和剤B", 3, 4, true), new BinJoho(3, 6, "混和剤A", 3, 4, true),
            new BinJoho(4, 5, "粗C", 0, 1, true), new BinJoho(5, 5, "粗B", 0, 1, true), new BinJoho(6, 5, "粗A", 0, 1, true),
            new BinJoho(7, 4, "細C", 0, 1, true), new BinJoho(8, 4, "細B", 0, 1, true), new BinJoho(9, 4, "細A", 0, 1, true),
            new BinJoho(10, 3, "水", 0, 1, true),
            new BinJoho(11, 2, "混和材B", 0, 1, true), new BinJoho(12, 2, "混和材A", 0, 1, true),
            new BinJoho(13, 1, "セメント", 0, 1, true),
        };
        // セメント（ビン 13）100、水（ビン 10）50、細骨材（ビン 9）200、混和剤（ビン 1）1.5
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(13, 100m, 101m), D(10, 50m, 50m), D(9, 200m, 200m, 2.0m), D(1, 1.5m, 1.5m) },
            bins: bins));

        // 見出しは配合表の列の名前（ビンの材料名は使わない）
        Assert.Equal(new[] { "セメント", "混和材①", "混和材②", "水", "細骨材①", "細骨材②", "細骨材③", "細骨材計",
            "粗骨材①", "粗骨材②", "粗骨材③", "粗骨材計", "混和剤①", "混和剤②", "混和剤③" }, kekka.Retsu.Select(r => r.Midashi));
        Assert.Equal(100.0m, kekka.TanniA[RETSU_CEMENT]);
        Assert.Equal(1m, kekka.Sa[RETSU_CEMENT]);
        Assert.Equal(50.0m, kekka.TanniA[RETSU_MIZU]);
        // 細骨材は値のあるビン 9 だけなので細骨材①に詰める
        Assert.Equal(9, kekka.Retsu[RETSU_SAI1].BinNo);
        Assert.Equal(200.0m, kekka.TanniA[RETSU_SAI1]);
        Assert.Equal(200.0m, kekka.TanniA[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.Equal(2.0m, kekka.HyomensuiRitsuHeikin[RETSU_SAI1]);
        Assert.Equal(1.5m, kekka.TanniA[RETSU_EKI1]);
        // 水の戻し量は骨材の戻し量から出す
        Assert.Equal(-kekka.ModoshiRyo[RETSU_SAI1], kekka.ModoshiRyo[RETSU_MIZU]);
    }

    [Fact]
    public void 配合表の列の名前は材料区分と区分の中の順番で決まる()
    {
        Assert.Equal(new[] { "セメント", "混和材①", "混和材②", "水", "細骨材①", "細骨材②", "細骨材③", "細骨材計",
            "粗骨材①", "粗骨材②", "粗骨材③", "粗骨材計", "混和剤①", "混和剤②", "混和剤③" },
            Enumerable.Range(0, TanniryoCalc.RETSU_SU).Select(TanniryoCalc.GetRetsuMei));
    }

    [Fact]
    public void ビンの材料名を変えても帳票の列見出しは変わらない()
    {
        var mae = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100m, 100m) }));
        var bins = HyojunBins().Select(b => b with { ZairyoMei = "実際の材料名" + b.BinNo }).ToList();
        var ato = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100m, 100m) }, bins: bins));

        Assert.Equal(mae.Retsu.Select(r => r.Midashi), ato.Retsu.Select(r => r.Midashi));
        Assert.Equal("粗骨材①", ato.Retsu[RETSU_SO1].Midashi);
        Assert.DoesNotContain(ato.Retsu, r => r.Midashi.StartsWith("実際の材料名"));
    }

    [Fact]
    public void ビン番号から配合表の列の名前を引ける()
    {
        // 細骨材がビン 12、2、7 → 2 が細骨材①、7 が細骨材②、12 が細骨材③
        var bins = new[]
        {
            new BinJoho(12, 4, "山砂", 0, 1, true), new BinJoho(2, 4, "陸砂", 0, 1, true), new BinJoho(7, 4, "砕砂", 0, 1, true),
            new BinJoho(5, 1, "普通ポルトランド", 0, 1, true),
        };

        var mei = TanniryoCalc.GetBinRetsuMei(bins, new[] { 12, 2, 7, 5 });

        Assert.Equal("細骨材①", mei[2]);
        Assert.Equal("細骨材②", mei[7]);
        Assert.Equal("細骨材③", mei[12]);
        Assert.Equal("セメント", mei[5]);
    }

    [Fact]
    public void 区分の中でビン番号が飛んでいても小さい順に列に入る()
    {
        // 細骨材がビン 12、2、7（登録順も番号もばらばら）→ 2 が①、7 が②、12 が③
        var bins = new[]
        {
            new BinJoho(12, 4, "細C", 0, 1, true),
            new BinJoho(2, 4, "細A", 0, 1, true),
            new BinJoho(7, 4, "細B", 0, 1, true),
            new BinJoho(5, 1, "セメント", 0, 1, true),
        };

        var map = TanniryoCalc.GetBinRetsu(bins, new[] { 12, 2, 7, 5 }).Retsu;
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(2, 10m, 10m), D(7, 20m, 20m), D(12, 30m, 30m) }, bins: bins));

        Assert.Equal(RETSU_SAI1, map[2]);
        Assert.Equal(RETSU_SAI2, map[7]);
        Assert.Equal(RETSU_SAI3, map[12]);
        Assert.Equal(RETSU_CEMENT, map[5]);
        Assert.Equal(10.0m, kekka.TanniA[RETSU_SAI1]);
        Assert.Equal(20.0m, kekka.TanniA[RETSU_SAI2]);
        Assert.Equal(30.0m, kekka.TanniA[RETSU_SAI3]);
        // ビンのない列は空欄（見出しは配合表の列の名前のまま）
        Assert.False(kekka.Retsu[RETSU_MIZU].Shiyo);
        Assert.Equal("水", kekka.Retsu[RETSU_MIZU].Midashi);
    }

    [Fact]
    public void 区分の上限を超えたビンと区分が不正なビンは列に入れない()
    {
        // セメントの上限は 1。ビン 3 と 9 があれば小さい 3 だけを使う
        var bins = new[]
        {
            new BinJoho(9, 1, "セメントB", 0, 1, true),
            new BinJoho(3, 1, "セメントA", 0, 1, true),
            new BinJoho(4, 0, "区分なし", 0, 1, true),
        };

        var taio = TanniryoCalc.GetBinRetsu(bins, new[] { 9, 3, 4 });

        Assert.Equal(RETSU_CEMENT, taio.Retsu[3]);
        Assert.False(taio.Retsu.ContainsKey(9));
        Assert.False(taio.Retsu.ContainsKey(4));
        Assert.Equal(new[] { 9 }, taio.AfureBinNo);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 1)]
    [InlineData(4, 3)]
    [InlineData(5, 3)]
    [InlineData(6, 3)]
    [InlineData(0, 0)]
    [InlineData(7, 0)]
    public void 区分ごとのビン数の上限(int kbn, int jogen)
    {
        Assert.Equal(jogen, TanniryoCalc.GetBinSuMax(kbn));
    }
}
