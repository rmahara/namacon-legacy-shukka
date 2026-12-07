using System.Globalization;
using LegacyShukka.Common;

namespace LegacyShukka.Report;

/// <summary>
/// 計量印字記録の印字用の文字列（TanniryoKekka.ToInjiGyo の本体と、数値の表示）
/// </summary>
public static partial class TanniryoCalc
{
    /// <summary>途中の値（× 容積割増、表面水補正、× 練量、÷ 練量など）の表示の小数桁</summary>
    public const int TOCHU_KETA = 4;

    /// <summary>単位: 1m³ あたり</summary>
    private const string TANNI_KG_M3 = "kg/m3";
    /// <summary>単位: バッチの量</summary>
    private const string TANNI_KG = "kg";

    /// <summary>
    /// 帳票の表の下に出す計算式の説明。行の見出しの頭の記号（c〜w）で、何から何を計算しているかを書く。
    /// 〔A〕〔B〕と紛れないよう記号は小文字の c から振り、数字の 1・0 と紛れる l・o は使わない
    /// </summary>
    public static readonly IReadOnlyList<string> KEISAN_SHIKI = new[]
    {
        "c 配合計画値：配合情報の単位量",
        "d 出荷指示配合値：出荷予定の指示（ない材料は c）",
        "e 容積保証 ＝ d × 容積割増",
        "f 丸め ＝ e を計量値の桁に四捨五入",
        "g 表面水補正（%）：骨材の表面水率",
        "h 表面水補正値 ＝ f × g ÷ 100（水は骨材の h の計×−1）",
        "i 表面水補正 ＝ f ＋ h",
        "j 容量変更 ＝ i（空欄の材料は f）× 練量",
        "k 設定値 ＝ j を四捨五入",
        "m 設定値単位量 ＝ k ÷ 練量 ÷ 容積割増",
        "〔A〕＝ 動荷重の設定値の計 ÷ 製造量 ÷ 容積割増",
        "n 計量値：動荷重の計量値",
        "p 計量値計 ＝ n の計",
        "〔B〕＝ p ÷ 製造量 ÷ 容積割増",
        "差 ＝（B − A）÷ A × 100（骨材は区分の計）",
        "q 容量変更 ＝ n ÷ 練量",
        "r 表面水補正値 ＝ q ÷（1＋g÷100）− q（水は骨材の r の計×−1）",
        "s 表面水補正 ＝ q ＋ r",
        "t 丸め ＝ s（空欄の材料は q）を四捨五入",
        "u 容積保証 ＝ t ÷ 容積割増",
        "v 丸め ＝ u を四捨五入",
        "w 逆算した配合値 ＝ v を練量で重み付けした平均を四捨五入",
    };

    /// <summary>
    /// 骨材の値を区分ごとに1つにまとめて出す範囲を作る。細骨材・粗骨材の列は詰めてあるので、区分ごとに続いて並ぶ
    /// </summary>
    /// <param name="hyojiRetsu">印字する列（TanniryoKekka.HyojiRetsu）</param>
    public static IReadOnlyList<TanniryoKetsugo> MakeKetsugoHani(IReadOnlyList<TanniryoRetsuJoho> hyojiRetsu)
    {
        ArgumentNullException.ThrowIfNull(hyojiRetsu);
        var list = new List<TanniryoKetsugo>();
        foreach (var (kbn, kei) in new[] { (ZairyoKbn.SAIKOTSUZAI, RETSU_SAIKOTSUZAI_KEI), (ZairyoKbn.SOKOTSUZAI, RETSU_SOKOTSUZAI_KEI) })
        {
            var ichi = hyojiRetsu.Select((r, i) => (r, i)).Where(x => x.r.ZairyoKbn == kbn).Select(x => x.i).ToList();
            if (ichi.Count > 0)
            {
                list.Add(new TanniryoKetsugo(ichi[0], ichi.Count, kei));
            }
        }
        return list;
    }

    // ============================================================
    // 数値の表示
    // ============================================================

    /// <summary>
    /// 数値を小数 keta 桁の文字列にする（桁区切りなし）。null は null
    /// </summary>
    public static string? FormatSuchi(decimal? value, int keta)
    {
        if (value is not decimal v)
        {
            return null;
        }
        return ZeroSeiki(Common.Marume.Round(v, keta)).ToString("F" + keta.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// 差（%）の表示。0 は「0%」、正は「+1%」、負は「-1%」。null は null
    /// </summary>
    public static string? FormatSa(decimal? sa, int keta)
    {
        if (sa is not decimal v)
        {
            return null;
        }
        string s = FormatSuchi(v, keta)!;
        return v > 0m ? "+" + s + "%" : s + "%";
    }

    /// <summary>
    /// 合否判定基準の表示。例: 「±1%」。null は null
    /// </summary>
    public static string? FormatKijun(decimal? kijun)
    {
        if (kijun is not decimal v)
        {
            return null;
        }
        return "±" + FormatNormal(v) + "%";
    }

    /// <summary>
    /// 合否の表示。true「合格」、false「不合格」、null は null
    /// </summary>
    public static string? FormatGohi(bool? gohi)
    {
        if (gohi == null)
        {
            return null;
        }
        return gohi.Value ? "合格" : "不合格";
    }

    /// <summary>末尾の 0 を付けずに表示する（例: 35 → 「35」、2.50 → 「2.5」）</summary>
    private static string? FormatNormal(decimal? value)
    {
        if (value is not decimal v)
        {
            return null;
        }
        return ZeroSeiki(v).ToString("0.############", CultureInfo.InvariantCulture);
    }

    // ============================================================
    // 印字行
    // ============================================================

    /// <summary>
    /// TanniryoKekka.ToInjiGyo の本体。帳票の上から順（順算 → 判定 → 逆算）の印字行を作る
    /// </summary>
    internal static IReadOnlyList<TanniryoInjiGyo> MakeInjiGyo(TanniryoKekka k)
    {
        var gyo = new List<TanniryoInjiGyo>();
        var inji = new InjiGyoSakusei(k, gyo);
        inji.AddJunsan();
        inji.AddHantei();
        inji.AddGyakusan();
        return gyo;
    }

    /// <summary>
    /// 印字行を作る手伝い。列は印字する列（HyojiRetsu）だけにし、骨材を結合する行は結合する範囲の最初の列に値を入れる
    /// </summary>
    private sealed class InjiGyoSakusei
    {
        private readonly TanniryoKekka _k;
        private readonly List<TanniryoInjiGyo> _gyo;
        private readonly IReadOnlyList<TanniryoRetsuJoho> _retsu;
        private readonly IReadOnlyList<TanniryoKetsugo> _ketsugo;
        private readonly string _yosekiMei;

        public InjiGyoSakusei(TanniryoKekka k, List<TanniryoInjiGyo> gyo)
        {
            _k = k;
            _gyo = gyo;
            _retsu = k.HyojiRetsu;
            _ketsugo = MakeKetsugoHani(_retsu);
            _yosekiMei = k.Header.YosekiWarimashi is decimal w ? "容積保証（" + FormatSuchi(w, 3) + "）" : "容積保証";
        }

        /// <summary>見出しの頭に記号を付ける（例: 「e 容積保証（1.015）」）。記号は KEISAN_SHIKI の説明と同じ</summary>
        private static string Kigo(char kigo, string midashi)
        {
            return kigo + " " + midashi;
        }

        /// <summary>順算の行（配合計画値〜設定値単位量）</summary>
        public void AddJunsan()
        {
            Add(TanniryoGyoShubetsu.HaigoKeikakuChi, Kigo('c', "配合計画値〔単位量〕"), TANNI_KG_M3, Keta(_k.HaigoKeikakuChi));
            Add(TanniryoGyoShubetsu.ShukkaShijiChi, Kigo('d', "出荷指示配合値"), TANNI_KG_M3, Keta(_k.ShukkaShijiChi));
            AddBatch(TanniryoGyoShubetsu.YosekiHosho, Kigo('e', _yosekiMei), TANNI_KG_M3, _ => Tochu(_k.YosekiHosho));
            AddBatch(TanniryoGyoShubetsu.Marume, Kigo('f', "丸め"), TANNI_KG_M3, _ => Keta(_k.JunsanMarume));
            AddBatch(TanniryoGyoShubetsu.HyomensuiRitsu, Kigo('g', "表面水補正（%）"), "%", b => Keta(Of(_k.HyomensuiRitsu, b), _ => HYOMENSUI_KETA));
            AddBatch(TanniryoGyoShubetsu.HyomensuiHoseiChi, Kigo('h', "表面水補正値"), TANNI_KG_M3, b => Tochu(Of(_k.HyomensuiHoseiChi, b)));
            AddBatch(TanniryoGyoShubetsu.HyomensuiHosei, Kigo('i', "表面水補正"), TANNI_KG_M3, b => Tochu(Of(_k.HyomensuiHosei, b)));
            AddBatch(TanniryoGyoShubetsu.YoryoHenko, Kigo('j', "容量変更"), TANNI_KG, b => Tochu(Of(_k.YoryoHenko, b)), true);
            AddBatch(TanniryoGyoShubetsu.SetteiChi, Kigo('k', "設定値"), TANNI_KG, b => Keta(Of(_k.JunsanSetteiChi, b)));
            AddBatch(TanniryoGyoShubetsu.SetteiTanni, Kigo('m', "設定値単位量"), TANNI_KG_M3, b => Keta(Of(_k.SetteiTanni, b), r => r.KeiryoKeta + TANNI_KETA_TSUIKA));
        }

        /// <summary>判定の行（〔A〕〜合否判定）。骨材の〔A〕〔B〕と判定は区分ごとに結合する</summary>
        public void AddHantei()
        {
            Add(TanniryoGyoShubetsu.TanniA, "設定値の単位量〔A〕", TANNI_KG_M3, Ketsugo(i => FormatSuchi(_k.TanniA[i], _k.Retsu[i].KeiryoKeta + TANNI_KETA_TSUIKA)), true);
            AddBatch(TanniryoGyoShubetsu.KeiryoChi, Kigo('n', "計量値"), TANNI_KG, b => Keta(Of(_k.KeiryoChi, b)));
            Add(TanniryoGyoShubetsu.KeiryoKei, Kigo('p', "運搬車1台分計量値計"), TANNI_KG, Keta(_k.KeiryoKei));
            Add(TanniryoGyoShubetsu.TanniB, "運搬車1台平均単位量〔B〕", TANNI_KG_M3, Ketsugo(i => FormatSuchi(_k.TanniB[i], _k.Retsu[i].KeiryoKeta + TANNI_KETA_TSUIKA)), true);
            Add(TanniryoGyoShubetsu.Sa, "差（B－A）÷A×100", "", Ketsugo(i => FormatSa(_k.Sa[i], _k.GosaInjiKeta)), true);
            Add(TanniryoGyoShubetsu.HanteiKijun, "合否判定基準", "", Ketsugo(i => FormatKijun(_k.HanteiKijun[i])), true);
            Add(TanniryoGyoShubetsu.Hantei, "合否判定", "", Ketsugo(i => FormatGohi(_k.Gohi[i])), true);
        }

        /// <summary>逆算の行（容量変更〜逆算した配合値）</summary>
        public void AddGyakusan()
        {
            AddBatch(TanniryoGyoShubetsu.GyakuYoryoHenko, Kigo('q', "容量変更"), TANNI_KG_M3, b => Tochu(Of(_k.GyakuYoryoHenko, b)), true);
            AddBatch(TanniryoGyoShubetsu.GyakuHyomensuiHoseiChi, Kigo('r', "表面水補正値"), TANNI_KG_M3, b => Tochu(Of(_k.GyakuHyomensuiHoseiChi, b)));
            AddBatch(TanniryoGyoShubetsu.GyakuHyomensuiHosei, Kigo('s', "表面水補正"), TANNI_KG_M3, b => Tochu(Of(_k.GyakuHyomensuiHosei, b)));
            AddBatch(TanniryoGyoShubetsu.GyakuMarume, Kigo('t', "丸め"), TANNI_KG_M3, b => Keta(Of(_k.GyakuMarume, b)));
            AddBatch(TanniryoGyoShubetsu.GyakuYosekiHosho, Kigo('u', _yosekiMei), TANNI_KG_M3, b => Tochu(Of(_k.GyakuYosekiHosho, b)));
            AddBatch(TanniryoGyoShubetsu.GyakuMarume2, Kigo('v', "丸め"), TANNI_KG_M3, b => Keta(Of(_k.GyakuMarume2, b)));
            Add(TanniryoGyoShubetsu.GyakusanHaigoChi, Kigo('w', "逆算した配合値〔単位量〕"), TANNI_KG_M3, Keta(_k.GyakusanHaigoChi));
        }

        private void Add(TanniryoGyoShubetsu shubetsu, string midashi, string tanni, IReadOnlyList<string?> atai, bool isKetsugo = false)
        {
            _gyo.Add(new TanniryoInjiGyo(shubetsu, midashi, "", null, atai, tanni, isKetsugo));
        }

        /// <summary>バッチごとの行をバッチ数の小さい順に足す。isNeri なら見出しの右に「(練量m3)」を添える</summary>
        private void AddBatch(TanniryoGyoShubetsu shubetsu, string midashi, string tanni,
            Func<TanniryoBatchGyo, IReadOnlyList<string?>> atai, bool isNeri = false)
        {
            foreach (TanniryoBatchGyo b in _k.HyomensuiRitsu.OrderBy(b => b.BatchNo))
            {
                string sho = isNeri && b.NeriRyo is decimal n ? "(" + FormatSuchi(n, 2) + "m3)" : "";
                _gyo.Add(new TanniryoInjiGyo(shubetsu, midashi, sho, b.BatchNo, atai(b), tanni));
            }
        }

        /// <summary>バッチの行の中から、同じバッチの値を取り出す</summary>
        private static IReadOnlyList<decimal?> Of(IReadOnlyList<TanniryoBatchGyo> gyo, TanniryoBatchGyo batch)
        {
            return gyo.First(g => g.BatchNo == batch.BatchNo).Atai;
        }

        /// <summary>列ごとの KEIRYO_KETA（keta を渡したときはその桁）で表示する</summary>
        private List<string?> Keta(IReadOnlyList<decimal?> atai, Func<TanniryoRetsuJoho, int>? keta = null)
        {
            return _retsu.Select(r => FormatSuchi(atai[r.Index], keta?.Invoke(r) ?? r.KeiryoKeta)).ToList();
        }

        /// <summary>途中の値として小数4桁で表示する</summary>
        private List<string?> Tochu(IReadOnlyList<decimal?> atai)
        {
            return _retsu.Select(r => FormatSuchi(atai[r.Index], TOCHU_KETA)).ToList();
        }

        /// <summary>
        /// 骨材を区分ごとに結合する行。骨材の列は、結合する範囲の最初の列に計の列の値を入れ、ほかの列は空欄。
        /// それ以外の列はその列の値
        /// </summary>
        /// <param name="hyoji">15列の中の列の位置 → 印字文字列</param>
        private List<string?> Ketsugo(Func<int, string?> hyoji)
        {
            var atai = _retsu.Select(r => ZairyoKbn.IsKotsuzai(r.ZairyoKbn) ? null : hyoji(r.Index)).ToList();
            foreach (TanniryoKetsugo k in _ketsugo)
            {
                atai[k.Kaishi] = hyoji(k.KeiRetsu);
            }
            return atai;
        }
    }
}
