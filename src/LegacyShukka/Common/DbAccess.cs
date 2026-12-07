using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// データベース（SQLite）へのアクセス。画面から直接呼ぶ。
/// SQL の値は必ずパラメータ（DbAccess.P）で渡すこと。文字列連結で値を埋め込まない。
/// 小数は TEXT の列に文字（例: "3.30"）で保存し、C# の decimal で読み書きする（浮動小数点の誤差を DB に入れない）。
/// SQL の中で小数の列を数値として比べる・並べる・集計するときは CAST(列 AS NUMERIC) にする
/// </summary>
public static class DbAccess
{
    /// <summary>DB ファイル名</summary>
    public const string DB_FILE_NAME = "shukka.db";

    /// <summary>
    /// DB ファイルのパス。既定は exe と同じフォルダの shukka.db。
    /// テストでは一時フォルダのパスに差し替える
    /// </summary>
    public static string DbPath { get; set; } = Path.Combine(AppContext.BaseDirectory, DB_FILE_NAME);

    /// <summary>接続文字列（DbPath から作る）</summary>
    public static string ConnectionString
    {
        get
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = DbPath,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = false,
                ForeignKeys = false,
            };
            return builder.ToString();
        }
    }

    /// <summary>
    /// 開いた接続を返す。呼び出し側で using して閉じること
    /// </summary>
    public static SqliteConnection GetConnection()
    {
        var cn = new SqliteConnection(ConnectionString);
        cn.Open();
        return cn;
    }

    /// <summary>
    /// パラメータを作る。value が null のときは DBNull.Value にする。
    /// decimal は小数桁をそのままにした文字列（InvariantCulture。3.30 は "3.30"）で渡す（小数の列は TEXT）。
    /// double・float は浮動小数点の誤差を DB に入れないよう受け付けない（呼び出し側で decimal にする）。
    /// 例: DbAccess.P("@KEIYAKU_CD", txtKeiyakuCd.Text)
    /// </summary>
    /// <param name="name">パラメータ名（@ 付き）</param>
    /// <param name="value">値（null 可）</param>
    /// <exception cref="ArgumentException">value が double・float のとき</exception>
    public static SqliteParameter P(string name, object? value)
    {
        object dbValue = value switch
        {
            null => DBNull.Value,
            decimal d => d.ToString(CultureInfo.InvariantCulture),
            double or float => throw new ArgumentException(
                name + " に浮動小数点（" + value.GetType().Name + "）は渡せません。decimal にしてください。", nameof(value)),
            _ => value,
        };
        return new SqliteParameter(name, dbValue);
    }

    /// <summary>
    /// SELECT を実行して DataTable で返す
    /// </summary>
    /// <param name="sql">SQL（値は @名前 のパラメータで書く）</param>
    /// <param name="prms">パラメータ</param>
    public static DataTable Query(string sql, params SqliteParameter[] prms)
    {
        using var cn = GetConnection();
        return Query(cn, null, sql, prms);
    }

    /// <summary>
    /// 既存の接続・トランザクションで SELECT を実行して DataTable で返す。
    /// DataTable.Load は使わない。Load はテーブルの主キーの情報から DataTable に主キーを付けるので、
    /// 複合主キー（出荷日＋出荷No＋枝番…）の一部の列だけを SELECT すると、その列の値が同じ行を1行にまとめてしまう。
    /// 列の型は Load と同じく結果の列の情報（GetSchemaTable の DataType）から決め、主キーや制約は付けない
    /// </summary>
    public static DataTable Query(SqliteConnection cn, SqliteTransaction? tran, string sql, params SqliteParameter[] prms)
    {
        using var cmd = CreateCommand(cn, tran, sql, prms);
        using var reader = cmd.ExecuteReader();
        var dt = new DataTable();
        DataTable? schema = reader.GetSchemaTable();
        for (int i = 0; i < reader.FieldCount; i++)
        {
            Type kata = schema?.Rows[i]["DataType"] as Type ?? reader.GetFieldType(i);
            dt.Columns.Add(GetRetsuMei(dt, reader.GetName(i)), kata);
        }
        var values = new object[reader.FieldCount];
        dt.BeginLoadData();
        while (reader.Read())
        {
            reader.GetValues(values);
            dt.LoadDataRow(values, true);
        }
        dt.EndLoadData();
        return dt;
    }

    /// <summary>DataTable の列名。同じ名前の列がすでにあれば後ろに番号を付ける（Load と同じ。例: SHUKKA_BI1）</summary>
    private static string GetRetsuMei(DataTable dt, string name)
    {
        string mei = name;
        for (int n = 1; dt.Columns.Contains(mei); n++)
        {
            mei = name + n.ToString(CultureInfo.InvariantCulture);
        }
        return mei;
    }

    /// <summary>
    /// INSERT / UPDATE / DELETE を実行して、影響を受けた行数を返す
    /// </summary>
    /// <param name="sql">SQL（値は @名前 のパラメータで書く）</param>
    /// <param name="prms">パラメータ</param>
    public static int Execute(string sql, params SqliteParameter[] prms)
    {
        using var cn = GetConnection();
        return Execute(cn, null, sql, prms);
    }

    /// <summary>
    /// 既存の接続・トランザクションで INSERT / UPDATE / DELETE を実行する
    /// </summary>
    public static int Execute(SqliteConnection cn, SqliteTransaction? tran, string sql, params SqliteParameter[] prms)
    {
        using var cmd = CreateCommand(cn, tran, sql, prms);
        return cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// 1行1列目の値を返す。行がないときは null、値が NULL のときは DBNull.Value。
    /// COUNT(*) などの整数は long で返る
    /// </summary>
    /// <param name="sql">SQL（値は @名前 のパラメータで書く）</param>
    /// <param name="prms">パラメータ</param>
    public static object? Scalar(string sql, params SqliteParameter[] prms)
    {
        using var cn = GetConnection();
        return Scalar(cn, null, sql, prms);
    }

    /// <summary>
    /// 既存の接続・トランザクションで1行1列目の値を返す
    /// </summary>
    public static object? Scalar(SqliteConnection cn, SqliteTransaction? tran, string sql, params SqliteParameter[] prms)
    {
        using var cmd = CreateCommand(cn, tran, sql, prms);
        return cmd.ExecuteScalar();
    }

    /// <summary>
    /// トランザクションの中で処理を実行する。例外が出たら巻き戻して、例外をそのまま投げ直す。
    /// 例: DbAccess.RunInTransaction((cn, tran) =&gt; { DbAccess.Execute(cn, tran, "DELETE ...", ...); ... });
    /// </summary>
    /// <param name="body">処理（接続とトランザクションを受け取る）</param>
    public static void RunInTransaction(Action<SqliteConnection, SqliteTransaction> body)
    {
        using var cn = GetConnection();
        using var tran = cn.BeginTransaction();
        try
        {
            body(cn, tran);
            tran.Commit();
        }
        catch
        {
            tran.Rollback();
            throw;
        }
    }

    private static SqliteCommand CreateCommand(SqliteConnection cn, SqliteTransaction? tran, string sql, SqliteParameter[] prms)
    {
        var cmd = cn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Transaction = tran;
        foreach (var p in prms)
        {
            cmd.Parameters.Add(p);
        }
        return cmd;
    }

    // ---- DataRow から値を取り出すときの補助 ----

    /// <summary>DataRow の列を文字列で返す（NULL は空文字）</summary>
    public static string ToStr(object? value)
    {
        if (value == null || value == DBNull.Value)
        {
            return "";
        }
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    }

    /// <summary>
    /// DataRow の列を decimal? で返す（NULL と空文字は null）。
    /// TEXT の列の文字（"3.30"）は小数桁も含めてそのまま読む。前の版の DB の REAL・INTEGER の値（double、long）も読める
    /// </summary>
    public static decimal? ToDecimal(object? value)
    {
        if (value == null || value == DBNull.Value)
        {
            return null;
        }
        if (value is string s)
        {
            return s.Trim() == ""
                ? null
                : decimal.Parse(s.Trim(), NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture);
        }
        return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// 一覧（DataGridView）に出す DataTable の小数の列（TEXT から読んだ文字列）を decimal の列にする。
    /// 列の書式（"0.00" など）は文字列には効かないため。列の位置と名前は変えない。渡した dt をそのまま返す
    /// </summary>
    public static DataTable ToSuchiRetsu(DataTable dt, params string[] retsuMei)
    {
        foreach (string mei in retsuMei)
        {
            DataColumn moto = dt.Columns[mei] ?? throw new ArgumentException(mei + " の列がありません。", nameof(retsuMei));
            if (moto.DataType == typeof(decimal))
            {
                continue;
            }
            int ichi = moto.Ordinal;
            var shin = new DataColumn(mei + "_SUCHI", typeof(decimal));
            dt.Columns.Add(shin);
            foreach (DataRow r in dt.Rows)
            {
                r[shin] = (object?)ToDecimal(r[moto]) ?? DBNull.Value;
            }
            dt.Columns.Remove(moto);
            shin.ColumnName = mei;
            shin.SetOrdinal(ichi);
        }
        dt.AcceptChanges();
        return dt;
    }

    /// <summary>DataRow の列を int? で返す（NULL は null）</summary>
    public static int? ToInt(object? value)
    {
        if (value == null || value == DBNull.Value)
        {
            return null;
        }
        return Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }
}
