using System.Data;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// データベース（SQLite）へのアクセス。画面から直接呼ぶ。
/// SQL の値は必ずパラメータ（DbAccess.P）で渡すこと。文字列連結で値を埋め込まない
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
    /// decimal は REAL 列に入るよう double に変換する。
    /// 例: DbAccess.P("@KEIYAKU_CD", txtKeiyakuCd.Text)
    /// </summary>
    /// <param name="name">パラメータ名（@ 付き）</param>
    /// <param name="value">値（null 可）</param>
    public static SqliteParameter P(string name, object? value)
    {
        object dbValue = value switch
        {
            null => DBNull.Value,
            decimal d => (double)d,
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
    /// 既存の接続・トランザクションで SELECT を実行して DataTable で返す
    /// </summary>
    public static DataTable Query(SqliteConnection cn, SqliteTransaction? tran, string sql, params SqliteParameter[] prms)
    {
        using var cmd = CreateCommand(cn, tran, sql, prms);
        using var reader = cmd.ExecuteReader();
        var dt = new DataTable();
        dt.Load(reader);
        return dt;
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
        return Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "";
    }

    /// <summary>DataRow の列を decimal? で返す（NULL は null）</summary>
    public static decimal? ToDecimal(object? value)
    {
        if (value == null || value == DBNull.Value)
        {
            return null;
        }
        return Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>DataRow の列を int? で返す（NULL は null）</summary>
    public static int? ToInt(object? value)
    {
        if (value == null || value == DBNull.Value)
        {
            return null;
        }
        return Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
