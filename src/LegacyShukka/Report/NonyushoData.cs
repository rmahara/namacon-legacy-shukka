using System.Data;
using System.Globalization;
using LegacyShukka.Common;

namespace LegacyShukka.Report;

/// <summary>
/// 累計の計算に使う伝票1件（同じ予定（出荷日・出荷No・枝番）の伝票）
/// </summary>
/// <param name="ShukkaNo">伝票番号（出荷No-枝番-累計台数。例: 001-01-02）</param>
/// <param name="HatsuJikoku">発時刻（HH:mm）</param>
/// <param name="SeizoRyo">製造量（m³）</param>
public sealed record NonyushoRuikeiGyo(string ShukkaNo, string HatsuJikoku, decimal? SeizoRyo);

/// <summary>
/// 納入書の配合表の1列（見出しと配合計画値の文字列）
/// </summary>
public sealed record NonyushoHaigoRetsu(string Midashi, string Atai);

/// <summary>
/// 納入書を組み立てる入力（DB から読んだ値）。Kumitate に渡せば DB なしでテストできる。
/// ShukkaNo は伝票番号（出荷No-枝番-累計台数。例: 001-01-02）
/// </summary>
public sealed record NonyushoNyuryoku(
    string ShukkaNo,
    string ShukkaBi,
    string SekoshaMei,
    string GenbaMei,
    string ShaBan,
    string HatsuJikoku,
    decimal? SeizoRyo,
    decimal? Ruikei,
    string Yobikata,
    int? YobiKyodo,
    int? Slump,
    int? SaidaiSunpo,
    decimal? SaikotsuzaiRitsu,
    string HaigoBiko,
    IReadOnlyList<BinJoho> Bins,
    IReadOnlyList<HaigoTanniJoho> HaigoTanni,
    string KaishaMei,
    string KojoMei);

/// <summary>
/// レディーミクストコンクリート納入書の1伝票分（設計書 7-2）。印字する文字列まで作る（空欄は ""）。
/// DB から読むのは Sakusei、組み立て（計算）は Kumitate。Graphics を使わないのでテストできる
/// </summary>
public sealed class NonyushoData
{
    /// <summary>宛先の後ろに付ける敬称</summary>
    public const string KEISHO = "殿";

    /// <summary>備考の1行目（配合の種別）</summary>
    public const string BIKO_HAIGO_SHUBETSU = "配合の種別: 標準配合";

    /// <summary>納入容積・累計の小数桁</summary>
    private const int KETA_YOSEKI = 2;

    /// <summary>水セメント比・水結合材比・細骨材率の小数桁</summary>
    private const int KETA_HI = 1;

    /// <summary>百分率にする掛け算</summary>
    private const decimal HYAKU = 100m;

    /// <summary>呼び方の語の数が、セメントの種類による記号を含むとみなす最小の数（例: 普通 21-15-20 N）</summary>
    private const int YOBIKATA_GO_SU_CEMENT_ARI = 3;

    /// <summary>
    /// 配合表に出す列（単位量計量印字記録の列の位置。計の列は除く）
    /// </summary>
    private static readonly int[] HAIGO_RETSU = { 0, 1, 2, 3, 4, 5, 6, 8, 9, 10, 12, 13, 14 };

    private static readonly char[] KUGIRI = { ' ', '　', '\t' };

    /// <summary>No.（伝票番号。出荷No-枝番-累計台数。例: 001-01-02）</summary>
    public string ShukkaNo { get; init; } = "";
    /// <summary>納入年月日（yyyy年M月d日）</summary>
    public string NonyuBi { get; init; } = "";
    /// <summary>宛先（施工者名＋殿）</summary>
    public string Atesaki { get; init; } = "";
    public string KaishaMei { get; init; } = "";
    public string KojoMei { get; init; } = "";
    /// <summary>納入場所（現場名）</summary>
    public string NonyuBasho { get; init; } = "";
    /// <summary>運搬車番号（車番）</summary>
    public string ShaBan { get; init; } = "";
    /// <summary>納入時刻 発（発時刻）</summary>
    public string HatsuJikoku { get; init; } = "";
    /// <summary>納入時刻 着（現場で手書きするので空欄）</summary>
    public string ChakuJikoku { get; init; } = "";
    /// <summary>納入容積（製造量。小数2桁）</summary>
    public string NonyuYoseki { get; init; } = "";
    /// <summary>累計（同じ予定（出荷日・出荷No・枝番。同じ契約・同じ配合）の、この伝票までの合計。小数2桁）</summary>
    public string Ruikei { get; init; } = "";
    /// <summary>コンクリートの種類による記号（呼び方の最初の語）</summary>
    public string YobikataKigo { get; init; } = "";
    public string YobiKyodo { get; init; } = "";
    public string Slump { get; init; } = "";
    public string SaidaiSunpo { get; init; } = "";
    /// <summary>セメントの種類による記号（呼び方の最後の語）</summary>
    public string CementKigo { get; init; } = "";
    /// <summary>配合表（13列）</summary>
    public IReadOnlyList<NonyushoHaigoRetsu> HaigoRetsu { get; init; } = Array.Empty<NonyushoHaigoRetsu>();
    /// <summary>水セメント比（%）</summary>
    public string MizuCementHi { get; init; } = "";
    /// <summary>水結合材比（%）</summary>
    public string MizuKetsugozaiHi { get; init; } = "";
    /// <summary>細骨材率（%）</summary>
    public string SaikotsuzaiRitsu { get; init; } = "";
    /// <summary>スラッジ固形分率（%）。空欄</summary>
    public string SludgeKokeibunRitsu { get; init; } = "";
    /// <summary>備考（1行目は配合の種別、2行目は配合の備考）</summary>
    public IReadOnlyList<string> Biko { get; init; } = Array.Empty<string>();

    // ============================================================
    // DB からの読み込み
    // ============================================================

    /// <summary>
    /// 1伝票分を DB から読み込んで組み立てる（Yomikomi → Kumitate）
    /// </summary>
    /// <exception cref="InvalidOperationException">伝票が T_JISSEKI にない</exception>
    public static NonyushoData Sakusei(DenpyoKey key)
    {
        return Kumitate(Yomikomi(key));
    }

    /// <summary>
    /// 1伝票分の入力を DB から読み込む
    /// </summary>
    /// <exception cref="InvalidOperationException">伝票が T_JISSEKI にない</exception>
    public static NonyushoNyuryoku Yomikomi(DenpyoKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        DataTable dt = DbAccess.Query(
            "SELECT J.SHUKKA_BI, J.SHA_BAN, J.HATSU_JIKOKU, J.SEIZO_RYO, J.HAIGO_NO, " +
            "       K.SEKOSHA_MEI, K.GENBA_MEI, H.YOBIKATA, H.YOBI_KYODO, H.SLUMP, H.SAIDAI_SUNPO, H.SAIKOTSUZAI_RITSU, H.BIKO " +
            "FROM T_JISSEKI J " +
            "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
            "LEFT JOIN M_HAIGO H ON H.HAIGO_NO = J.HAIGO_NO " +
            "WHERE " + DenpyoKey.Where("J"),
            key.P());
        if (dt.Rows.Count == 0)
        {
            throw new InvalidOperationException("出荷日 " + key.ShukkaBi + " の伝票No " + key.Bangou + " の出荷実績がありません。");
        }

        DataRow r = dt.Rows[0];
        string shukkaBi = DbAccess.ToStr(r["SHUKKA_BI"]);
        return new NonyushoNyuryoku(
            ShukkaNo: key.Bangou,
            ShukkaBi: shukkaBi,
            SekoshaMei: DbAccess.ToStr(r["SEKOSHA_MEI"]),
            GenbaMei: DbAccess.ToStr(r["GENBA_MEI"]),
            ShaBan: DbAccess.ToStr(r["SHA_BAN"]),
            HatsuJikoku: DbAccess.ToStr(r["HATSU_JIKOKU"]),
            SeizoRyo: DbAccess.ToDecimal(r["SEIZO_RYO"]),
            Ruikei: KeisanRuikei(YomikomiRuikei(key.Yotei), key.Bangou),
            Yobikata: DbAccess.ToStr(r["YOBIKATA"]),
            YobiKyodo: DbAccess.ToInt(r["YOBI_KYODO"]),
            Slump: DbAccess.ToInt(r["SLUMP"]),
            SaidaiSunpo: DbAccess.ToInt(r["SAIDAI_SUNPO"]),
            SaikotsuzaiRitsu: DbAccess.ToDecimal(r["SAIKOTSUZAI_RITSU"]),
            HaigoBiko: DbAccess.ToStr(r["BIKO"]),
            Bins: TanniryoCalc.YomikomiBin(),
            HaigoTanni: TanniryoCalc.YomikomiHaigoTanni(DbAccess.ToStr(r["HAIGO_NO"])),
            KaishaMei: Settei.KaishaMei,
            KojoMei: Settei.KojoMei);
    }

    /// <summary>
    /// 同じ予定の伝票（累計の計算に使う）。予定は出荷日・契約・配合で1つ（同じ契約でも配合が違えば枝番の違う予定）なので、
    /// 累計は配合ごとの、その日の現場への納入量になる
    /// </summary>
    private static IReadOnlyList<NonyushoRuikeiGyo> YomikomiRuikei(YoteiKey yotei)
    {
        DataTable dt = DbAccess.Query(
            "SELECT " + DenpyoKey.BangouSql("J") + " AS DENPYO_NO, J.HATSU_JIKOKU, J.SEIZO_RYO FROM T_JISSEKI J " +
            "WHERE " + YoteiKey.Where("J"),
            yotei.P());
        return dt.Rows.Cast<DataRow>()
            .Select(r => new NonyushoRuikeiGyo(
                DbAccess.ToStr(r["DENPYO_NO"]),
                DbAccess.ToStr(r["HATSU_JIKOKU"]),
                DbAccess.ToDecimal(r["SEIZO_RYO"])))
            .ToList();
    }

    // ============================================================
    // 組み立て（DB を使わない）
    // ============================================================

    /// <summary>
    /// 入力から、印字する文字列を組み立てる
    /// </summary>
    public static NonyushoData Kumitate(NonyushoNyuryoku n)
    {
        ArgumentNullException.ThrowIfNull(n);
        decimal?[] keikaku = GetHaigoKeikaku(n.Bins, n.HaigoTanni);
        string[] go = n.Yobikata.Split(KUGIRI, StringSplitOptions.RemoveEmptyEntries);

        return new NonyushoData
        {
            ShukkaNo = n.ShukkaNo,
            NonyuBi = FormatNonyuBi(n.ShukkaBi),
            Atesaki = n.SekoshaMei + " " + KEISHO,
            KaishaMei = n.KaishaMei,
            KojoMei = n.KojoMei,
            NonyuBasho = n.GenbaMei,
            ShaBan = n.ShaBan,
            HatsuJikoku = n.HatsuJikoku,
            ChakuJikoku = "",
            NonyuYoseki = Moji(n.SeizoRyo, KETA_YOSEKI),
            Ruikei = Moji(n.Ruikei, KETA_YOSEKI),
            YobikataKigo = go.Length > 0 ? go[0] : "",
            YobiKyodo = Moji(n.YobiKyodo),
            Slump = Moji(n.Slump),
            SaidaiSunpo = Moji(n.SaidaiSunpo),
            CementKigo = go.Length >= YOBIKATA_GO_SU_CEMENT_ARI ? go[^1] : "",
            HaigoRetsu = MakeHaigoRetsu(n.Bins, n.HaigoTanni, keikaku),
            MizuCementHi = Moji(KeisanMizuCementHi(keikaku[TanniryoRetsu.MIZU], keikaku[TanniryoRetsu.CEMENT]), KETA_HI),
            MizuKetsugozaiHi = Moji(KeisanMizuKetsugozaiHi(
                keikaku[TanniryoRetsu.MIZU], keikaku[TanniryoRetsu.CEMENT],
                new[] { keikaku[TanniryoRetsu.KONWAZAI_1], keikaku[TanniryoRetsu.KONWAZAI_2] }), KETA_HI),
            SaikotsuzaiRitsu = Moji(n.SaikotsuzaiRitsu, KETA_HI),
            SludgeKokeibunRitsu = "",
            Biko = new[] { BIKO_HAIGO_SHUBETSU, n.HaigoBiko },
        };
    }

    /// <summary>
    /// 累計 ＝ 伝票を発時刻順（同じ時刻は伝票番号順）に並べて、先頭から shukkaNo（伝票番号）の伝票までの製造量の合計。
    /// shukkaNo の伝票がなければ null
    /// </summary>
    public static decimal? KeisanRuikei(IEnumerable<NonyushoRuikeiGyo> gyo, string shukkaNo)
    {
        ArgumentNullException.ThrowIfNull(gyo);
        decimal goukei = 0m;
        foreach (var g in gyo.OrderBy(g => g.HatsuJikoku, StringComparer.Ordinal).ThenBy(g => g.ShukkaNo, StringComparer.Ordinal))
        {
            goukei += g.SeizoRyo ?? 0m;
            if (g.ShukkaNo == shukkaNo)
            {
                return goukei;
            }
        }
        return null;
    }

    /// <summary>
    /// 水セメント比（%）＝ 水 ÷ セメント × 100（小数1桁に四捨五入）。水が空欄、セメントが空欄か 0 なら null
    /// </summary>
    public static decimal? KeisanMizuCementHi(decimal? mizu, decimal? cement)
    {
        if (mizu is not decimal w || cement is not decimal c || c == 0m)
        {
            return null;
        }
        return Marume.Round(w / c * HYAKU, KETA_HI);
    }

    /// <summary>
    /// 水結合材比（%）＝ 水 ÷（セメント ＋ 混和材の合計）× 100（小数1桁に四捨五入）。
    /// 混和材がない（すべて空欄か合計が 0）、水が空欄、割る数が 0 なら null
    /// </summary>
    public static decimal? KeisanMizuKetsugozaiHi(decimal? mizu, decimal? cement, IEnumerable<decimal?> konwazai)
    {
        ArgumentNullException.ThrowIfNull(konwazai);
        decimal konwazaiKei = konwazai.Sum(k => k ?? 0m);
        if (mizu is not decimal w || konwazaiKei == 0m)
        {
            return null;
        }
        decimal waru = (cement ?? 0m) + konwazaiKei;
        if (waru == 0m)
        {
            return null;
        }
        return Marume.Round(w / waru * HYAKU, KETA_HI);
    }

    /// <summary>
    /// 配合のビン番号 → 帳票の列の位置。単位量計量印字記録と同じ詰め方（TanniryoCalc.GetBinRetsu）で、配合で使うビンだけを詰める
    /// </summary>
    private static IReadOnlyDictionary<int, int> GetHaigoBinRetsu(IReadOnlyList<BinJoho> bins, IReadOnlyList<HaigoTanniJoho> haigoTanni)
    {
        return TanniryoCalc.GetBinRetsu(bins, haigoTanni.Where(t => t.TanniRyo != null).Select(t => t.BinNo)).Retsu;
    }

    /// <summary>
    /// 帳票の列（15列）ごとの配合計画値。使用を外したビンと、単位量がないビンは null
    /// </summary>
    private static decimal?[] GetHaigoKeikaku(IReadOnlyList<BinJoho> bins, IReadOnlyList<HaigoTanniJoho> haigoTanni)
    {
        IReadOnlyDictionary<int, int> binRetsu = GetHaigoBinRetsu(bins, haigoTanni);
        var keikaku = new decimal?[TanniryoCalc.RETSU_SU];
        foreach (HaigoTanniJoho t in haigoTanni)
        {
            if (binRetsu.TryGetValue(t.BinNo, out int idx))
            {
                keikaku[idx] = t.TanniRyo;
            }
        }
        return keikaku;
    }

    /// <summary>
    /// 配合表の13列。見出しは配合表の列の名前（TanniryoCalc.GetRetsuMei。例: 粗骨材①）で、ビンのない列も同じ名前（値は空欄）。
    /// 区分の中は配合で使うビンをビン番号の順に①②③へ詰める（ビンの材料名は使わない）
    /// </summary>
    private static IReadOnlyList<NonyushoHaigoRetsu> MakeHaigoRetsu(
        IReadOnlyList<BinJoho> bins, IReadOnlyList<HaigoTanniJoho> haigoTanni, decimal?[] keikaku)
    {
        IReadOnlyDictionary<int, int> binRetsu = GetHaigoBinRetsu(bins, haigoTanni);
        var binByRetsu = binRetsu.ToDictionary(kv => kv.Value, kv => bins.First(b => b.BinNo == kv.Key));
        return HAIGO_RETSU
            .Select(retsu =>
            {
                BinJoho? bin = binByRetsu.GetValueOrDefault(retsu);
                string atai = bin == null ? "" : Moji(keikaku[retsu], bin.KeiryoKeta);
                return new NonyushoHaigoRetsu(TanniryoCalc.GetRetsuMei(retsu), atai);
            })
            .ToList();
    }

    /// <summary>yyyy-MM-dd を yyyy年M月d日 にする。日付でなければそのまま</summary>
    private static string FormatNonyuBi(string hizuke)
    {
        if (DateTime.TryParseExact(hizuke, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
        {
            return d.ToString("yyyy年M月d日", CultureInfo.InvariantCulture);
        }
        return hizuke;
    }

    private static string Moji(decimal? value, int keta)
    {
        return TanniryoCalc.FormatSuchi(value, keta) ?? "";
    }

    private static string Moji(int? value)
    {
        return value?.ToString(CultureInfo.InvariantCulture) ?? "";
    }

    /// <summary>単位量計量印字記録の列の位置（0 始まり）のうち、納入書の計算に使うもの</summary>
    private static class TanniryoRetsu
    {
        public const int CEMENT = 0;
        public const int KONWAZAI_1 = 1;
        public const int KONWAZAI_2 = 2;
        public const int MIZU = 3;
    }
}
