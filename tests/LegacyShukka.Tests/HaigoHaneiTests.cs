using LegacyShukka.Common;
using LegacyShukka.Master;
using Gyo = LegacyShukka.Master.HaigoHanei.HaneiNyuryoku;

namespace LegacyShukka.Tests;

/// <summary>
/// 配合表単位量に反映（材料区分ごとに、入力した単位量をビンの比率で分ける）の決まり
/// </summary>
public class HaigoHaneiTests
{
    private const int SO = ZairyoKbn.SOKOTSUZAI;
    private const int SAI = ZairyoKbn.SAIKOTSUZAI;
    private const int CEMENT = ZairyoKbn.CEMENT;
    private const int EKI = ZairyoKbn.KONWAZAI_EKI;

    /// <summary>反映して、ビン番号ごとの配合表単位量を返す（エラーなら失敗にする）</summary>
    private static Dictionary<int, decimal?> Hanei(params Gyo[] gyo)
    {
        string? error = HaigoHanei.Hanei(gyo, out var kekka);
        Assert.Null(error);
        return kekka.ToDictionary(k => k.BinNo, k => k.TanniRyo);
    }

    [Fact]
    public void 比率50と50で先頭のビンに300を入れると150と150に分ける()
    {
        var kekka = Hanei(new Gyo(1, SO, 0, 50m, 300m), new Gyo(2, SO, 0, 50m, null));

        Assert.Equal(150m, kekka[1]);
        Assert.Equal(150m, kekka[2]);
    }

    [Fact]
    public void 比率があれば区分の入力値の合計を分けるので200と100でも同じ結果()
    {
        var kekka = Hanei(new Gyo(1, SO, 0, 50m, 200m), new Gyo(2, SO, 0, 50m, 100m));

        Assert.Equal(150m, kekka[1]);
        Assert.Equal(150m, kekka[2]);
    }

    [Fact]
    public void 区分に比率がなければ入力値をそのまま同じビンに写す()
    {
        var kekka = Hanei(new Gyo(1, SO, 0, null, 300m), new Gyo(2, SO, 0, null, null), new Gyo(8, CEMENT, 0, null, 302m));

        Assert.Equal(300m, kekka[1]);
        Assert.Null(kekka[2]);
        Assert.Equal(302m, kekka[8]);
    }

    [Fact]
    public void 比率が空欄のビンに入れた値も合計に入れてそのビンの結果は空欄()
    {
        // 粗骨材① 55・② 45・③ 空欄。③ に入れた 16 も合計（1000）に入る
        var kekka = Hanei(new Gyo(1, SO, 0, 55m, 984m), new Gyo(2, SO, 0, 45m, null), new Gyo(3, SO, 0, null, 16m));

        Assert.Equal(550m, kekka[1]);
        Assert.Equal(450m, kekka[2]);
        Assert.Null(kekka[3]);
    }

    [Fact]
    public void サンプルのA04163の細骨材と粗骨材を分ける()
    {
        var kekka = Hanei(
            new Gyo(1, SO, 0, 55m, 984m), new Gyo(2, SO, 0, 45m, null), new Gyo(3, SO, 0, null, null),
            new Gyo(4, SAI, 0, 40m, 843m), new Gyo(5, SAI, 0, 35m, null), new Gyo(6, SAI, 0, 25m, null));

        Assert.Equal(new decimal?[] { 541m, 443m, null, 337m, 295m, 211m }, new[] { kekka[1], kekka[2], kekka[3], kekka[4], kekka[5], kekka[6] });
    }

    [Fact]
    public void 比率のビンはビンの小数桁で四捨五入し最後のビンは合計から残りを引いて和を合計にそろえる()
    {
        // 100 を 33.3・33.3・33.4 で分ける: 33、33、残り 34（四捨五入なら 33 になるところ）
        var seisu = Hanei(new Gyo(4, SAI, 0, 33.3m, 100m), new Gyo(5, SAI, 0, 33.3m, null), new Gyo(6, SAI, 0, 33.4m, null));
        // 混和剤は小数 3 桁: 3.021 を 50・50 → 1.5105 は 1.511、残り 1.510
        var shosu = Hanei(new Gyo(11, EKI, 3, 50m, 3.021m), new Gyo(12, EKI, 3, 50m, null));

        Assert.Equal(new decimal?[] { 33m, 33m, 34m }, new[] { seisu[4], seisu[5], seisu[6] });
        Assert.Equal(1.511m, shosu[11]);
        Assert.Equal(1.510m, shosu[12]);
    }

    [Fact]
    public void 比率の合計が100でなければ材料区分の名前を入れたエラー()
    {
        string? error = HaigoHanei.Hanei(new[] { new Gyo(1, SO, 0, 50m, 300m), new Gyo(2, SO, 0, 40m, null) }, out var kekka);

        Assert.NotNull(error);
        Assert.Contains("粗骨材", error);
        Assert.Contains("100", error);
        Assert.Empty(kekka);
    }

    [Fact]
    public void 比率のある区分の入力値が全部空欄ならその区分は全ビン空欄でほかの区分は反映する()
    {
        var kekka = Hanei(new Gyo(1, SO, 0, 55m, null), new Gyo(2, SO, 0, 45m, null), new Gyo(8, CEMENT, 0, null, 302m));

        Assert.Null(kekka[1]);
        Assert.Null(kekka[2]);
        Assert.Equal(302m, kekka[8]);
    }

    [Fact]
    public void 入力値のない区分は比率の合計が100でなくてもエラーにしない()
    {
        // 計量ビンマスタで比率を直している途中でも、その区分を使わない配合は反映できる
        var kekka = Hanei(new Gyo(1, SO, 0, 50m, null), new Gyo(2, SO, 0, 40m, null), new Gyo(8, CEMENT, 0, null, 302m));

        Assert.Null(kekka[1]);
        Assert.Equal(302m, kekka[8]);
    }

    [Fact]
    public void 入力値が全ビン空欄ならエラーにせず全ビンの配合表単位量と使った比率を空欄にする()
    {
        // 登録済みの配合を「単位量なし」に戻せるようにする（比率の合計が 100 でない区分があっても止めない）
        string? error = HaigoHanei.Hanei(new[]
        {
            new Gyo(1, SO, 0, 50m, null), new Gyo(2, SO, 0, 40m, null), new Gyo(8, CEMENT, 0, null, null, 50m),
        }, out var kekka);

        Assert.Null(error);
        Assert.Equal(new[] { 1, 2, 8 }, kekka.Select(k => k.BinNo).ToArray());
        Assert.All(kekka, k => Assert.Null(k.TanniRyo));
        Assert.All(kekka, k => Assert.Null(k.KongoHiritsu));
    }

    [Fact]
    public void 比率がない区分は使った比率を今の値のまま返し配合表単位量は入力値を写す()
    {
        // 前の版の DB から移した配合（骨材の混合比率が控えてあり、計量ビンマスタの比率は空欄）
        string? error = HaigoHanei.Hanei(new[]
        {
            new Gyo(4, SAI, 0, null, 420m, 50m), new Gyo(5, SAI, 0, null, 410m, 50m), new Gyo(8, CEMENT, 0, null, 302m),
        }, out var kekka);

        Assert.Null(error);
        Assert.Equal(new decimal?[] { 420m, 410m, 302m }, kekka.Select(k => k.TanniRyo).ToArray());
        Assert.Equal(new decimal?[] { 50m, 50m, null }, kekka.Select(k => k.KongoHiritsu).ToArray());
    }

    [Fact]
    public void 比率のある区分は今の使った比率に関係なくビンの比率で上書きする()
    {
        string? error = HaigoHanei.Hanei(new[] { new Gyo(1, SO, 0, 55m, 1000m, 60m), new Gyo(2, SO, 0, 45m, null, 40m) }, out var kekka);

        Assert.Null(error);
        Assert.Equal(new decimal?[] { 55m, 45m }, kekka.Select(k => k.KongoHiritsu).ToArray());
        Assert.Equal(new decimal?[] { 550m, 450m }, kekka.Select(k => k.TanniRyo).ToArray());
    }

    [Fact]
    public void 最後のビンは丸めないので自分の小数桁より多い桁になることがある()
    {
        // 細骨材① は小数 1 桁、② は整数。100.3 を 50・50 → ① 50.15 は 50.2、② は残り 50.1（整数に丸めない）
        var kekka = Hanei(new Gyo(4, SAI, 1, 50m, 100.3m), new Gyo(5, SAI, 0, 50m, null));

        Assert.Equal(50.2m, kekka[4]);
        Assert.Equal(50.1m, kekka[5]);
        Assert.Equal(100.3m, kekka[4] + kekka[5]);
    }

    [Fact]
    public void 使った比率は比率で分けたビンだけに返す()
    {
        string? error = HaigoHanei.Hanei(new[]
        {
            new Gyo(1, SO, 0, 55m, 984m), new Gyo(2, SO, 0, 45m, null), new Gyo(3, SO, 0, null, 16m), new Gyo(8, CEMENT, 0, null, 302m),
        }, out var kekka);

        Assert.Null(error);
        var hiritsu = kekka.ToDictionary(k => k.BinNo, k => k.KongoHiritsu);
        Assert.Equal(55m, hiritsu[1]);
        Assert.Equal(45m, hiritsu[2]);
        Assert.Null(hiritsu[3]);
        Assert.Null(hiritsu[8]);
    }

    [Fact]
    public void 結果は入力と同じ並びで返す()
    {
        HaigoHanei.Hanei(new[] { new Gyo(8, CEMENT, 0, null, 302m), new Gyo(2, SO, 0, 50m, null), new Gyo(1, SO, 0, 50m, 300m) }, out var kekka);

        Assert.Equal(new[] { 8, 2, 1 }, kekka.Select(k => k.BinNo).ToArray());
    }
}
