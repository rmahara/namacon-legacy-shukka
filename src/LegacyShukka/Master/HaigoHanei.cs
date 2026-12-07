using LegacyShukka.Common;

namespace LegacyShukka.Master;

/// <summary>
/// 配合表単位量に反映する計算。
/// 材料区分ごとに、入力した単位量（M_HAIGO_TANNI.HAIGO_RYO）を配合で入力した比率（M_HAIGO_TANNI.KONGO_HIRITSU。配合ごと・ビンごと）で分けて、
/// 配合表単位量（M_HAIGO_TANNI.TANNI_RYO）を出す。比率は必須ではなく、区分に比率が1つもなければ入力値をそのまま写す。DB は読み書きしない
/// </summary>
public static class HaigoHanei
{
    /// <summary>比率の合計（％）</summary>
    private const decimal HIRITSU_GOKEI = 100m;

    /// <summary>
    /// 反映の入力 1 ビン分（ビン番号、材料区分、ビンの小数桁、配合で入力した比率、入力した単位量）
    /// </summary>
    public record HaneiNyuryoku(int BinNo, int ZairyoKbn, int Keta, decimal? Hiritsu, decimal? HaigoRyo);

    /// <summary>反映の結果 1 ビン分（ビン番号、配合表単位量）</summary>
    public record HaneiKekka(int BinNo, decimal? TanniRyo);

    /// <summary>反映で配合表単位量が変わる行（ビン番号、表示中の配合表単位量、反映した結果）</summary>
    public record HaneiHenko(int BinNo, decimal? Mae, decimal? Ato);

    /// <summary>
    /// 反映の前に確認する行を返す。表示中の配合表単位量があり、反映した結果がそれと違い、しかも入力した単位量とも違う行
    /// （比率で分け直して、利用者が入れた値でない値に変わる行。前の版から移した配合で起きる）。
    /// 比率のない区分は入力した単位量をそのまま写すので対象にならない。配合表単位量が空欄の行（新規の配合）も対象にしない
    /// </summary>
    /// <param name="nyuryoku">反映の入力（Hanei に渡したもの）</param>
    /// <param name="hyojiTanniRyo">表示中の配合表単位量（nyuryoku と同じ並び）</param>
    /// <param name="kekka">Hanei の結果（nyuryoku と同じ並び）</param>
    public static IReadOnlyList<HaneiHenko> GetKakuninGyo(
        IReadOnlyList<HaneiNyuryoku> nyuryoku, IReadOnlyList<decimal?> hyojiTanniRyo, IReadOnlyList<HaneiKekka> kekka)
    {
        var list = new List<HaneiHenko>();
        for (int i = 0; i < kekka.Count; i++)
        {
            decimal? mae = hyojiTanniRyo[i];
            decimal? ato = kekka[i].TanniRyo;
            if (mae != null && ato != mae && ato != nyuryoku[i].HaigoRyo)
            {
                list.Add(new HaneiHenko(kekka[i].BinNo, mae, ato));
            }
        }
        return list;
    }

    /// <summary>
    /// 反映する。エラーなら文言を返し、kekka は空。
    /// 結果は入力と同じ並びで返す。区分の中ではビン番号の順に見て、比率のある最後のビンで端数をそろえる。
    /// 入力が全ビン空欄なら、エラーにせず全ビンの配合表単位量を空欄にする（単位量なしの配合に戻す）
    /// </summary>
    public static string? Hanei(IReadOnlyList<HaneiNyuryoku> nyuryoku, out IReadOnlyList<HaneiKekka> kekka)
    {
        if (nyuryoku.All(n => n.HaigoRyo == null))
        {
            kekka = nyuryoku.Select(n => new HaneiKekka(n.BinNo, null)).ToList();
            return null;
        }
        kekka = Array.Empty<HaneiKekka>();

        var kekkaByBin = new Dictionary<int, HaneiKekka>();
        foreach (var kbn in nyuryoku.GroupBy(n => n.ZairyoKbn).OrderBy(g => g.Key))
        {
            string? error = HaneiKbn(kbn.Key, kbn.OrderBy(n => n.BinNo).ToList(), kekkaByBin);
            if (error != null)
            {
                return error;
            }
        }

        kekka = nyuryoku.Select(n => kekkaByBin[n.BinNo]).ToList();
        return null;
    }

    // 1 区分を反映して kekkaByBin に入れる。エラーなら文言を返す
    private static string? HaneiKbn(int kbn, List<HaneiNyuryoku> bins, Dictionary<int, HaneiKekka> kekkaByBin)
    {
        // 比率を1つも入れていない区分は、入力値をそのまま写す（完全に手入力）
        if (bins.All(b => b.Hiritsu == null))
        {
            foreach (var b in bins)
            {
                kekkaByBin[b.BinNo] = new HaneiKekka(b.BinNo, b.HaigoRyo);
            }
            return null;
        }

        // 入力値が全部空欄なら、全ビン空欄（比率の合計は見ない）
        if (bins.All(b => b.HaigoRyo == null))
        {
            foreach (var b in bins)
            {
                kekkaByBin[b.BinNo] = new HaneiKekka(b.BinNo, null);
            }
            return null;
        }

        decimal hiritsuGokei = bins.Sum(b => b.Hiritsu ?? 0m);
        if (hiritsuGokei != HIRITSU_GOKEI)
        {
            return ZairyoKbn.GetMei(kbn) + "の比率の合計が 100 になっていません（合計 " + hiritsuGokei.ToString("0.#")
                + "）。比率を直してください。";
        }

        // 合計は比率のないビンに入れた値も含める
        decimal gokei = bins.Sum(b => b.HaigoRyo ?? 0m);
        var hiritsuBins = bins.Where(b => b.Hiritsu != null).ToList();
        decimal wariate = 0m;
        for (int i = 0; i < hiritsuBins.Count; i++)
        {
            var b = hiritsuBins[i];
            // 最後のビンは合計から残りを引いて、和を合計にそろえる。
            // 最後のビンは丸めないので、ほかのビンの桁が多いと、最後のビンの値が自分の小数桁より多い桁になることがある
            // （例: ① 小数 1 桁・② 整数で 100.3 を 50・50 → ① 50.2、② 50.1）。和を合計にそろえる方を優先する
            decimal ryo = i == hiritsuBins.Count - 1
                ? gokei - wariate
                : Marume.Round(gokei * b.Hiritsu!.Value / HIRITSU_GOKEI, b.Keta);
            wariate += ryo;
            kekkaByBin[b.BinNo] = new HaneiKekka(b.BinNo, ryo);
        }
        foreach (var b in bins.Where(b => b.Hiritsu == null))
        {
            kekkaByBin[b.BinNo] = new HaneiKekka(b.BinNo, null);
        }
        return null;
    }
}
