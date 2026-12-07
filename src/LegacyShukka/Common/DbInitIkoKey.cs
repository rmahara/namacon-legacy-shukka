using System.Data;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// 前の版の DB の移行のうち、出荷予定・出荷実績・動荷重のキーを直すもの（設計書 5）。
/// 前の版は 予定＝予定番号（YOTEI_NO の自動採番）、伝票＝出荷No（SHUKKA_NO の文字。例: 901-02）がキーだった。
/// いまは 予定＝出荷日＋出荷No＋枝番、伝票＝予定のキー＋累計台数、動荷重＝伝票のキー＋バッチ数＋ビン番号。
/// やり方: 前の版のテーブルを「_KYU」を付けた名前に変えて残し（消さない）、今の定義でテーブルを作り直して、
/// 番号を振り直した値を入れる（キーの列を足して書き換えるのではなく、作り直して入れ直す）。
/// 起動時の DbInit.Init のトランザクションの中で動く（途中で失敗したら全部巻き戻る）
/// </summary>
public static partial class DbInit
{
    /// <summary>前の版のテーブルを残すときに名前の後ろに付ける文字</summary>
    internal const string KYU_TABLE_ATO = "_KYU";

    /// <summary>移行で作った予定の備考</summary>
    internal const string IKO_YOTEI_BIKO = "移行で作成";

    /// <summary>
    /// キーを直すテーブル（作り直す順）。出荷指示配合値（T_YOTEI_SHIJI）は前の版になかったテーブルなので
    /// 移すものはない（この版の起動で今の定義で作る）
    /// </summary>
    private static readonly string[] KEY_IKO_TABLE = { "T_YOTEI", "T_JISSEKI", "T_DOKAJU" };

    /// <summary>
    /// 移行で振り直す予定1件分（前の版の予定、または予定のない伝票のために作る予定）と、その伝票
    /// </summary>
    private sealed class IkoYotei
    {
        public long? YoteiNo { get; init; }
        public string ShukkaBi { get; init; } = "";
        public string KeiyakuCd { get; init; } = "";
        public string HaigoNo { get; init; } = "";
        public object? YoteiSuryo { get; init; }
        public string KaishiJikoku { get; init; } = "";
        public string Biko { get; init; } = "";
        public int Junban { get; init; }
        public List<DataRow> Denpyo { get; } = new();
        public YoteiKey? Key { get; set; }

        /// <summary>最初に出た時刻（伝票の発時刻の一番早いもの。伝票がなければ開始時刻。空欄は後ろ）</summary>
        public string HatsuJikoku => Denpyo.Select(r => DbAccess.ToStr(Retsu(r, "HATSU_JIKOKU"))).Where(s => s != "")
            .DefaultIfEmpty(KaishiJikoku == "" ? "99:99" : KaishiJikoku).Min(StringComparer.Ordinal) ?? "";
    }

    /// <summary>
    /// 前の版のキーのテーブルがあれば、そのテーブルを作り直して値を移す。今の版の DB なら何もしない。
    /// この版の起動で今の定義で作ったばかりのテーブル（前の版の DB になかったもの）は作り直さない
    /// </summary>
    private static void IkoKey(SqliteConnection cn, SqliteTransaction tran)
    {
        var kyu = KEY_IKO_TABLE.Where(t => IsKyuKey(cn, tran, t)).ToList();
        if (kyu.Count == 0)
        {
            return;
        }
        foreach (string table in kyu)
        {
            DbAccess.Execute(cn, tran, "DROP TABLE IF EXISTS " + table + KYU_TABLE_ATO);
            DbAccess.Execute(cn, tran, "ALTER TABLE " + table + " RENAME TO " + table + KYU_TABLE_ATO);
            DbAccess.Execute(cn, tran, GetCreateSql(table));
        }

        List<IkoYotei> yotei = YomuIkoYotei(cn, tran, kyu.Contains("T_YOTEI"), kyu.Contains("T_JISSEKI"));
        FuriNaosu(yotei);
        var denpyoMap = InsertIkoYotei(cn, tran, yotei);
        if (kyu.Contains("T_DOKAJU"))
        {
            InsertIkoDokaju(cn, tran, denpyoMap);
        }
    }

    /// <summary>
    /// 前の版のキーのテーブルなら true。予定は予定番号（YOTEI_NO）の列がある、
    /// 伝票・動荷重は枝番（EDABAN）の列がない（テーブル名はこのクラスの固定の文字列）
    /// </summary>
    private static bool IsKyuKey(SqliteConnection cn, SqliteTransaction tran, string table)
    {
        var retsu = GetRetsuKata(cn, tran, table);
        bool has(string name) => retsu.Any(kv => string.Equals(kv.Key, name, StringComparison.OrdinalIgnoreCase));
        if (retsu.Count == 0)
        {
            return false;
        }
        return table == "T_YOTEI" ? has("YOTEI_NO") : !has("EDABAN");
    }

    /// <summary>前の版の行の列の値（その版に列がなければ DBNull）</summary>
    private static object Retsu(DataRow r, string name)
    {
        return r.Table.Columns.Contains(name) ? r[name] : DBNull.Value;
    }

    /// <summary>
    /// 前の版の予定と伝票を読み、伝票をその予定に付ける。同じ出荷日・契約・配合の予定は先に1つにまとめる（MatomeruYotei）。伝票の予定番号の予定が、出荷日・契約・配合とも伝票と同じならその予定、
    /// 違う（または予定なし）なら出荷日・契約・配合が同じ予定、それもなければ予定を作る（伝票は必ず予定の子にする）
    /// </summary>
    private static List<IkoYotei> YomuIkoYotei(SqliteConnection cn, SqliteTransaction tran, bool isYoteiKyu, bool isJissekiKyu)
    {
        var list = new List<IkoYotei>();
        if (isYoteiKyu)
        {
            list = DbAccess.Query(cn, tran, "SELECT * FROM T_YOTEI" + KYU_TABLE_ATO + " ORDER BY YOTEI_NO").Rows.Cast<DataRow>()
                .Select((r, i) => new IkoYotei
                {
                    YoteiNo = Convert.ToInt64(r["YOTEI_NO"], System.Globalization.CultureInfo.InvariantCulture),
                    ShukkaBi = DbAccess.ToStr(Retsu(r, "SHUKKA_BI")), KeiyakuCd = DbAccess.ToStr(Retsu(r, "KEIYAKU_CD")),
                    HaigoNo = DbAccess.ToStr(Retsu(r, "HAIGO_NO")), YoteiSuryo = IkoAtai(Retsu(r, "YOTEI_SURYO"), true),
                    KaishiJikoku = DbAccess.ToStr(Retsu(r, "KAISHI_JIKOKU")), Biko = DbAccess.ToStr(Retsu(r, "BIKO")), Junban = i,
                }).ToList();
            list = MatomeruYotei(list);
        }
        if (!isJissekiKyu)
        {
            return list;
        }

        foreach (DataRow d in DbAccess.Query(cn, tran, "SELECT * FROM T_JISSEKI" + KYU_TABLE_ATO + " ORDER BY SHUKKA_NO").Rows)
        {
            string bi = DbAccess.ToStr(Retsu(d, "SHUKKA_BI"));
            string keiyaku = DbAccess.ToStr(Retsu(d, "KEIYAKU_CD"));
            string haigo = DbAccess.ToStr(Retsu(d, "HAIGO_NO"));
            bool isOnaji(IkoYotei y) => y.ShukkaBi == bi && y.KeiyakuCd == keiyaku && y.HaigoNo == haigo;
            object yoteiRetsu = Retsu(d, "YOTEI_NO");
            long? yoteiNo = yoteiRetsu == DBNull.Value ? null : Convert.ToInt64(yoteiRetsu, System.Globalization.CultureInfo.InvariantCulture);
            IkoYotei? oya = list.FirstOrDefault(y => y.YoteiNo == yoteiNo && yoteiNo != null && isOnaji(y)) ?? list.FirstOrDefault(isOnaji);
            if (oya == null)
            {
                oya = new IkoYotei
                {
                    ShukkaBi = bi, KeiyakuCd = keiyaku, HaigoNo = haigo,
                    KaishiJikoku = DbAccess.ToStr(Retsu(d, "HATSU_JIKOKU")), Biko = IKO_YOTEI_BIKO,
                    Junban = list.Count == 0 ? 0 : list.Max(y => y.Junban) + 1,
                };
                list.Add(oya);
            }
            oya.Denpyo.Add(d);
        }
        return list;
    }

    /// <summary>
    /// 同じ出荷日・契約・配合の前の版の予定を1つにまとめる（今のキーでは同じ出荷日・契約・配合の予定は1つだけのため）。
    /// 予定数量は足し（全部空欄なら空欄）、開始時刻は早い方（空欄は使わない）、備考は空欄と同じものを除いて「、」でつなぐ。
    /// 予定番号と並びは最初の予定（予定番号の小さい方）のものにする
    /// </summary>
    private static List<IkoYotei> MatomeruYotei(List<IkoYotei> yotei)
    {
        return yotei.GroupBy(y => (y.ShukkaBi, y.KeiyakuCd, y.HaigoNo))
            .Select(g => g.Count() == 1 ? g.First() : new IkoYotei
            {
                YoteiNo = g.First().YoteiNo, ShukkaBi = g.Key.ShukkaBi, KeiyakuCd = g.Key.KeiyakuCd, HaigoNo = g.Key.HaigoNo,
                YoteiSuryo = g.Any(y => y.YoteiSuryo != null) ? g.Sum(y => DbAccess.ToDecimal(y.YoteiSuryo) ?? 0m) : null,
                KaishiJikoku = g.Select(y => y.KaishiJikoku).Where(s => s != "").DefaultIfEmpty("").Min(StringComparer.Ordinal) ?? "",
                Biko = string.Join("、", g.Select(y => y.Biko).Where(s => s != "").Distinct(StringComparer.Ordinal)),
                Junban = g.First().Junban,
            }).ToList();
    }

    /// <summary>
    /// 出荷No・枝番を振る。出荷日ごとに、契約を最初に出た順（同じ時刻は前の版の予定番号順）に 001 から、
    /// 同じ契約の予定は最初に出た順に枝番 01 から
    /// </summary>
    private static void FuriNaosu(List<IkoYotei> yotei)
    {
        foreach (var hi in yotei.GroupBy(y => y.ShukkaBi))
        {
            var keiyakuJun = hi.GroupBy(y => y.KeiyakuCd)
                .Select(g => g.OrderBy(y => y.HatsuJikoku, StringComparer.Ordinal).ThenBy(y => y.Junban).ToList())
                .OrderBy(g => g[0].HatsuJikoku, StringComparer.Ordinal).ThenBy(g => g[0].Junban).ToList();
            for (int no = 0; no < keiyakuJun.Count; no++)
            {
                for (int eda = 0; eda < keiyakuJun[no].Count; eda++)
                {
                    keiyakuJun[no][eda].Key = new YoteiKey(hi.Key, no + 1, eda + 1);
                }
            }
        }
    }

    /// <summary>
    /// 予定と伝票を入れる。伝票の累計台数は予定の中で、前の版の累計台数・発時刻・出荷No の順に 1 から振り直す。
    /// 前の版の出荷No → 伝票のキーを返す（動荷重を移すのに使う）
    /// </summary>
    private static Dictionary<string, DenpyoKey> InsertIkoYotei(SqliteConnection cn, SqliteTransaction tran, List<IkoYotei> yotei)
    {
        var map = new Dictionary<string, DenpyoKey>(StringComparer.Ordinal);
        foreach (var y in yotei)
        {
            YoteiKey key = y.Key!;
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_YOTEI (SHUKKA_BI, SHUKKA_NO, EDABAN, KEIYAKU_CD, HAIGO_NO, YOTEI_SURYO, KAISHI_JIKOKU, BIKO) " +
                "VALUES (@SHUKKA_BI, @SHUKKA_NO, @EDABAN, @KEIYAKU_CD, @HAIGO_NO, @YOTEI_SURYO, @KAISHI_JIKOKU, @BIKO)",
                key.P(DbAccess.P("@KEIYAKU_CD", y.KeiyakuCd), DbAccess.P("@HAIGO_NO", y.HaigoNo),
                    DbAccess.P("@YOTEI_SURYO", y.YoteiSuryo), DbAccess.P("@KAISHI_JIKOKU", y.KaishiJikoku), DbAccess.P("@BIKO", y.Biko)));
            var jun = y.Denpyo
                .OrderBy(d => DbAccess.ToInt(Retsu(d, "RUIKEI_DAISU")) ?? int.MaxValue)
                .ThenBy(d => DbAccess.ToStr(Retsu(d, "HATSU_JIKOKU")), StringComparer.Ordinal)
                .ThenBy(d => DbAccess.ToStr(d["SHUKKA_NO"]), StringComparer.Ordinal).ToList();
            for (int i = 0; i < jun.Count; i++)
            {
                var dk = DenpyoKey.Of(key, i + 1);
                DbAccess.Execute(cn, tran,
                    "INSERT INTO T_JISSEKI (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, KEIYAKU_CD, HAIGO_NO, SHA_BAN, SEIZO_RYO, HATSU_JIKOKU) " +
                    "VALUES (@SHUKKA_BI, @SHUKKA_NO, @EDABAN, @RUIKEI_DAISU, @KEIYAKU_CD, @HAIGO_NO, @SHA_BAN, @SEIZO_RYO, @HATSU_JIKOKU)",
                    dk.P(DbAccess.P("@KEIYAKU_CD", y.KeiyakuCd), DbAccess.P("@HAIGO_NO", y.HaigoNo),
                        DbAccess.P("@SHA_BAN", IkoAtai(Retsu(jun[i], "SHA_BAN"), false)),
                        DbAccess.P("@SEIZO_RYO", IkoAtai(Retsu(jun[i], "SEIZO_RYO"), true)),
                        DbAccess.P("@HATSU_JIKOKU", IkoAtai(Retsu(jun[i], "HATSU_JIKOKU"), false))));
                map[DbAccess.ToStr(jun[i]["SHUKKA_NO"])] = dk;
            }
        }
        return map;
    }

    /// <summary>動荷重を入れる。伝票がない（前の版で伝票を消した）バッチは移さない（_KYU のテーブルに残る）</summary>
    private static void InsertIkoDokaju(SqliteConnection cn, SqliteTransaction tran, Dictionary<string, DenpyoKey> denpyoMap)
    {
        DataTable dt = DbAccess.Query(cn, tran,
            "SELECT SHUKKA_NO, BATCH_NO, BIN_NO, RUIKEI_BATCH_NO, KEIRYO_JIKOKU, NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU " +
            "FROM T_DOKAJU" + KYU_TABLE_ATO);
        foreach (DataRow r in dt.Rows)
        {
            if (!denpyoMap.TryGetValue(DbAccess.ToStr(r["SHUKKA_NO"]), out DenpyoKey? dk))
            {
                continue;
            }
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_DOKAJU (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, BATCH_NO, BIN_NO, RUIKEI_BATCH_NO, KEIRYO_JIKOKU, " +
                "NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU) VALUES (@SHUKKA_BI, @SHUKKA_NO, @EDABAN, @RUIKEI_DAISU, @BATCH_NO, " +
                "@BIN_NO, @RUIKEI_BATCH_NO, @KEIRYO_JIKOKU, @NERI_RYO, @SETTEI_CHI, @KEIRYO_CHI, @HYOMENSUI_RITSU)",
                dk.P(DbAccess.P("@BATCH_NO", r["BATCH_NO"]), DbAccess.P("@BIN_NO", r["BIN_NO"]),
                    DbAccess.P("@RUIKEI_BATCH_NO", IkoAtai(r["RUIKEI_BATCH_NO"], false)), DbAccess.P("@KEIRYO_JIKOKU", IkoAtai(r["KEIRYO_JIKOKU"], false)),
                    DbAccess.P("@NERI_RYO", IkoAtai(r["NERI_RYO"], true)), DbAccess.P("@SETTEI_CHI", IkoAtai(r["SETTEI_CHI"], true)),
                    DbAccess.P("@KEIRYO_CHI", IkoAtai(r["KEIRYO_CHI"], true)), DbAccess.P("@HYOMENSUI_RITSU", IkoAtai(r["HYOMENSUI_RITSU"], true))));
        }
    }
}
