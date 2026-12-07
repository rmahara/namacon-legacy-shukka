using System.Data;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// 前の版の DB の移行のうち、小数の列を REAL から TEXT にするもの（設計書 5）。
/// 起動時の DbInit.Init のトランザクションの中で動く（途中で失敗したら全部巻き戻る）。
/// 出荷予定・出荷実績・動荷重のキー（予定番号・伝票ごとの出荷No → 出荷日＋出荷No＋枝番＋累計台数）の移行は DbInitIkoKey.cs。
/// キーの移行は、キーの列を足して書き換えるのではなく、前の版のテーブルを「_KYU」の名前で残して今の定義で作り直し、
/// 番号を振り直した値を入れ直す（このファイルの作り直しより先に動く。作り直したテーブルの小数の列はもう TEXT）
/// </summary>
public static partial class DbInit
{
    /// <summary>
    /// 小数を持つ列（テーブルと列）。TEXT で保存し、C# の decimal で読み書きする。
    /// 作り直す順番もこの並び
    /// </summary>
    internal static readonly (string Table, string[] Retsu)[] SUCHI_RETSU =
    {
        ("M_HAIGO", new[] { "YOSEKI_WARIMASHI", "SAIKOTSUZAI_RITSU" }),
        ("M_HAIGO_TANNI", new[] { "HAIGO_RYO", "TANNI_RYO", "KONGO_HIRITSU" }),
        ("T_YOTEI", new[] { "YOTEI_SURYO" }),
        ("T_JISSEKI", new[] { "SEIZO_RYO" }),
        ("T_DOKAJU", new[] { "NERI_RYO", "SETTEI_CHI", "KEIRYO_CHI", "HYOMENSUI_RITSU" }),
    };

    /// <summary>作り直すときに使う一時のテーブル名の後ろに付ける文字</summary>
    private const string IKO_TABLE_ATO = "_IKO";

    /// <summary>
    /// 小数の列に TEXT でない列（前の版の REAL）があるテーブルを、今の定義（CreateSql）で作り直す。
    /// 新しいテーブルを作り、値は C# で decimal に読んで文字にしてから入れ直し（REAL の 3.3 は "3.3"）、
    /// 古いテーブルを消して名前を変える。全部 TEXT なら何もしない（2回目の起動）
    /// </summary>
    private static void IkoSuchiText(SqliteConnection cn, SqliteTransaction tran)
    {
        foreach (var (table, retsu) in SUCHI_RETSU)
        {
            if (HasTextIgaiRetsu(cn, tran, table, retsu))
            {
                TsukuriNaosu(cn, tran, table, retsu);
            }
        }
        KongoHiritsuZeroWoKuranNi(cn, tran);
    }

    /// <summary>
    /// 最初の版は比率 0 を登録できたが、いまの入力チェック（0 より大きい）では、その配合を備考だけ直しても登録できない。
    /// 比率 0 は分ける割合として意味がないので空欄にする。TEXT にした後なので '0'・'0.0' も数値で見て同じに扱う。
    /// 毎回の起動で動くが、0 がなければ何も変えない
    /// </summary>
    private static void KongoHiritsuZeroWoKuranNi(SqliteConnection cn, SqliteTransaction tran)
    {
        DbAccess.Execute(cn, tran,
            "UPDATE M_HAIGO_TANNI SET KONGO_HIRITSU = NULL " +
            "WHERE KONGO_HIRITSU IS NOT NULL AND TRIM(KONGO_HIRITSU) <> '' AND CAST(KONGO_HIRITSU AS NUMERIC) = 0");
    }

    /// <summary>テーブルの小数の列に、型が TEXT でない列があれば true</summary>
    private static bool HasTextIgaiRetsu(SqliteConnection cn, SqliteTransaction tran, string table, string[] retsu)
    {
        return GetRetsuKata(cn, tran, table)
            .Any(kv => retsu.Contains(kv.Key) && !string.Equals(kv.Value, "TEXT", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>テーブルの列の名前と型（定義の順）</summary>
    private static List<KeyValuePair<string, string>> GetRetsuKata(SqliteConnection cn, SqliteTransaction tran, string table)
    {
        return DbAccess.Query(cn, tran, "SELECT name, type FROM pragma_table_info(@TABLE) ORDER BY cid", DbAccess.P("@TABLE", table))
            .Rows.Cast<DataRow>()
            .Select(r => new KeyValuePair<string, string>(DbAccess.ToStr(r["name"]), DbAccess.ToStr(r["type"])))
            .ToList();
    }

    /// <summary>
    /// テーブルを今の定義で作り直して値を移す。主キー・NOT NULL・既定値・AUTOINCREMENT は今の定義のまま。
    /// 今の定義にない列が前の版のテーブルにあれば、その列も足して値を残す。
    /// テーブル名・列名はこのクラスの固定の文字列と、DB の定義から読んだ名前だけ（利用者の入力は使わない）
    /// </summary>
    private static void TsukuriNaosu(SqliteConnection cn, SqliteTransaction tran, string table, string[] suchiRetsu)
    {
        string ikoTable = table + IKO_TABLE_ATO;
        DbAccess.Execute(cn, tran, GetCreateSql(table).Replace(
            "CREATE TABLE IF NOT EXISTS " + table + " (", "CREATE TABLE " + ikoTable + " (", StringComparison.Ordinal));

        var furui = GetRetsuKata(cn, tran, table);
        var atarashii = GetRetsuKata(cn, tran, ikoTable).Select(kv => kv.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in furui.Where(kv => !atarashii.Contains(kv.Key)))
        {
            DbAccess.Execute(cn, tran, "ALTER TABLE " + ikoTable + " ADD COLUMN " + kv.Key + " " + kv.Value);
        }

        var retsu = furui.Select(kv => kv.Key).ToList();
        string insertSql = "INSERT INTO " + ikoTable + " (" + string.Join(", ", retsu) + ") VALUES ("
            + string.Join(", ", retsu.Select((_, i) => "@P" + i)) + ")";
        DataTable data = DbAccess.Query(cn, tran, "SELECT " + string.Join(", ", retsu) + " FROM " + table);
        foreach (DataRow r in data.Rows)
        {
            var prms = retsu.Select((mei, i) => DbAccess.P("@P" + i, IkoAtai(r[mei], suchiRetsu.Contains(mei)))).ToArray();
            DbAccess.Execute(cn, tran, insertSql, prms);
        }

        DbAccess.Execute(cn, tran, "DROP TABLE " + table);
        DbAccess.Execute(cn, tran, "ALTER TABLE " + ikoTable + " RENAME TO " + table);
    }

    /// <summary>
    /// 移す値。小数の列と浮動小数点の値は decimal にする（DbAccess.P で文字になる）。ほかはそのまま
    /// </summary>
    private static object? IkoAtai(object value, bool isSuchi)
    {
        if (value == DBNull.Value)
        {
            return null;
        }
        return isSuchi || value is double || value is float ? DbAccess.ToDecimal(value) : value;
    }

    /// <summary>テーブルの今の定義（CreateSql の中の CREATE TABLE 文）</summary>
    private static string GetCreateSql(string table)
    {
        string atama = "CREATE TABLE IF NOT EXISTS " + table + " (";
        return CreateSql.Single(sql => sql.StartsWith(atama, StringComparison.Ordinal));
    }
}
