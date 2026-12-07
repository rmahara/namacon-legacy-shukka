using System.Data;
using System.Globalization;
using LegacyShukka.Common;

namespace LegacyShukka.Report;

/// <summary>
/// 単位量計量印字記録の計算。
/// ・Yomikomi: DB から1出荷分の入力（TanniryoNyuryoku）を読み込む
/// ・Keisan: 入力から帳票の値（TanniryoKekka）を計算する（DB を使わない）
/// ・Sakusei: Yomikomi と Keisan をまとめて行う
/// 帳票の列は15列（材料13列＋細骨材計＋粗骨材計）で、並びは配合表の順の
/// セメント、混和材①②、水、細骨材①②③、細骨材計、粗骨材①②③、粗骨材計、混和剤①②③。
/// どの列に入るかは M_BIN の材料区分で決め、区分の中は配合ごとに、使うビンをビン番号の小さい順に①②③へ詰める
/// （GetBinRetsu。ビン番号は貯蔵ビンの並びで、配合表の順とは別）
/// </summary>
public static class TanniryoCalc
{
    // ============================================================
    // 列の定義
    // ============================================================

    /// <summary>帳票の列数（材料13列＋計の2列）</summary>
    public const int RETSU_SU = 15;

    /// <summary>細骨材計の列の位置（0 始まり）</summary>
    public const int RETSU_SAIKOTSUZAI_KEI = 7;

    /// <summary>粗骨材計の列の位置（0 始まり）</summary>
    public const int RETSU_SOKOTSUZAI_KEI = 11;


    /// <summary>材料区分: セメント</summary>
    public const int KBN_CEMENT = 1;
    /// <summary>材料区分: 混和材</summary>
    public const int KBN_KONWAZAI = 2;
    /// <summary>材料区分: 水</summary>
    public const int KBN_MIZU = 3;
    /// <summary>材料区分: 細骨材</summary>
    public const int KBN_SAIKOTSUZAI = 4;
    /// <summary>材料区分: 粗骨材</summary>
    public const int KBN_SOKOTSUZAI = 5;
    /// <summary>材料区分: 混和剤</summary>
    public const int KBN_KONWAZAI_EKI = 6;

    /// <summary>表面水率の平均の小数桁</summary>
    private const int HYOMENSUI_KETA = 1;

    /// <summary>計の列の桁が決められないときの既定値</summary>
    private const int DEFAULT_KEIRYO_KETA = 0;
    private const int DEFAULT_TANNI_KETA = 1;

    /// <summary>
    /// 材料区分ごとの帳票の列の位置（0 始まり、①②③の順）。列の数がその区分のビンの数の上限
    /// </summary>
    private static readonly IReadOnlyDictionary<int, int[]> KBN_RETSU = new Dictionary<int, int[]>
    {
        [KBN_CEMENT] = new[] { 0 },
        [KBN_KONWAZAI] = new[] { 1, 2 },
        [KBN_MIZU] = new[] { 3 },
        [KBN_SAIKOTSUZAI] = new[] { 4, 5, 6 },
        [KBN_SOKOTSUZAI] = new[] { 8, 9, 10 },
        [KBN_KONWAZAI_EKI] = new[] { 12, 13, 14 },
    };

    /// <summary>区分の中の順番を表す丸数字（①②③）</summary>
    private static readonly string[] MARU_SUJI = { "①", "②", "③" };

    /// <summary>
    /// 配合表の列の名前（0〜14 の列の位置ごと。例: 粗骨材①）。材料区分の名前 ＋ 区分の中の順番の丸数字で作る。
    /// 列が1つの区分（セメント、水）は丸数字を付けない。計の列は「細骨材計」「粗骨材計」
    /// </summary>
    private static readonly string[] RETSU_MEI = MakeRetsuMei();

    private static string[] MakeRetsuMei()
    {
        var mei = new string[RETSU_SU];
        foreach (var (kbn, retsu) in KBN_RETSU)
        {
            for (int i = 0; i < retsu.Length; i++)
            {
                mei[retsu[i]] = ZairyoKbn.GetMei(kbn) + (retsu.Length == 1 ? "" : MARU_SUJI[i]);
            }
        }
        mei[RETSU_SAIKOTSUZAI_KEI] = ZairyoKbn.GetMei(KBN_SAIKOTSUZAI) + "計";
        mei[RETSU_SOKOTSUZAI_KEI] = ZairyoKbn.GetMei(KBN_SOKOTSUZAI) + "計";
        return mei;
    }

    /// <summary>
    /// 配合表の列の名前（例: 粗骨材①）。帳票（単位量計量印字記録）と納入書の列見出し、配合情報の「配合表の列」に使う。
    /// ビンの材料名（M_BIN.ZAIRYO_MEI。実際の材料名）とは別で、材料区分と区分の中のビン番号の順番だけで決まる
    /// </summary>
    /// <param name="retsu">列の位置（0〜14）</param>
    public static string GetRetsuMei(int retsu)
    {
        return RETSU_MEI[retsu];
    }

    /// <summary>
    /// 配合のビン番号 → 配合表の列の名前（例: 粗骨材①）の対応。列の詰め方は GetBinRetsu と同じ
    /// </summary>
    /// <param name="bins">M_BIN の内容</param>
    /// <param name="haigoBinNos">配合で使うビン（単位量があるビン）の番号</param>
    public static IReadOnlyDictionary<int, string> GetBinRetsuMei(IEnumerable<BinJoho> bins, IEnumerable<int> haigoBinNos)
    {
        return GetBinRetsu(bins, haigoBinNos).Retsu.ToDictionary(kv => kv.Key, kv => RETSU_MEI[kv.Value]);
    }

    /// <summary>
    /// 材料区分ごとのビンの数の上限（帳票の列の数）。区分が不正なら 0
    /// </summary>
    public static int GetBinSuMax(int zairyoKbn)
    {
        return KBN_RETSU.TryGetValue(zairyoKbn, out int[]? retsu) ? retsu.Length : 0;
    }

    /// <summary>
    /// 配合ごとに、ビン番号 → 帳票の列の位置（0〜14）の対応を作る（列を詰める）。
    /// 材料区分で列の範囲を決め、区分の中は、配合で使うビンをビン番号の小さい順に①②③へ詰め、
    /// その後ろに、配合にないのに値があるビン（動荷重だけにあるビン）をビン番号の小さい順に足す。
    /// 例: 細骨材が S1 と S3 の配合なら 細骨材① ＝ S1、細骨材② ＝ S3。
    /// 使用を外したビン、M_BIN にないビン、区分が不正なビンは列に入れない。
    /// 区分の列の数を超えたビンは列に入れず、AfureBinNo に返す（エラーにはしない）
    /// </summary>
    /// <param name="bins">M_BIN の内容</param>
    /// <param name="haigoBinNos">配合で使うビン（単位量があるビン）の番号</param>
    /// <param name="tsuikaBinNos">配合のビンの後ろに足すビン（動荷重に値があるビン）の番号。配合にあるビンは無視する</param>
    public static BinRetsuTaio GetBinRetsu(IEnumerable<BinJoho> bins, IEnumerable<int> haigoBinNos, IEnumerable<int>? tsuikaBinNos = null)
    {
        ArgumentNullException.ThrowIfNull(bins);
        ArgumentNullException.ThrowIfNull(haigoBinNos);
        var binByNo = bins.Where(b => b.Shiyo && KBN_RETSU.ContainsKey(b.ZairyoKbn))
            .GroupBy(b => b.BinNo).ToDictionary(g => g.Key, g => g.First());
        var haigo = haigoBinNos.Where(binByNo.ContainsKey).Distinct().OrderBy(n => n).ToList();
        var tsuika = (tsuikaBinNos ?? Enumerable.Empty<int>())
            .Where(n => binByNo.ContainsKey(n) && !haigo.Contains(n)).Distinct().OrderBy(n => n);

        var taio = new Dictionary<int, int>();
        var afure = new List<int>();
        var tsumetaSu = new Dictionary<int, int>();   // 材料区分 → 詰めた列の数
        foreach (int binNo in haigo.Concat(tsuika))
        {
            int kbn = binByNo[binNo].ZairyoKbn;
            int[] retsu = KBN_RETSU[kbn];
            int n = tsumetaSu.GetValueOrDefault(kbn);
            if (n >= retsu.Length)
            {
                afure.Add(binNo);
                continue;
            }
            taio[binNo] = retsu[n];
            tsumetaSu[kbn] = n + 1;
        }
        return new BinRetsuTaio(taio, afure);
    }
    /// <summary>骨材（細骨材・粗骨材）の材料区分なら true</summary>
    public static bool IsKotsuzai(int zairyoKbn)
    {
        return zairyoKbn == KBN_SAIKOTSUZAI || zairyoKbn == KBN_SOKOTSUZAI;
    }

    // ============================================================
    // DB からの読み込み
    // ============================================================

    /// <summary>
    /// 帳票に出す出荷No の一覧を出荷No 順で返す
    /// </summary>
    /// <param name="shukkaBiFrom">出荷日（開始）yyyy-MM-dd</param>
    /// <param name="shukkaBiTo">出荷日（終了）yyyy-MM-dd</param>
    /// <param name="shukkaNoFrom">出荷No（開始）。null・空文字なら条件にしない</param>
    /// <param name="shukkaNoTo">出荷No（終了）。null・空文字なら条件にしない</param>
    public static IReadOnlyList<string> GetShukkaNoList(string shukkaBiFrom, string shukkaBiTo, string? shukkaNoFrom, string? shukkaNoTo)
    {
        DataTable dt = DbAccess.Query(
            "SELECT SHUKKA_NO FROM T_JISSEKI " +
            "WHERE SHUKKA_BI BETWEEN @BI_FROM AND @BI_TO " +
            "AND (@NO_FROM IS NULL OR SHUKKA_NO >= @NO_FROM) " +
            "AND (@NO_TO IS NULL OR SHUKKA_NO <= @NO_TO) " +
            "ORDER BY SHUKKA_NO",
            DbAccess.P("@BI_FROM", shukkaBiFrom),
            DbAccess.P("@BI_TO", shukkaBiTo),
            DbAccess.P("@NO_FROM", string.IsNullOrWhiteSpace(shukkaNoFrom) ? null : shukkaNoFrom.Trim()),
            DbAccess.P("@NO_TO", string.IsNullOrWhiteSpace(shukkaNoTo) ? null : shukkaNoTo.Trim()));
        return dt.Rows.Cast<DataRow>().Select(r => DbAccess.ToStr(r["SHUKKA_NO"])).ToList();
    }

    /// <summary>
    /// 帳票に出す出荷No の一覧を出荷No 順で返す（日付を DateTime で渡す版）
    /// </summary>
    public static IReadOnlyList<string> GetShukkaNoList(DateTime shukkaBiFrom, DateTime shukkaBiTo, string? shukkaNoFrom, string? shukkaNoTo)
    {
        return GetShukkaNoList(
            shukkaBiFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            shukkaBiTo.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            shukkaNoFrom,
            shukkaNoTo);
    }

    /// <summary>
    /// 1出荷分を DB から読み込んで計算する（Yomikomi → Keisan）
    /// </summary>
    /// <param name="shukkaNo">出荷No</param>
    /// <exception cref="InvalidOperationException">出荷No が T_JISSEKI にない</exception>
    public static TanniryoKekka Sakusei(string shukkaNo)
    {
        return Keisan(Yomikomi(shukkaNo));
    }

    /// <summary>
    /// 1出荷分の計算の入力を DB から読み込む。
    /// 合否判定基準と差の桁は M_SETTEI から読む
    /// </summary>
    /// <param name="shukkaNo">出荷No</param>
    /// <exception cref="InvalidOperationException">出荷No が T_JISSEKI にない</exception>
    public static TanniryoNyuryoku Yomikomi(string shukkaNo)
    {
        TanniryoHeader header = YomikomiHeader(shukkaNo);
        return new TanniryoNyuryoku(
            header,
            YomikomiBin(),
            YomikomiHaigoTanni(header.HaigoNo),
            YomikomiDokaju(shukkaNo),
            Settei.GetHanteiKijunAll(),
            Settei.GosaInjiKeta);
    }

    private static TanniryoHeader YomikomiHeader(string shukkaNo)
    {
        DataTable dt = DbAccess.Query(
            "SELECT J.SHUKKA_BI, J.SHUKKA_NO, K.SEKOSHA_MEI, K.GENBA_MEI, J.HAIGO_NO, H.YOBIKATA, " +
            "       J.SHA_BAN, J.SEIZO_RYO, J.RUIKEI_DAISU, J.HATSU_JIKOKU, H.YOSEKI_WARIMASHI " +
            "FROM T_JISSEKI J " +
            "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
            "LEFT JOIN M_HAIGO H ON H.HAIGO_NO = J.HAIGO_NO " +
            "WHERE J.SHUKKA_NO = @SHUKKA_NO",
            DbAccess.P("@SHUKKA_NO", shukkaNo));
        if (dt.Rows.Count == 0)
        {
            throw new InvalidOperationException("出荷No " + shukkaNo + " の出荷実績がありません。");
        }

        DataRow r = dt.Rows[0];
        return new TanniryoHeader(
            DbAccess.ToStr(r["SHUKKA_BI"]),
            DbAccess.ToStr(r["SHUKKA_NO"]),
            DbAccess.ToStr(r["SEKOSHA_MEI"]),
            DbAccess.ToStr(r["GENBA_MEI"]),
            DbAccess.ToStr(r["HAIGO_NO"]),
            DbAccess.ToStr(r["YOBIKATA"]),
            DbAccess.ToStr(r["SHA_BAN"]),
            DbAccess.ToDecimal(r["SEIZO_RYO"]),
            DbAccess.ToInt(r["RUIKEI_DAISU"]),
            DbAccess.ToStr(r["HATSU_JIKOKU"]),
            DbAccess.ToDecimal(r["YOSEKI_WARIMASHI"]));
    }

    internal static IReadOnlyList<BinJoho> YomikomiBin()
    {
        DataTable dt = DbAccess.Query(
            "SELECT BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, TANNI_KETA, SHIYO_FLG FROM M_BIN ORDER BY BIN_NO");
        return dt.Rows.Cast<DataRow>()
            .Select(r => new BinJoho(
                DbAccess.ToInt(r["BIN_NO"]) ?? 0,
                DbAccess.ToInt(r["ZAIRYO_KBN"]) ?? 0,
                DbAccess.ToStr(r["ZAIRYO_MEI"]),
                DbAccess.ToInt(r["KEIRYO_KETA"]) ?? DEFAULT_KEIRYO_KETA,
                DbAccess.ToInt(r["TANNI_KETA"]) ?? DEFAULT_TANNI_KETA,
                DbAccess.ToInt(r["SHIYO_FLG"]) == 1))
            .ToList();
    }

    internal static IReadOnlyList<HaigoTanniJoho> YomikomiHaigoTanni(string haigoNo)
    {
        DataTable dt = DbAccess.Query(
            "SELECT BIN_NO, TANNI_RYO, KONGO_HIRITSU FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO ORDER BY BIN_NO",
            DbAccess.P("@HAIGO_NO", haigoNo));
        return dt.Rows.Cast<DataRow>()
            .Select(r => new HaigoTanniJoho(
                DbAccess.ToInt(r["BIN_NO"]) ?? 0,
                DbAccess.ToDecimal(r["TANNI_RYO"]),
                DbAccess.ToDecimal(r["KONGO_HIRITSU"])))
            .ToList();
    }

    private static IReadOnlyList<DokajuJoho> YomikomiDokaju(string shukkaNo)
    {
        DataTable dt = DbAccess.Query(
            "SELECT BATCH_NO, BIN_NO, NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU " +
            "FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO ORDER BY BATCH_NO, BIN_NO",
            DbAccess.P("@SHUKKA_NO", shukkaNo));
        return dt.Rows.Cast<DataRow>()
            .Select(r => new DokajuJoho(
                DbAccess.ToInt(r["BATCH_NO"]) ?? 0,
                DbAccess.ToInt(r["BIN_NO"]) ?? 0,
                DbAccess.ToDecimal(r["NERI_RYO"]),
                DbAccess.ToDecimal(r["SETTEI_CHI"]),
                DbAccess.ToDecimal(r["KEIRYO_CHI"]),
                DbAccess.ToDecimal(r["HYOMENSUI_RITSU"])))
            .ToList();
    }

    // ============================================================
    // 計算（DB を使わない）
    // ============================================================

    /// <summary>
    /// 1出荷分の帳票の値を計算する。DB を使わないので、入力を組み立てればテストできる。
    /// 計算はすべて decimal、丸めは四捨五入（Marume.Round）
    /// </summary>
    /// <param name="nyuryoku">計算の入力</param>
    /// <returns>計算結果（15列×各行）</returns>
    public static TanniryoKekka Keisan(TanniryoNyuryoku nyuryoku)
    {
        ArgumentNullException.ThrowIfNull(nyuryoku);

        // 列は伝票の配合ごとに詰める。配合にないのに動荷重に値があるビンは配合のビンの後ろに足す
        BinRetsuTaio taio = GetBinRetsu(nyuryoku.Bins,
            nyuryoku.HaigoTanni.Where(h => h.TanniRyo != null).Select(h => h.BinNo),
            nyuryoku.Dokaju.Where(HasAtai).Select(d => d.BinNo));
        IReadOnlyDictionary<int, int> binRetsu = taio.Retsu;
        IReadOnlyList<TanniryoRetsuJoho> retsu = MakeRetsu(nyuryoku.Bins, binRetsu);
        // 列のないビン（M_BIN にない・区分が不正・未使用・区分の列に入りきらない）は使わない
        var dokaju = nyuryoku.Dokaju.Where(d => binRetsu.ContainsKey(d.BinNo)).ToList();
        var batchNos = nyuryoku.Dokaju.Select(d => d.BatchNo).Distinct().OrderBy(n => n).ToList();

        var hyomensui = MakeBatchGyo(nyuryoku.Dokaju, dokaju, batchNos, binRetsu,
            d => IsKotsuzai(retsu[binRetsu[d.BinNo]].ZairyoKbn) ? d.HyomensuiRitsu : null);
        var settei = MakeBatchGyo(nyuryoku.Dokaju, dokaju, batchNos, binRetsu, d => d.SetteiChi);
        var keiryo = MakeBatchGyo(nyuryoku.Dokaju, dokaju, batchNos, binRetsu, d => d.KeiryoChi);

        decimal?[] setteiKei = Goukei(settei);
        decimal?[] keiryoKei = Goukei(keiryo);
        decimal? warukazu = Warukazu(nyuryoku.Header);
        decimal?[] tanniA = TanniRyo(retsu, setteiKei, warukazu);
        decimal?[] tanniB = TanniRyo(retsu, keiryoKei, warukazu);
        decimal?[] heikin = HyomensuiHeikin(hyomensui);

        var (sa, kijun, gohi) = Kyoyosa(retsu, tanniA, tanniB, nyuryoku.HanteiKijun, nyuryoku.GosaInjiKeta);
        decimal?[] modoshiRyo = ModoshiRyo(retsu, tanniA, heikin);
        decimal?[] modoshiGo = ModoshiGo(retsu, tanniB, modoshiRyo);
        var (kongoHiritsu, haigoKeikaku) = HaigoTanni(retsu, binRetsu, nyuryoku.HaigoTanni);

        return new TanniryoKekka
        {
            Header = nyuryoku.Header,
            Retsu = retsu,
            KongoHiritsu = kongoHiritsu,
            HaigoKeikakuChi = haigoKeikaku,
            HyomensuiRitsu = hyomensui,
            HyomensuiRitsuHeikin = heikin,
            SetteiChi = settei,
            SetteiKei = setteiKei,
            TanniA = tanniA,
            KeiryoChi = keiryo,
            KeiryoKei = keiryoKei,
            TanniB = tanniB,
            Sa = sa,
            HanteiKijun = kijun,
            Gohi = gohi,
            ModoshiRyo = modoshiRyo,
            ModoshiGo = modoshiGo,
            GyakusanGo = modoshiGo.ToArray(),   // 逆算後は表面水戻し後と同じ値
            GosaInjiKeta = nyuryoku.GosaInjiKeta,
            Keikoku = MakeKeikoku(nyuryoku, taio),
        };
    }

    /// <summary>
    /// 動荷重の行に値（設定値か計量値）があれば true。表面水率だけでは値があるとしない（設計書の「値（設定値か計量値）」）
    /// </summary>
    private static bool HasAtai(DokajuJoho d)
    {
        return d.SetteiChi != null || d.KeiryoChi != null;
    }

    /// <summary>
    /// 動荷重に値があるのに帳票に出さないビンの警告。区分の列に入りきらないビンと、計量ビンマスタで未使用のビン。
    /// どちらも計・〔A〕〔B〕・判定に入らないので、プレビューを開くときに知らせる
    /// </summary>
    private static List<string> MakeKeikoku(TanniryoNyuryoku nyuryoku, BinRetsuTaio taio)
    {
        var list = taio.AfureBinNo.Select(n => AfureKeikoku(nyuryoku.Bins, n)).ToList();
        var mishiyo = nyuryoku.Bins.Where(b => !b.Shiyo).Select(b => b.BinNo).ToHashSet();
        list.AddRange(nyuryoku.Dokaju.Where(d => mishiyo.Contains(d.BinNo) && HasAtai(d))
            .Select(d => d.BinNo).Distinct().OrderBy(n => n)
            .Select(n => MishiyoKeikoku(nyuryoku.Bins, n)));
        return list;
    }

    /// <summary>計量ビンマスタで未使用のビンの警告</summary>
    private static string MishiyoKeikoku(IReadOnlyList<BinJoho> bins, int binNo)
    {
        string kbnMei = ZairyoKbn.GetMei(bins.First(b => b.BinNo == binNo).ZairyoKbn);
        return "ビン " + binNo.ToString(CultureInfo.InvariantCulture) + (kbnMei.Length > 0 ? "（" + kbnMei + "）" : "")
            + "は計量ビンマスタで未使用のため、帳票に出していません。";
    }

    /// <summary>区分の列に入りきらなかったビンの警告</summary>
    private static string AfureKeikoku(IReadOnlyList<BinJoho> bins, int binNo)
    {
        int kbn = bins.First(b => b.BinNo == binNo).ZairyoKbn;
        string kbnMei = ZairyoKbn.GetMei(kbn);
        return "ビン " + binNo.ToString(CultureInfo.InvariantCulture) + "（" + kbnMei + "）は" + kbnMei + "の列（"
            + GetBinSuMax(kbn).ToString(CultureInfo.InvariantCulture) + "列）に入りきらないため、帳票に出していません。";
    }

    /// <summary>
    /// 15列の列情報を作る。ビンが入らない列（その配合で使わない列）は空欄（未使用）。
    /// 見出しは配合表の列の名前（GetRetsuMei。例: 粗骨材①）で、ビンが入らない列も同じ名前にする。ビンの材料名（実際の材料名）は使わない
    /// </summary>
    private static IReadOnlyList<TanniryoRetsuJoho> MakeRetsu(IReadOnlyList<BinJoho> bins, IReadOnlyDictionary<int, int> binRetsu)
    {
        var binByNo = bins.GroupBy(b => b.BinNo).ToDictionary(g => g.Key, g => g.First());
        var list = new TanniryoRetsuJoho?[RETSU_SU];
        foreach (var (binNo, idx) in binRetsu)
        {
            BinJoho b = binByNo[binNo];
            list[idx] = new TanniryoRetsuJoho(idx, binNo, b.ZairyoKbn, RETSU_MEI[idx], false, b.Shiyo, b.KeiryoKeta, b.TanniKeta);
        }
        for (int idx = 0; idx < RETSU_SU; idx++)
        {
            list[idx] ??= new TanniryoRetsuJoho(idx, null, 0, RETSU_MEI[idx], false, false, DEFAULT_KEIRYO_KETA, DEFAULT_TANNI_KETA);
        }
        list[RETSU_SAIKOTSUZAI_KEI] = MakeKeiRetsu(RETSU_SAIKOTSUZAI_KEI, KBN_SAIKOTSUZAI, RETSU_MEI[RETSU_SAIKOTSUZAI_KEI], list);
        list[RETSU_SOKOTSUZAI_KEI] = MakeKeiRetsu(RETSU_SOKOTSUZAI_KEI, KBN_SOKOTSUZAI, RETSU_MEI[RETSU_SOKOTSUZAI_KEI], list);
        return list.Select(r => r!).ToList();
    }

    /// <summary>計の列の情報を作る。桁はその区分の最初の使用中ビンに合わせる</summary>
    private static TanniryoRetsuJoho MakeKeiRetsu(int idx, int kbn, string midashi, TanniryoRetsuJoho?[] list)
    {
        TanniryoRetsuJoho? first = list.FirstOrDefault(r => r != null && !r.IsKei && r.Shiyo && r.ZairyoKbn == kbn);
        bool shiyo = first != null;
        return new TanniryoRetsuJoho(idx, null, kbn, midashi, true, shiyo,
            first?.KeiryoKeta ?? DEFAULT_KEIRYO_KETA, first?.TanniKeta ?? DEFAULT_TANNI_KETA);
    }

    /// <summary>バッチごとの行を作る（未使用のビンは空欄）</summary>
    private static IReadOnlyList<TanniryoBatchGyo> MakeBatchGyo(
        IReadOnlyList<DokajuJoho> zenbu, List<DokajuJoho> shiyoBun, List<int> batchNos,
        IReadOnlyDictionary<int, int> binRetsu, Func<DokajuJoho, decimal?> selector)
    {
        var gyo = new List<TanniryoBatchGyo>();
        foreach (int batchNo in batchNos)
        {
            decimal? neriRyo = zenbu.Where(d => d.BatchNo == batchNo).Select(d => d.NeriRyo).FirstOrDefault(n => n != null);
            var atai = new decimal?[RETSU_SU];
            foreach (DokajuJoho d in shiyoBun.Where(d => d.BatchNo == batchNo))
            {
                atai[binRetsu[d.BinNo]] = selector(d);
            }
            gyo.Add(new TanniryoBatchGyo(batchNo, neriRyo, atai));
        }
        return gyo;
    }

    /// <summary>バッチの値を列ごとに合計する。どのバッチにも値がない列は null</summary>
    private static decimal?[] Goukei(IReadOnlyList<TanniryoBatchGyo> batchGyo)
    {
        var kei = new decimal?[RETSU_SU];
        for (int i = 0; i < RETSU_SU; i++)
        {
            var values = batchGyo.Select(g => g.Atai[i]).Where(v => v != null).ToList();
            kei[i] = values.Count == 0 ? null : values.Sum();
        }
        return kei;
    }

    /// <summary>単位量を出すときの割る数（製造量×容積割増）。計算できないときは null</summary>
    private static decimal? Warukazu(TanniryoHeader header)
    {
        if (header.SeizoRyo is not decimal seizo || seizo <= 0m)
        {
            return null;
        }
        if (header.YosekiWarimashi is not decimal warimashi || warimashi <= 0m)
        {
            return null;
        }
        return seizo * warimashi;
    }

    /// <summary>
    /// 単位量〔A〕〔B〕＝ 丸め（合計 ÷ 製造量 ÷ 容積割増、TANNI_KETA）。
    /// 計の列は丸めた後の各骨材の値の合計
    /// </summary>
    private static decimal?[] TanniRyo(IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] goukei, decimal? warukazu)
    {
        var tanni = new decimal?[RETSU_SU];
        foreach (TanniryoRetsuJoho r in retsu.Where(r => !r.IsKei && r.Shiyo))
        {
            if (goukei[r.Index] is decimal kei && warukazu is decimal waru)
            {
                tanni[r.Index] = Marume.Round(kei / waru, r.TanniKeta);
            }
        }
        tanni[RETSU_SAIKOTSUZAI_KEI] = KubunGoukei(retsu, tanni, KBN_SAIKOTSUZAI);
        tanni[RETSU_SOKOTSUZAI_KEI] = KubunGoukei(retsu, tanni, KBN_SOKOTSUZAI);
        return tanni;
    }

    /// <summary>材料区分の個別の列の合計。値が1つもなければ null</summary>
    private static decimal? KubunGoukei(IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] values, int kbn)
    {
        var list = retsu
            .Where(r => !r.IsKei && r.Shiyo && r.ZairyoKbn == kbn && values[r.Index] != null)
            .Select(r => values[r.Index]!.Value)
            .ToList();
        return list.Count == 0 ? null : list.Sum();
    }

    /// <summary>表面水率の平均 ＝ 丸め（バッチの表面水率の平均、小数1桁）</summary>
    private static decimal?[] HyomensuiHeikin(IReadOnlyList<TanniryoBatchGyo> hyomensui)
    {
        var heikin = new decimal?[RETSU_SU];
        for (int i = 0; i < RETSU_SU; i++)
        {
            var values = hyomensui.Select(g => g.Atai[i]).Where(v => v != null).Select(v => v!.Value).ToList();
            if (values.Count > 0)
            {
                heikin[i] = Marume.Round(values.Sum() / values.Count, HYOMENSUI_KETA);
            }
        }
        return heikin;
    }

    /// <summary>差を計算する列なら true（セメント、混和材、水、混和剤の個別列と、細骨材計・粗骨材計）</summary>
    private static bool IsSaKeisanRetsu(TanniryoRetsuJoho r)
    {
        if (r.IsKei)
        {
            return true;
        }
        return r.ZairyoKbn == KBN_CEMENT || r.ZairyoKbn == KBN_KONWAZAI
            || r.ZairyoKbn == KBN_MIZU || r.ZairyoKbn == KBN_KONWAZAI_EKI;
    }

    /// <summary>
    /// 許容差: 差（%）＝ 丸め（（B − A）÷ A × 100、GOSA_INJI_KETA）。丸めた後の A と B を使う。
    /// 合否は丸めた後の差で判定し、−基準 ≦ 差 ≦ ＋基準 なら合格
    /// </summary>
    private static (decimal?[] Sa, decimal?[] Kijun, bool?[] Gohi) Kyoyosa(
        IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] tanniA, decimal?[] tanniB,
        IReadOnlyDictionary<int, decimal> hanteiKijun, int gosaInjiKeta)
    {
        var sa = new decimal?[RETSU_SU];
        var kijun = new decimal?[RETSU_SU];
        var gohi = new bool?[RETSU_SU];
        foreach (TanniryoRetsuJoho r in retsu.Where(r => r.Shiyo && IsSaKeisanRetsu(r)))
        {
            // A が空欄または 0、B が空欄のときは計算しない
            if (tanniA[r.Index] is not decimal a || a == 0m || tanniB[r.Index] is not decimal b)
            {
                continue;
            }
            decimal s = ZeroSeiki(Marume.Round((b - a) / a * 100m, gosaInjiKeta));
            sa[r.Index] = s;
            if (hanteiKijun.TryGetValue(r.ZairyoKbn, out decimal k))
            {
                kijun[r.Index] = k;
                gohi[r.Index] = -k <= s && s <= k;
            }
        }
        return (sa, kijun, gohi);
    }

    /// <summary>
    /// 骨材の表面水戻し量 ＝ −丸め（A − A ÷（1 ＋ 表面水率の平均 ÷ 100）、TANNI_KETA）。個別の骨材の列だけ。
    /// 水の列は、丸めた後の各骨材の戻し量の合計の符号を逆にした値
    /// </summary>
    private static decimal?[] ModoshiRyo(IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] tanniA, decimal?[] heikin)
    {
        var modoshi = new decimal?[RETSU_SU];
        foreach (TanniryoRetsuJoho r in retsu.Where(r => !r.IsKei && r.Shiyo && IsKotsuzai(r.ZairyoKbn)))
        {
            if (tanniA[r.Index] is decimal a && heikin[r.Index] is decimal ritsu)
            {
                modoshi[r.Index] = ZeroSeiki(-Marume.Round(a - a / (1m + ritsu / 100m), r.TanniKeta));
            }
        }

        var kotsuzai = modoshi.Where(v => v != null).Select(v => v!.Value).ToList();
        TanniryoRetsuJoho? mizu = retsu.FirstOrDefault(r => !r.IsKei && r.Shiyo && r.ZairyoKbn == KBN_MIZU);
        if (mizu != null && kotsuzai.Count > 0)
        {
            modoshi[mizu.Index] = ZeroSeiki(-kotsuzai.Sum());
        }
        return modoshi;
    }

    /// <summary>
    /// 表面水戻し後 ＝ 丸め（B ＋ 戻し量、TANNI_KETA）。戻し量がない列は B のまま。計の列は空欄
    /// </summary>
    private static decimal?[] ModoshiGo(IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] tanniB, decimal?[] modoshiRyo)
    {
        var go = new decimal?[RETSU_SU];
        foreach (TanniryoRetsuJoho r in retsu.Where(r => !r.IsKei && r.Shiyo))
        {
            if (tanniB[r.Index] is not decimal b)
            {
                continue;
            }
            go[r.Index] = modoshiRyo[r.Index] is decimal m ? Marume.Round(b + m, r.TanniKeta) : b;
        }
        return go;
    }

    /// <summary>配合計画値と混合比率（全部の材料。配合情報で入力した比率）を列に並べる</summary>
    private static (decimal?[] KongoHiritsu, decimal?[] HaigoKeikaku) HaigoTanni(
        IReadOnlyList<TanniryoRetsuJoho> retsu, IReadOnlyDictionary<int, int> binRetsu, IReadOnlyList<HaigoTanniJoho> haigoTanni)
    {
        var hiritsu = new decimal?[RETSU_SU];
        var keikaku = new decimal?[RETSU_SU];
        foreach (HaigoTanniJoho h in haigoTanni)
        {
            if (!binRetsu.TryGetValue(h.BinNo, out int idx) || !retsu[idx].Shiyo)
            {
                continue;
            }
            hiritsu[idx] = h.KongoHiritsu;
            keikaku[idx] = h.TanniRyo;
        }
        return (hiritsu, keikaku);
    }

    /// <summary>-0 を 0 にそろえる（「-0%」と表示しないため）</summary>
    private static decimal ZeroSeiki(decimal value)
    {
        return value == 0m ? 0m : value;
    }

    // ============================================================
    // 印字用の文字列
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
        return ZeroSeiki(v).ToString("F" + keta.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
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

    /// <summary>
    /// TanniryoKekka.ToInjiGyo の本体。帳票の上から順の印字行を作る
    /// </summary>
    internal static IReadOnlyList<TanniryoInjiGyo> MakeInjiGyo(TanniryoKekka k)
    {
        var keiryoKeta = k.Retsu.Select(r => r.KeiryoKeta).ToArray();
        var tanniKeta = k.Retsu.Select(r => r.TanniKeta).ToArray();
        var gyo = new List<TanniryoInjiGyo>();

        gyo.Add(Gyo(TanniryoGyoShubetsu.KongoHiritsu, "混合比率", "", k.KongoHiritsu.Select(FormatNormal)));
        gyo.Add(Gyo(TanniryoGyoShubetsu.HaigoKeikakuChi, "配合計画値（単位量）", "", Suchi(k.HaigoKeikakuChi, keiryoKeta)));

        // 「nバッチ目」はバッチ数（T_DOKAJU.BATCH_NO。その伝票の中の番号）の値をそのまま出す。当日累計バッチ数は帳票には出さない
        foreach (TanniryoBatchGyo b in BatchJun(k.HyomensuiRitsu))
        {
            gyo.Add(Gyo(TanniryoGyoShubetsu.HyomensuiRitsu, "骨材の表面水率", BatchMidashi(b.BatchNo),
                b.Atai.Select(v => FormatSuchi(v, HYOMENSUI_KETA)), b.BatchNo));
        }
        gyo.Add(Gyo(TanniryoGyoShubetsu.HyomensuiRitsuHeikin, "骨材の表面水率", "平均値",
            k.HyomensuiRitsuHeikin.Select(v => FormatSuchi(v, HYOMENSUI_KETA))));

        foreach (TanniryoBatchGyo b in BatchJun(k.SetteiChi))
        {
            string neri = b.NeriRyo is decimal n ? " 練量 " + FormatSuchi(n, 2) : "";
            gyo.Add(Gyo(TanniryoGyoShubetsu.SetteiChi, "設定値", BatchMidashi(b.BatchNo) + neri, Suchi(b.Atai, keiryoKeta), b.BatchNo));
        }
        gyo.Add(Gyo(TanniryoGyoShubetsu.SetteiKei, "設定計", "", Suchi(k.SetteiKei, keiryoKeta)));
        gyo.Add(Gyo(TanniryoGyoShubetsu.TanniA, "設定値の単位量〔A〕", "", Suchi(k.TanniA, tanniKeta)));

        foreach (TanniryoBatchGyo b in BatchJun(k.KeiryoChi))
        {
            gyo.Add(Gyo(TanniryoGyoShubetsu.KeiryoChi, "計量値", BatchMidashi(b.BatchNo), Suchi(b.Atai, keiryoKeta), b.BatchNo));
        }
        gyo.Add(Gyo(TanniryoGyoShubetsu.KeiryoKei, "計量値計", "", Suchi(k.KeiryoKei, keiryoKeta)));
        gyo.Add(Gyo(TanniryoGyoShubetsu.TanniB, "運搬車1台分平均単位量〔B〕", "", Suchi(k.TanniB, tanniKeta)));

        const string KYOYOSA = "許容差 (B-A)÷A×100";
        gyo.Add(Gyo(TanniryoGyoShubetsu.Sa, KYOYOSA, "差", k.Sa.Select(v => FormatSa(v, k.GosaInjiKeta))));
        gyo.Add(Gyo(TanniryoGyoShubetsu.HanteiKijun, KYOYOSA, "合否判定基準", k.HanteiKijun.Select(FormatKijun)));
        gyo.Add(Gyo(TanniryoGyoShubetsu.Hantei, KYOYOSA, "合否の判定", k.Gohi.Select(FormatGohi)));

        gyo.Add(Gyo(TanniryoGyoShubetsu.ModoshiRyo, "骨材の表面水戻し量", "", Suchi(k.ModoshiRyo, tanniKeta)));
        gyo.Add(Gyo(TanniryoGyoShubetsu.ModoshiGo, "骨材の表面水戻し後", "", Suchi(k.ModoshiGo, tanniKeta)));
        gyo.Add(Gyo(TanniryoGyoShubetsu.GyakusanGo, "逆算後運搬車1台当り単位量", "", Suchi(k.GyakusanGo, tanniKeta)));
        return gyo;
    }

    /// <summary>「nバッチ目」の見出し（batchNo はバッチ数。その伝票の中の番号）</summary>
    private static string BatchMidashi(int batchNo)
    {
        return batchNo.ToString(CultureInfo.InvariantCulture) + "バッチ目";
    }

    /// <summary>バッチごとの行を、バッチ数の小さい順に返す</summary>
    private static IEnumerable<TanniryoBatchGyo> BatchJun(IReadOnlyList<TanniryoBatchGyo> batchGyo)
    {
        return batchGyo.OrderBy(b => b.BatchNo);
    }

    private static IEnumerable<string?> Suchi(IReadOnlyList<decimal?> values, int[] keta)
    {
        return values.Select((v, i) => FormatSuchi(v, keta[i]));
    }

    private static TanniryoInjiGyo Gyo(TanniryoGyoShubetsu shubetsu, string dai, string sho, IEnumerable<string?> atai, int? batchNo = null)
    {
        return new TanniryoInjiGyo(shubetsu, dai, sho, batchNo, atai.ToList());
    }
}
