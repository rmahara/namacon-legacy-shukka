using System.Data;
using System.Globalization;
using LegacyShukka.Common;

namespace LegacyShukka.Report;

/// <summary>
/// 単位量計量印字記録の計算。
/// ・Yomikomi: DB から1出荷分の入力（TanniryoNyuryoku）を読み込む
/// ・Keisan: 入力から帳票の値（TanniryoKekka）を計算する（DB を使わない）。順算・逆算は TanniryoCalc.Junsan.cs
/// ・Sakusei: Yomikomi と Keisan をまとめて行う
/// ・印字用の文字列にするのは TanniryoCalc.Inji.cs
/// 計算の中の列は15列（材料13列＋細骨材計＋粗骨材計）で、並びは配合表の順の
/// セメント、混和材①②、水、細骨材①②③、細骨材計、粗骨材①②③、粗骨材計、混和剤①②③。
/// どの列に入るかは M_BIN の材料区分で決め、区分の中は配合ごとに、使うビンをビン番号の小さい順に①②③へ詰める
/// （GetBinRetsu。ビン番号は貯蔵ビンの並びで、配合表の順とは別）。
/// 帳票に出すのは使っている材料の列だけ（TanniryoKekka.HyojiRetsu）で、計の列は骨材の〔A〕〔B〕・判定を区分ごとに結合して出すのに使う
/// </summary>
public static partial class TanniryoCalc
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

    /// <summary>表面水率の小数桁</summary>
    private const int HYOMENSUI_KETA = 1;

    /// <summary>計の列の桁が決められないときの既定値</summary>
    private const int DEFAULT_KEIRYO_KETA = 0;

    /// <summary>
    /// 単位量（〔A〕〔B〕・設定値単位量）を計量値の小数桁（KEIRYO_KETA）より何桁多く出すか。
    /// 計量値の桁で丸めると丸めの誤差が大きくなるため、1桁多く丸める
    /// </summary>
    internal const int TANNI_KETA_TSUIKA = 1;

    /// <summary>
    /// 材料区分ごとの帳票の列の位置（0 始まり、①②③の順）。列の数がその区分のビンの数の上限
    /// </summary>
    private static readonly IReadOnlyDictionary<int, int[]> KBN_RETSU = new Dictionary<int, int[]>
    {
        [ZairyoKbn.CEMENT] = new[] { 0 },
        [ZairyoKbn.KONWAZAI] = new[] { 1, 2 },
        [ZairyoKbn.MIZU] = new[] { 3 },
        [ZairyoKbn.SAIKOTSUZAI] = new[] { 4, 5, 6 },
        [ZairyoKbn.SOKOTSUZAI] = new[] { 8, 9, 10 },
        [ZairyoKbn.KONWAZAI_EKI] = new[] { 12, 13, 14 },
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
        mei[RETSU_SAIKOTSUZAI_KEI] = ZairyoKbn.GetMei(ZairyoKbn.SAIKOTSUZAI) + "計";
        mei[RETSU_SOKOTSUZAI_KEI] = ZairyoKbn.GetMei(ZairyoKbn.SOKOTSUZAI) + "計";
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

    // ============================================================
    // DB からの読み込み
    // ============================================================

    /// <summary>
    /// 帳票に出す伝票の一覧を、出荷日・出荷No・枝番・累計台数の順で返す。
    /// 出荷No の条件は伝票のキーの文字（出荷No-枝番-累計台数。累計台数は伝票No）の先頭で比べる（「002」なら 002-xx-xx、「002-01」なら 002-01-xx が当たる）
    /// </summary>
    /// <param name="shukkaBiFrom">出荷日（開始）yyyy-MM-dd</param>
    /// <param name="shukkaBiTo">出荷日（終了）yyyy-MM-dd</param>
    /// <param name="shukkaNoFrom">出荷No（開始。001、001-01、001-01-02 の形）。null・空文字なら条件にしない</param>
    /// <param name="shukkaNoTo">出荷No（終了。同じ形）。null・空文字なら条件にしない</param>
    public static IReadOnlyList<DenpyoKey> GetDenpyoList(string shukkaBiFrom, string shukkaBiTo, string? shukkaNoFrom, string? shukkaNoTo)
    {
        DataTable dt = DbAccess.Query(
            "SELECT SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU FROM (" +
            "  SELECT J.SHUKKA_BI, J.SHUKKA_NO, J.EDABAN, J.RUIKEI_DAISU, " + DenpyoKey.BangouSql("J") + " AS DENPYO_KEY " +
            "  FROM T_JISSEKI J WHERE J.SHUKKA_BI BETWEEN @BI_FROM AND @BI_TO) " +
            "WHERE (@NO_FROM IS NULL OR substr(DENPYO_KEY, 1, length(@NO_FROM)) >= @NO_FROM) " +
            "AND (@NO_TO IS NULL OR substr(DENPYO_KEY, 1, length(@NO_TO)) <= @NO_TO) " +
            "ORDER BY SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU",
            DbAccess.P("@BI_FROM", shukkaBiFrom),
            DbAccess.P("@BI_TO", shukkaBiTo),
            DbAccess.P("@NO_FROM", string.IsNullOrWhiteSpace(shukkaNoFrom) ? null : shukkaNoFrom.Trim()),
            DbAccess.P("@NO_TO", string.IsNullOrWhiteSpace(shukkaNoTo) ? null : shukkaNoTo.Trim()));
        return dt.Rows.Cast<DataRow>()
            .Select(r => new DenpyoKey(DbAccess.ToStr(r["SHUKKA_BI"]), DbAccess.ToInt(r["SHUKKA_NO"]) ?? 0,
                DbAccess.ToInt(r["EDABAN"]) ?? 0, DbAccess.ToInt(r["RUIKEI_DAISU"]) ?? 0))
            .ToList();
    }

    /// <summary>
    /// 帳票に出す伝票の一覧（日付を DateTime で渡す版）
    /// </summary>
    public static IReadOnlyList<DenpyoKey> GetDenpyoList(DateTime shukkaBiFrom, DateTime shukkaBiTo, string? shukkaNoFrom, string? shukkaNoTo)
    {
        return GetDenpyoList(
            shukkaBiFrom.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            shukkaBiTo.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            shukkaNoFrom,
            shukkaNoTo);
    }

    /// <summary>
    /// 1伝票分を DB から読み込んで計算する（Yomikomi → Keisan）
    /// </summary>
    /// <param name="key">伝票のキー</param>
    /// <exception cref="InvalidOperationException">伝票が T_JISSEKI にない</exception>
    public static TanniryoKekka Sakusei(DenpyoKey key)
    {
        return Keisan(Yomikomi(key));
    }

    /// <summary>
    /// 1伝票分の計算の入力を DB から読み込む。
    /// 出荷指示配合値は親の予定（T_YOTEI_SHIJI）から、合否判定基準と差の桁は M_SETTEI から読む
    /// </summary>
    /// <param name="key">伝票のキー</param>
    /// <exception cref="InvalidOperationException">伝票が T_JISSEKI にない</exception>
    public static TanniryoNyuryoku Yomikomi(DenpyoKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        TanniryoHeader header = YomikomiHeader(key);
        IReadOnlyDictionary<int, decimal?> shiji = YomikomiShukkaShiji(key.Yotei);
        return new TanniryoNyuryoku(
            header,
            YomikomiBin(),
            YomikomiHaigoTanni(header.HaigoNo).Select(h => h with { ShijiRyo = shiji.GetValueOrDefault(h.BinNo) }).ToList(),
            YomikomiDokaju(key),
            Settei.GetHanteiKijunAll(),
            Settei.GosaInjiKeta);
    }

    private static TanniryoHeader YomikomiHeader(DenpyoKey key)
    {
        DataTable dt = DbAccess.Query(
            "SELECT J.SHUKKA_BI, K.SEKOSHA_MEI, K.GENBA_MEI, J.HAIGO_NO, H.YOBIKATA, " +
            "       J.SHA_BAN, J.SEIZO_RYO, J.RUIKEI_DAISU, J.HATSU_JIKOKU, H.YOSEKI_WARIMASHI " +
            "FROM T_JISSEKI J " +
            "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
            "LEFT JOIN M_HAIGO H ON H.HAIGO_NO = J.HAIGO_NO " +
            "WHERE " + DenpyoKey.Where("J"),
            key.P());
        if (dt.Rows.Count == 0)
        {
            throw new InvalidOperationException("出荷日 " + key.ShukkaBi + " の" + key.Hyoji + " の出荷実績がありません。");
        }

        DataRow r = dt.Rows[0];
        return new TanniryoHeader(
            DbAccess.ToStr(r["SHUKKA_BI"]),
            key.Yotei.Bangou,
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

    /// <summary>
    /// 出荷予定の出荷指示配合値（T_YOTEI_SHIJI）。ビン番号 → 指示値。行がないビンは配合計画値を使うので返さない
    /// </summary>
    /// <param name="yotei">予定のキー。null なら空</param>
    internal static IReadOnlyDictionary<int, decimal?> YomikomiShukkaShiji(YoteiKey? yotei)
    {
        if (yotei == null)
        {
            return new Dictionary<int, decimal?>();
        }
        DataTable dt = DbAccess.Query(
            "SELECT BIN_NO, SHIJI_RYO FROM T_YOTEI_SHIJI WHERE " + YoteiKey.WHERE + " AND SHIJI_RYO IS NOT NULL",
            yotei.P());
        return dt.Rows.Cast<DataRow>().ToDictionary(r => DbAccess.ToInt(r["BIN_NO"]) ?? 0, r => DbAccess.ToDecimal(r["SHIJI_RYO"]));
    }

    internal static IReadOnlyList<BinJoho> YomikomiBin()
    {
        DataTable dt = DbAccess.Query(
            "SELECT BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, SHIYO_FLG, BIN_KIGO FROM M_BIN ORDER BY BIN_NO");
        return dt.Rows.Cast<DataRow>()
            .Select(r => new BinJoho(
                DbAccess.ToInt(r["BIN_NO"]) ?? 0,
                DbAccess.ToInt(r["ZAIRYO_KBN"]) ?? 0,
                DbAccess.ToStr(r["ZAIRYO_MEI"]),
                DbAccess.ToInt(r["KEIRYO_KETA"]) ?? DEFAULT_KEIRYO_KETA,
                DbAccess.ToInt(r["SHIYO_FLG"]) == 1,
                DbAccess.ToStr(r["BIN_KIGO"])))
            .ToList();
    }

    internal static IReadOnlyList<HaigoTanniJoho> YomikomiHaigoTanni(string haigoNo)
    {
        DataTable dt = DbAccess.Query(
            "SELECT BIN_NO, TANNI_RYO FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO ORDER BY BIN_NO",
            DbAccess.P("@HAIGO_NO", haigoNo));
        return dt.Rows.Cast<DataRow>()
            .Select(r => new HaigoTanniJoho(
                DbAccess.ToInt(r["BIN_NO"]) ?? 0,
                DbAccess.ToDecimal(r["TANNI_RYO"])))
            .ToList();
    }

    private static IReadOnlyList<DokajuJoho> YomikomiDokaju(DenpyoKey key)
    {
        DataTable dt = DbAccess.Query(
            "SELECT BATCH_NO, BIN_NO, NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU, KEIRYO_JIKOKU " +
            "FROM T_DOKAJU WHERE " + DenpyoKey.WHERE + " ORDER BY BATCH_NO, BIN_NO",
            key.P());
        return dt.Rows.Cast<DataRow>()
            .Select(r => new DokajuJoho(
                DbAccess.ToInt(r["BATCH_NO"]) ?? 0,
                DbAccess.ToInt(r["BIN_NO"]) ?? 0,
                DbAccess.ToDecimal(r["NERI_RYO"]),
                DbAccess.ToDecimal(r["SETTEI_CHI"]),
                DbAccess.ToDecimal(r["KEIRYO_CHI"]),
                DbAccess.ToDecimal(r["HYOMENSUI_RITSU"]),
                DbAccess.ToStr(r["KEIRYO_JIKOKU"])))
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
            d => ZairyoKbn.IsKotsuzai(retsu[binRetsu[d.BinNo]].ZairyoKbn) ? d.HyomensuiRitsu : null);
        var settei = MakeBatchGyo(nyuryoku.Dokaju, dokaju, batchNos, binRetsu, d => d.SetteiChi);
        var keiryo = MakeBatchGyo(nyuryoku.Dokaju, dokaju, batchNos, binRetsu, d => d.KeiryoChi);

        decimal?[] setteiKei = Goukei(settei);
        decimal?[] keiryoKei = Goukei(keiryo);
        decimal? warukazu = Warukazu(nyuryoku.Header);
        decimal?[] tanniA = TanniRyo(retsu, setteiKei, warukazu);
        decimal?[] tanniB = TanniRyo(retsu, keiryoKei, warukazu);
        var (sa, kijun, gohi) = Kyoyosa(retsu, tanniA, tanniB, nyuryoku.HanteiKijun, nyuryoku.GosaInjiKeta);

        var (keikaku, shiji) = HaigoTanni(retsu, binRetsu, nyuryoku.HaigoTanni);
        decimal? warimashi = nyuryoku.Header.YosekiWarimashi is decimal w && w > 0m ? w : null;
        JunsanKekka jun = Junsan(retsu, shiji, hyomensui, warimashi);
        GyakusanKekka gyaku = Gyakusan(retsu, keiryo, hyomensui, warimashi);

        return new TanniryoKekka
        {
            Header = nyuryoku.Header,
            Retsu = retsu,
            BatchJikoku = BatchJikoku(nyuryoku.Dokaju, batchNos),
            HaigoKeikakuChi = keikaku,
            ShukkaShijiChi = shiji,
            YosekiHosho = jun.YosekiHosho,
            JunsanMarume = jun.Marume,
            HyomensuiRitsu = hyomensui,
            HyomensuiHoseiChi = jun.HyomensuiHoseiChi,
            HyomensuiHosei = jun.HyomensuiHosei,
            YoryoHenko = jun.YoryoHenko,
            JunsanSetteiChi = jun.SetteiChi,
            SetteiTanni = jun.SetteiTanni,
            SetteiChi = settei,
            TanniA = tanniA,
            KeiryoChi = keiryo,
            KeiryoKei = keiryoKei,
            TanniB = tanniB,
            Sa = sa,
            HanteiKijun = kijun,
            Gohi = gohi,
            GyakuYoryoHenko = gyaku.YoryoHenko,
            GyakuHyomensuiHoseiChi = gyaku.HyomensuiHoseiChi,
            GyakuHyomensuiHosei = gyaku.HyomensuiHosei,
            GyakuMarume = gyaku.Marume,
            GyakuYosekiHosho = gyaku.YosekiHosho,
            GyakuMarume2 = gyaku.Marume2,
            GyakusanHaigoChi = gyaku.HaigoChi,
            GosaInjiKeta = nyuryoku.GosaInjiKeta,
            Keikoku = MakeKeikoku(nyuryoku, taio),
        };
    }

    /// <summary>バッチごとの計量時刻（バッチの中で最初に入っている時刻。ないバッチは空文字）</summary>
    private static List<string> BatchJikoku(IReadOnlyList<DokajuJoho> dokaju, List<int> batchNos)
    {
        return batchNos.Select(n => dokaju.Where(d => d.BatchNo == n)
            .Select(d => d.KeiryoJikoku).FirstOrDefault(j => !string.IsNullOrEmpty(j)) ?? "").ToList();
    }

    /// <summary>
    /// 動荷重の行に値（設定値か計量値）があれば true。表面水率だけでは値があるとしない（設計書の「値（設定値か計量値）」）
    /// </summary>
    private static bool HasAtai(DokajuJoho d)
    {
        return d.SetteiChi != null || d.KeiryoChi != null;
    }

    /// <summary>
    /// 動荷重に値があるのに帳票に出さないビンの警告。区分の列に入りきらないビン、計量ビンマスタで未使用のビン、
    /// 計量ビンマスタにないビン（ビンを消した後に残った動荷重など）。どれも計・〔A〕〔B〕・判定に入らないので、
    /// プレビューを開くときに知らせる（ビンごとに1つ）
    /// </summary>
    private static List<string> MakeKeikoku(TanniryoNyuryoku nyuryoku, BinRetsuTaio taio)
    {
        var list = taio.AfureBinNo.Select(n => AfureKeikoku(nyuryoku.Bins, n)).ToList();
        var mishiyo = nyuryoku.Bins.Where(b => !b.Shiyo).Select(b => b.BinNo).ToHashSet();
        list.AddRange(AtaiBinNo(nyuryoku.Dokaju, mishiyo.Contains).Select(n => MishiyoKeikoku(nyuryoku.Bins, n)));
        var aru = nyuryoku.Bins.Select(b => b.BinNo).ToHashSet();
        list.AddRange(AtaiBinNo(nyuryoku.Dokaju, n => !aru.Contains(n))
            .Select(n => "ビン " + n.ToString(CultureInfo.InvariantCulture) + " は計量ビンマスタにないため、帳票に出していません。"));
        return list;
    }

    /// <summary>動荷重に値がある行のうち、条件に合うビンの番号（重なりなし、小さい順）</summary>
    private static IEnumerable<int> AtaiBinNo(IReadOnlyList<DokajuJoho> dokaju, Func<int, bool> joken)
    {
        return dokaju.Where(d => joken(d.BinNo) && HasAtai(d)).Select(d => d.BinNo).Distinct().OrderBy(n => n);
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
            list[idx] = new TanniryoRetsuJoho(idx, binNo, b.ZairyoKbn, RETSU_MEI[idx], false, b.Shiyo, b.KeiryoKeta, b.BinKigo);
        }
        for (int idx = 0; idx < RETSU_SU; idx++)
        {
            list[idx] ??= new TanniryoRetsuJoho(idx, null, 0, RETSU_MEI[idx], false, false, DEFAULT_KEIRYO_KETA);
        }
        list[RETSU_SAIKOTSUZAI_KEI] = MakeKeiRetsu(RETSU_SAIKOTSUZAI_KEI, ZairyoKbn.SAIKOTSUZAI, RETSU_MEI[RETSU_SAIKOTSUZAI_KEI], list);
        list[RETSU_SOKOTSUZAI_KEI] = MakeKeiRetsu(RETSU_SOKOTSUZAI_KEI, ZairyoKbn.SOKOTSUZAI, RETSU_MEI[RETSU_SOKOTSUZAI_KEI], list);
        return list.Select(r => r!).ToList();
    }

    /// <summary>計の列の情報を作る。桁はその区分の最初の使用中ビンに合わせる</summary>
    private static TanniryoRetsuJoho MakeKeiRetsu(int idx, int kbn, string midashi, TanniryoRetsuJoho?[] list)
    {
        TanniryoRetsuJoho? first = list.FirstOrDefault(r => r != null && !r.IsKei && r.Shiyo && r.ZairyoKbn == kbn);
        bool shiyo = first != null;
        return new TanniryoRetsuJoho(idx, null, kbn, midashi, true, shiyo,
            first?.KeiryoKeta ?? DEFAULT_KEIRYO_KETA);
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
    /// 単位量〔A〕〔B〕＝ 丸め（合計 ÷ 製造量 ÷ 容積割増、KEIRYO_KETA ＋ 1）。
    /// 計の列は丸めた後の各骨材の値の合計
    /// </summary>
    private static decimal?[] TanniRyo(IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] goukei, decimal? warukazu)
    {
        var tanni = new decimal?[RETSU_SU];
        foreach (TanniryoRetsuJoho r in retsu.Where(r => !r.IsKei && r.Shiyo))
        {
            if (goukei[r.Index] is decimal kei && warukazu is decimal waru)
            {
                tanni[r.Index] = Marume.Round(kei / waru, r.KeiryoKeta + TANNI_KETA_TSUIKA);
            }
        }
        tanni[RETSU_SAIKOTSUZAI_KEI] = KubunGoukei(retsu, tanni, ZairyoKbn.SAIKOTSUZAI);
        tanni[RETSU_SOKOTSUZAI_KEI] = KubunGoukei(retsu, tanni, ZairyoKbn.SOKOTSUZAI);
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

    /// <summary>差を計算する列なら true（セメント、混和材、水、混和剤の個別列と、細骨材計・粗骨材計）</summary>
    private static bool IsSaKeisanRetsu(TanniryoRetsuJoho r)
    {
        if (r.IsKei)
        {
            return true;
        }
        return r.ZairyoKbn == ZairyoKbn.CEMENT || r.ZairyoKbn == ZairyoKbn.KONWAZAI
            || r.ZairyoKbn == ZairyoKbn.MIZU || r.ZairyoKbn == ZairyoKbn.KONWAZAI_EKI;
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
    /// 配合計画値と出荷指示配合値を列に並べる。出荷指示配合値は、指示がない（ShijiRyo が null の）ビンは配合計画値
    /// </summary>
    private static (decimal?[] Keikaku, decimal?[] Shiji) HaigoTanni(
        IReadOnlyList<TanniryoRetsuJoho> retsu, IReadOnlyDictionary<int, int> binRetsu, IReadOnlyList<HaigoTanniJoho> haigoTanni)
    {
        var keikaku = new decimal?[RETSU_SU];
        var shiji = new decimal?[RETSU_SU];
        foreach (HaigoTanniJoho h in haigoTanni)
        {
            if (!binRetsu.TryGetValue(h.BinNo, out int idx) || !retsu[idx].Shiyo)
            {
                continue;
            }
            keikaku[idx] = h.TanniRyo;
            shiji[idx] = h.ShijiRyo ?? h.TanniRyo;
        }
        return (keikaku, shiji);
    }

    /// <summary>-0 を 0 にそろえる（「-0%」と表示しないため）</summary>
    private static decimal ZeroSeiki(decimal value)
    {
        return value == 0m ? 0m : value;
    }
}
