using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// DB の初期化。DB ファイルがなければ、テーブルを作ってサンプルデータを入れる（サンプルデータは DbInitSample.cs）
/// </summary>
public static partial class DbInit
{
    /// <summary>
    /// 起動時に呼ぶ。DB ファイルがなければ作る。すでにあれば何もしない（テーブルがなければ作る）
    /// </summary>
    public static void Init()
    {
        bool isNew = !File.Exists(DbAccess.DbPath);
        try
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                CreateTables(cn, tran);
                if (isNew)
                {
                    InsertSampleData(cn, tran);
                }
            });
        }
        catch
        {
            // 作りかけの DB ファイルを残すと、次の起動でサンプルデータが入らないので消す
            if (isNew && File.Exists(DbAccess.DbPath))
            {
                File.Delete(DbAccess.DbPath);
            }
            throw;
        }
    }

    // ============================================================
    // テーブル作成。小数の列は TEXT（decimal を文字で入れる。DbAccess.P）、整数の列（番号・桁・フラグ）は INTEGER
    // ============================================================

    private static readonly string[] CreateSql =
    {
        // 契約マスタ（現場情報）
        @"CREATE TABLE IF NOT EXISTS M_KEIYAKU (
            KEIYAKU_CD   TEXT NOT NULL PRIMARY KEY,
            SEKOSHA_MEI  TEXT,
            GENBA_MEI    TEXT,
            GENBA_JUSHO  TEXT,
            TEL          TEXT,
            BIKO         TEXT
        )",
        // 配合情報
        @"CREATE TABLE IF NOT EXISTS M_HAIGO (
            HAIGO_NO          TEXT NOT NULL PRIMARY KEY,
            YOBIKATA          TEXT,
            YOBI_KYODO        INTEGER,
            SLUMP             INTEGER,
            SAIDAI_SUNPO      INTEGER,
            CEMENT_SHURUI     TEXT,
            YOSEKI_WARIMASHI  TEXT,
            BIKO              TEXT,
            SAIKOTSUZAI_RITSU TEXT
        )",
        // 計量ビンマスタ。ZAIRYO_MEI はそのビンに入れている実際の材料名（「粗骨材①」のような配合表の列の名前は持たない）。
        // 骨材の比率は配合ごとに持つ（M_HAIGO_TANNI.KONGO_HIRITSU）ので、ビンには持たない
        @"CREATE TABLE IF NOT EXISTS M_BIN (
            BIN_NO       INTEGER NOT NULL PRIMARY KEY,
            ZAIRYO_KBN   INTEGER NOT NULL,
            ZAIRYO_MEI   TEXT,
            KEIRYO_KETA  INTEGER NOT NULL DEFAULT 0,
            SHIYO_FLG    INTEGER NOT NULL DEFAULT 1,
            BIN_KIGO     TEXT
        )",
        // 配合表単位量マスタ。HAIGO_RYO は配合情報で入力した単位量、KONGO_HIRITSU は配合ごと・ビンごとに入力した比率（空欄可）、
        // TANNI_RYO は HAIGO_RYO を比率で分けた配合表単位量（帳票・納入書・設定値の計算はこちらを使う）
        @"CREATE TABLE IF NOT EXISTS M_HAIGO_TANNI (
            HAIGO_NO       TEXT NOT NULL,
            BIN_NO         INTEGER NOT NULL,
            HAIGO_RYO      TEXT,
            TANNI_RYO      TEXT,
            KONGO_HIRITSU  TEXT,
            PRIMARY KEY (HAIGO_NO, BIN_NO)
        )",
        // 出荷予定（親）。主キーは 出荷日＋出荷No＋枝番。出荷No は出荷日ごとに 001 から契約ごとに振り、
        // 枝番は同じ出荷日・同じ契約で配合が違う予定を 01、02… で分ける（予定入力で自動で振る。ShukkaKey.cs）
        @"CREATE TABLE IF NOT EXISTS T_YOTEI (
            SHUKKA_BI      TEXT NOT NULL,
            SHUKKA_NO      INTEGER NOT NULL,
            EDABAN         INTEGER NOT NULL,
            KEIYAKU_CD     TEXT,
            HAIGO_NO       TEXT,
            YOTEI_SURYO    TEXT,
            KAISHI_JIKOKU  TEXT,
            BIKO           TEXT,
            PRIMARY KEY (SHUKKA_BI, SHUKKA_NO, EDABAN)
        )",
        // 出荷指示配合値（予定ごと・ビンごと）。行がないビンは配合計画値（M_HAIGO_TANNI.TANNI_RYO）を出荷指示配合値とする。
        // 計量印字記録の順算（容積保証 ＝ 出荷指示配合値 × 容積割増 …）に使う
        @"CREATE TABLE IF NOT EXISTS T_YOTEI_SHIJI (
            SHUKKA_BI  TEXT NOT NULL,
            SHUKKA_NO  INTEGER NOT NULL,
            EDABAN     INTEGER NOT NULL,
            BIN_NO     INTEGER NOT NULL,
            SHIJI_RYO  TEXT,
            PRIMARY KEY (SHUKKA_BI, SHUKKA_NO, EDABAN, BIN_NO)
        )",
        // 出荷実績（伝票。予定の子）。主キーは 予定のキー＋累計台数（その予定の何台目か。画面・帳票の伝票No）。
        // 契約・配合は予定と同じ値を入れる（登録のときに予定から写す）。
        // TOJITSU_RUIKEI_DAISU は当日伝票累計台数（その出荷日の伝票の通し番号。出荷No・枝番をまたいで続く。登録時にその日の最大＋1）
        @"CREATE TABLE IF NOT EXISTS T_JISSEKI (
            SHUKKA_BI     TEXT NOT NULL,
            SHUKKA_NO     INTEGER NOT NULL,
            EDABAN        INTEGER NOT NULL,
            RUIKEI_DAISU  INTEGER NOT NULL,
            KEIYAKU_CD    TEXT,
            HAIGO_NO      TEXT,
            SHA_BAN       TEXT,
            SEIZO_RYO     TEXT,
            HATSU_JIKOKU  TEXT,
            TOJITSU_RUIKEI_DAISU  INTEGER,
            PRIMARY KEY (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU)
        )",
        // 動荷重（表面水含む。伝票の子）。主キーは 伝票のキー＋バッチ数＋ビン番号。
        // BATCH_NO はバッチ数（その伝票の中の番号。2バッチ練りなら 1、2）、
        // RUIKEI_BATCH_NO は当日累計バッチ数（その出荷日の製造順の通し番号。伝票や予定をまたいで続く）。
        // RUIKEI_BATCH_NO、KEIRYO_JIKOKU、NERI_RYO はバッチ単位の値（同じバッチのビンの行にはすべて同じ値を入れる）
        @"CREATE TABLE IF NOT EXISTS T_DOKAJU (
            SHUKKA_BI        TEXT NOT NULL,
            SHUKKA_NO        INTEGER NOT NULL,
            EDABAN           INTEGER NOT NULL,
            RUIKEI_DAISU     INTEGER NOT NULL,
            BATCH_NO         INTEGER NOT NULL,
            BIN_NO           INTEGER NOT NULL,
            RUIKEI_BATCH_NO  INTEGER,
            KEIRYO_JIKOKU    TEXT,
            NERI_RYO         TEXT,
            SETTEI_CHI       TEXT,
            KEIRYO_CHI       TEXT,
            HYOMENSUI_RITSU  TEXT,
            PRIMARY KEY (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, BATCH_NO, BIN_NO)
        )",
        // 設定
        @"CREATE TABLE IF NOT EXISTS M_SETTEI (
            SETTEI_KEY  TEXT NOT NULL PRIMARY KEY,
            SETTEI_CHI  TEXT,
            BIKO        TEXT
        )",
    };

    private static void CreateTables(SqliteConnection cn, SqliteTransaction tran)
    {
        foreach (string sql in CreateSql)
        {
            DbAccess.Execute(cn, tran, sql);
        }
        AddRetsuIfNashi(cn, tran, "T_DOKAJU", "KEIRYO_JIKOKU", "TEXT");
        if (AddRetsuIfNashi(cn, tran, "T_DOKAJU", "RUIKEI_BATCH_NO", "INTEGER"))
        {
            IkoBatchNo(cn, tran);
        }
        AddRetsuIfNashi(cn, tran, "M_HAIGO", "SAIKOTSUZAI_RITSU", "TEXT");
        if (AddRetsuIfNashi(cn, tran, "M_BIN", "BIN_KIGO", "TEXT"))
        {
            IkoBinKigo(cn, tran);
        }
        // ビンの比率（HIRITSU）の列はなくした（比率は配合ごとに KONGO_HIRITSU に持つ）。その列がある前の版の DB は列を残して読まない
        // 使用材料名（SHIYO_ZAIRYO_MEI）の列はなくした。その列がある前の版の DB は列を残して読まない（材料名も書き換えない）
        if (AddRetsuIfNashi(cn, tran, "M_HAIGO_TANNI", "HAIGO_RYO", "TEXT"))
        {
            // 前の版は配合表単位量を直接入力していたので、その値を配合情報の入力値にする
            DbAccess.Execute(cn, tran, "UPDATE M_HAIGO_TANNI SET HAIGO_RYO = TANNI_RYO");
        }
        AddSetteiIfNashi(cn, tran, Settei.KEY_KOJO_MEI, KOJO_MEI_SHOKICHI, "帳票（納入書）の工場名");
        // 列を足す移行の後に、予定番号（YOTEI_NO）・伝票ごとの出荷No（SHUKKA_NO）がキーの前の版のテーブルを、
        // 出荷日＋出荷No＋枝番（＋累計台数）がキーのテーブルに作り直す（DbInitIkoKey.cs）。
        // 小数を TEXT にする移行は今の定義で作り直すので、その前にキーを直しておく
        IkoKey(cn, tran);
        // 列を足す移行の後に、小数の列が REAL の前の版のテーブルを TEXT の列で作り直す（DbInitIko.cs）
        IkoSuchiText(cn, tran);
        // 当日伝票累計台数は、キーの移行・作り直しの後に列を足して振る（作り直したテーブルでは空欄になるため）
        AddRetsuIfNashi(cn, tran, "T_JISSEKI", "TOJITSU_RUIKEI_DAISU", "INTEGER");
        IkoTojitsuRuikeiDaisu(cn, tran);
    }

    /// <summary>
    /// 当日伝票累計台数が空欄の伝票に番号を振る（列がなかった前の版の DB と、列を足す前の版の画面で登録した伝票）。
    /// 出荷日ごとに、その日の最大＋1 から、発時刻・出荷No・枝番・累計台数の順（伝票の一覧と同じ並び）に振る。
    /// 登録した日時は持っていないので、出荷の順を表す発時刻で並べる（前の版の DB は全部空欄なので 1 から振ることになる）。
    /// 振ってある番号は変えない。毎回の起動で動くが、空欄がなければ何も変えない
    /// </summary>
    private static void IkoTojitsuRuikeiDaisu(SqliteConnection cn, SqliteTransaction tran)
    {
        var dt = DbAccess.Query(cn, tran,
            "SELECT SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU FROM T_JISSEKI WHERE TOJITSU_RUIKEI_DAISU IS NULL " +
            "ORDER BY SHUKKA_BI, HATSU_JIKOKU, SHUKKA_NO, EDABAN, RUIKEI_DAISU");
        var saidai = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (System.Data.DataRow r in dt.Rows)
        {
            var key = new DenpyoKey(DbAccess.ToStr(r["SHUKKA_BI"]), DbAccess.ToInt(r["SHUKKA_NO"]) ?? 0,
                DbAccess.ToInt(r["EDABAN"]) ?? 0, DbAccess.ToInt(r["RUIKEI_DAISU"]) ?? 0);
            if (!saidai.TryGetValue(key.ShukkaBi, out int no))
            {
                no = DbAccess.ToInt(DbAccess.Scalar(cn, tran,
                    "SELECT IFNULL(MAX(TOJITSU_RUIKEI_DAISU), 0) FROM T_JISSEKI WHERE SHUKKA_BI = @SHUKKA_BI",
                    DbAccess.P("@SHUKKA_BI", key.ShukkaBi))) ?? 0;
            }
            saidai[key.ShukkaBi] = no + 1;
            DbAccess.Execute(cn, tran, "UPDATE T_JISSEKI SET TOJITSU_RUIKEI_DAISU = @TOJITSU WHERE " + DenpyoKey.WHERE,
                key.P(DbAccess.P("@TOJITSU", no + 1)));
        }
    }

    /// <summary>工場名（KOJO_MEI）の初期値（設計書 7-2）</summary>
    private const string KOJO_MEI_SHOKICHI = "架空工場";

    /// <summary>
    /// 前の版で作った DB ファイルに、後から足した設定がなければ初期値で足す。
    /// すでにある設定（空欄にしてあるものも）は変えない
    /// </summary>
    private static void AddSetteiIfNashi(SqliteConnection cn, SqliteTransaction tran, string key, string shokichi, string biko)
    {
        DbAccess.Execute(cn, tran,
            "INSERT OR IGNORE INTO M_SETTEI (SETTEI_KEY, SETTEI_CHI, BIKO) VALUES (@KEY, @CHI, @BIKO)",
            DbAccess.P("@KEY", key), DbAccess.P("@CHI", shokichi), DbAccess.P("@BIKO", biko));
    }

    /// <summary>
    /// 当日累計バッチ数の列がなかった前の版の DB の移行。前の版の BATCH_NO は1日の通し番号なので、
    /// その値を RUIKEI_BATCH_NO に移し、BATCH_NO は伝票ごとに番号の小さい順で 1、2… と振り直す。
    /// 振り直しの途中で主キー（SHUKKA_NO, BATCH_NO, BIN_NO）がぶつからないように、いったん負の数にしてから振る
    /// </summary>
    private static void IkoBatchNo(SqliteConnection cn, SqliteTransaction tran)
    {
        DbAccess.Execute(cn, tran, "UPDATE T_DOKAJU SET RUIKEI_BATCH_NO = BATCH_NO, BATCH_NO = -BATCH_NO");
        DbAccess.Execute(cn, tran,
            "UPDATE T_DOKAJU SET BATCH_NO = (SELECT COUNT(DISTINCT D2.RUIKEI_BATCH_NO) FROM T_DOKAJU D2 " +
            "WHERE D2.SHUKKA_NO = T_DOKAJU.SHUKKA_NO AND D2.RUIKEI_BATCH_NO <= T_DOKAJU.RUIKEI_BATCH_NO)");
    }

    /// <summary>
    /// ビン記号の列がなかった前の版の DB の移行。材料区分の記号（ZairyoKbn.GetKigo）に、
    /// その区分の中でのビン番号の小さい順の番号を付ける（例: 粗骨材のビン 1、2、3 → G1、G2、G3）
    /// </summary>
    private static void IkoBinKigo(SqliteConnection cn, SqliteTransaction tran)
    {
        var dt = DbAccess.Query(cn, tran, "SELECT BIN_NO, ZAIRYO_KBN FROM M_BIN ORDER BY ZAIRYO_KBN, BIN_NO");
        var junban = new Dictionary<int, int>();
        foreach (System.Data.DataRow r in dt.Rows)
        {
            int kbn = DbAccess.ToInt(r["ZAIRYO_KBN"]) ?? 0;
            junban[kbn] = junban.TryGetValue(kbn, out int n) ? n + 1 : 1;
            DbAccess.Execute(cn, tran, "UPDATE M_BIN SET BIN_KIGO = @KIGO WHERE BIN_NO = @BIN_NO",
                DbAccess.P("@KIGO", ZairyoKbn.GetKigo(kbn) + junban[kbn].ToString(System.Globalization.CultureInfo.InvariantCulture)),
                DbAccess.P("@BIN_NO", r["BIN_NO"]));
        }
    }

    /// <summary>
    /// 前の版で作った DB ファイルに、後から足した列がなければ足す（値は空欄のまま）。足したときは true を返す。
    /// テーブル名・列名・型はこのクラスの中の固定の文字列だけを渡すこと（利用者の入力は渡さない）
    /// </summary>
    private static bool AddRetsuIfNashi(SqliteConnection cn, SqliteTransaction tran, string table, string retsu, string kata)
    {
        object? count = DbAccess.Scalar(cn, tran,
            "SELECT COUNT(*) FROM pragma_table_info(@TABLE) WHERE name = @RETSU",
            DbAccess.P("@TABLE", table), DbAccess.P("@RETSU", retsu));
        if (Convert.ToInt64(count, System.Globalization.CultureInfo.InvariantCulture) > 0)
        {
            return false;
        }
        // ALTER TABLE はテーブル名・列名をパラメータにできない（固定の文字列なので連結してよい）
        DbAccess.Execute(cn, tran, "ALTER TABLE " + table + " ADD COLUMN " + retsu + " " + kata);
        return true;
    }
}
