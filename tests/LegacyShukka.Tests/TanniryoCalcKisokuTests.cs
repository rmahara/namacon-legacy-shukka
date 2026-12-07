using LegacyShukka.Report;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 計算の決まり（境界値、丸め、空欄の扱い、表面水補正）を確かめる
/// 製造量 1、容積割増 1 なので、設定値と計量値がそのまま A と B になる
/// </summary>
public class TanniryoCalcKisokuTests
{
    /// <summary>既定の13ビンをすべて使う配合で、ビン番号の列の位置</summary>
    private static int R(int binNo) => TanniryoCalc.GetBinRetsu(HyojunBins(), ZENBIN).Retsu[binNo];

    /// <summary>印字行（帳票に出す列だけ）の中で、ビン番号の列の位置</summary>
    private static int H(TanniryoKekka kekka, int binNo) => kekka.HyojiRetsu.ToList().FindIndex(r => r.BinNo == binNo);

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
        // 差 1.4% → 丸めて 1% → 合格（A・B が丸めの影響を受けない値にする）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 1000m, 1014m) }));

        Assert.Equal(1m, kekka.Sa[R(CEMENT)]);
        Assert.True(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void 丸めた後の差で判定する_切り上げで不合格()
    {
        // 差 1.5% → 丸めて 2% → 不合格（四捨五入）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 1000m, 1015m) }));

        Assert.Equal(2m, kekka.Sa[R(CEMENT)]);
        Assert.False(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void マイナスの差も丸めた後の差で判定する_切り捨てで合格()
    {
        // 差 -1.4% → 丸めて -1% → 判定基準 ±1% で合格（A・B が丸めの影響を受けない値にする）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 1000m, 986m) }));

        Assert.Equal(-1m, kekka.Sa[R(CEMENT)]);
        Assert.Equal(1m, kekka.HanteiKijun[R(CEMENT)]);
        Assert.True(kekka.Gohi[R(CEMENT)]);
    }

    [Fact]
    public void マイナスの差も丸めた後の差で判定する_切り上げで不合格()
    {
        // 差 -1.5% → 丸めて -2% → 不合格（四捨五入。0 から遠い方へ丸める）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 1000m, 985m) }));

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

        // B = 101.0（セメントの計量値の小数桁 0 ＋1 の 1桁）、差 = 1.0
        Assert.Equal(1.0m, kekka.Sa[R(CEMENT)]);
        Assert.True(kekka.Gohi[R(CEMENT)]);
        var sa = kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.Sa);
        Assert.Equal("+1.0%", sa.Atai[R(CEMENT)]);
    }

    [Fact]
    public void 差は丸めた後のAとBで計算する()
    {
        // 丸める前: A 100.04、B 101.45 → 差 1.409% → 1%（合格）
        // 丸めた後（セメントの桁 0 ＋1 の 1桁）: A 100.0、B 101.5 → 差 1.5% → 2%（不合格）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100.04m, 101.45m) }));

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

        Assert.Equal("+1%", sa.Atai[H(kekka, CEMENT)]);
        Assert.Equal("-1%", sa.Atai[H(kekka, MIZU)]);
        Assert.Equal("0%", sa.Atai[H(kekka, ZAI1)]);
    }

    [Fact]
    public void 負の小さい差は0パーセントと表示する()
    {
        // 差 -0.2% → 丸めて 0（-0 と表示しない）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 1000m, 998m) }));
        var sa = kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.Sa);

        Assert.Equal("0%", sa.Atai[H(kekka, CEMENT)]);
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

        // 〔A〕はセメントの計量値の小数桁 0 より 1桁多く出す
        Assert.Equal("0.0", a.Atai[H(kekka, CEMENT)]);
        // 値のない水は列も出さない（計算の中では空欄）
        Assert.Single(a.Atai);
        Assert.Null(kekka.TanniA[R(MIZU)]);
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
    public void 逆算の表面水補正は骨材から表面水を除き水に戻す()
    {
        // 練量 1、容積割増 1。細①: 105 ÷ 1.05 = 100、除いた 5 を水に戻す: 150.0 ＋ 5 = 155.0
        var kekka = TanniryoCalc.Keisan(Tanjun(new[]
        {
            D(MIZU, 150.0m, 150.0m),
            D(SAI1, 105m, 105m, 5m),
        }));

        Assert.Equal(100m, kekka.GyakuHyomensuiHosei[0].Atai[R(SAI1)]);
        Assert.Equal(155m, kekka.GyakuHyomensuiHosei[0].Atai[R(MIZU)]);
        Assert.Equal(100m, kekka.GyakuMarume[0].Atai[R(SAI1)]);
        Assert.Equal(155.0m, kekka.GyakusanHaigoChi[R(MIZU)]);
        Assert.Equal(100m, kekka.GyakusanHaigoChi[R(SAI1)]);
    }

    [Fact]
    public void 水に戻すのは丸める前の骨材の表面水の合計()
    {
        // 細①②: 11 − 11 ÷ 1.05 = 0.5238… ずつ。丸める前の合計 1.0476… を戻して 151.0476… → 151.0
        // （骨材ごとに丸めてから足すと 1 ＋ 1 ＝ 2 で 152.0 になる）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[]
        {
            D(MIZU, 150.0m, 150.0m),
            D(SAI1, 11m, 11m, 5m),
            D(SAI2, 11m, 11m, 5m),
        }));

        Assert.Equal(151.0m, kekka.GyakuMarume[0].Atai[R(MIZU)]);
    }

    [Fact]
    public void 表面水補正がない列は逆算の容量変更をそのまま丸める()
    {
        // 丸めはビンの計量値の小数桁（セメント 0 桁、混和剤 2 桁）
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100m, 101.4m), D(ZAI1, 3.00m, 3.014m) }));

        Assert.Null(kekka.GyakuHyomensuiHosei[0].Atai[R(CEMENT)]);
        Assert.Equal(101m, kekka.GyakuMarume[0].Atai[R(CEMENT)]);
        Assert.Equal(3.01m, kekka.GyakuMarume[0].Atai[R(ZAI1)]);
        var marume = kekka.ToInjiGyo().Single(g => g.Shubetsu == TanniryoGyoShubetsu.GyakuMarume);
        Assert.Equal(new[] { "101", "3.01" }, marume.Atai);
    }

    [Fact]
    public void 順算で表面水率が空欄の骨材は0パーセントとして補正する()
    {
        var nyuryoku = Tanjun(new[] { D(MIZU, 150.0m, 150.0m), D(SAI1, 100m, 100m, null), D(SAI2, 100m, 100m, 4m) }) with
        {
            HaigoTanni = new[] { new HaigoTanniJoho(MIZU, 150.0m), new HaigoTanniJoho(SAI1, 100m), new HaigoTanniJoho(SAI2, 100m) },
        };
        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(100m, kekka.HyomensuiHosei[0].Atai[R(SAI1)]);
        Assert.Equal(104m, kekka.HyomensuiHosei[0].Atai[R(SAI2)]);
        Assert.Equal(146.0m, kekka.HyomensuiHosei[0].Atai[R(MIZU)]);
        Assert.Equal(146.0m, kekka.JunsanSetteiChi[0].Atai[R(MIZU)]);
    }

    [Fact]
    public void 未使用のビンは列に入れず空欄()
    {
        var kekka = TanniryoCalc.Keisan(Tanjun(new[] { D(CEMENT, 100m, 100m), D(SAI1, 100m, 100m, 3m) }, bins: HyojunBins(CEMENT, SAI1)));

        Assert.Equal(15, kekka.Retsu.Count);
        Assert.False(kekka.Retsu[R(CEMENT)].Shiyo);
        Assert.Equal("セメント", kekka.Retsu[R(CEMENT)].Midashi);
        Assert.Null(kekka.TanniA[R(CEMENT)]);
        Assert.Null(kekka.Sa[R(CEMENT)]);
        Assert.Null(kekka.GyakusanHaigoChi[R(CEMENT)]);
        Assert.Null(kekka.TanniA[R(SAI1)]);
        Assert.Null(kekka.TanniA[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
    }

    [Fact]
    public void 製造量が0のときはAとBを計算しない()
    {
        var nyuryoku = Tanjun(new[] { D(CEMENT, 100m, 100m) });
        nyuryoku = nyuryoku with { Header = nyuryoku.Header with { SeizoRyo = 0m } };

        var kekka = TanniryoCalc.Keisan(nyuryoku);

        Assert.Equal(100m, kekka.SetteiChi[0].Atai[R(CEMENT)]);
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
            new BinJoho(1, 6, "混和剤C", 3, true), new BinJoho(2, 6, "混和剤B", 3, true), new BinJoho(3, 6, "混和剤A", 3, true),
            new BinJoho(4, 5, "粗C", 0, true), new BinJoho(5, 5, "粗B", 0, true), new BinJoho(6, 5, "粗A", 0, true),
            new BinJoho(7, 4, "細C", 0, true), new BinJoho(8, 4, "細B", 0, true), new BinJoho(9, 4, "細A", 0, true),
            new BinJoho(10, 3, "水", 0, true),
            new BinJoho(11, 2, "混和材B", 0, true), new BinJoho(12, 2, "混和材A", 0, true),
            new BinJoho(13, 1, "セメント", 0, true),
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
        Assert.Equal(2.0m, kekka.HyomensuiRitsu[0].Atai[RETSU_SAI1]);
        Assert.Equal(1.5m, kekka.TanniA[RETSU_EKI1]);
        // 逆算: 細骨材 200 ÷ 1.02 = 196.08 → 196、除いた 3.92 を水に戻して 53.92 → 54（この水のビンは小数 0 桁）
        Assert.Equal(196m, kekka.GyakuMarume[0].Atai[RETSU_SAI1]);
        Assert.Equal(54m, kekka.GyakuMarume[0].Atai[RETSU_MIZU]);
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
    public void 区分の中でビン番号が飛んでいても小さい順に列に入る()
    {
        // 細骨材がビン 12、2、7（登録順も番号もばらばら）→ 2 が①、7 が②、12 が③
        var bins = new[]
        {
            new BinJoho(12, 4, "細C", 0, true),
            new BinJoho(2, 4, "細A", 0, true),
            new BinJoho(7, 4, "細B", 0, true),
            new BinJoho(5, 1, "セメント", 0, true),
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

    [Theory]
    [InlineData(2, 2)]
    [InlineData(4, 3)]
    [InlineData(7, 0)]   // 区分が不正
    public void 区分ごとのビン数の上限(int kbn, int jogen)
    {
        Assert.Equal(jogen, TanniryoCalc.GetBinSuMax(kbn));
    }
}
