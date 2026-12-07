using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// DbAccess を使う補助（件数の取得など）
/// </summary>
public static class DbHojo
{
    /// <summary>
    /// SELECT COUNT(*) ～ を実行して件数を返す
    /// </summary>
    /// <param name="sql">SQL（値は @名前 のパラメータで書く）</param>
    /// <param name="prms">パラメータ</param>
    public static long Count(string sql, params SqliteParameter[] prms)
    {
        object? value = DbAccess.Scalar(sql, prms);
        if (value == null || value == DBNull.Value)
        {
            return 0;
        }
        return Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// SELECT COUNT(*) ～ が1件以上か
    /// </summary>
    public static bool Exists(string sql, params SqliteParameter[] prms)
    {
        return Count(sql, prms) > 0;
    }

    /// <summary>
    /// SELECT COUNT(*) ～ が1件以上か（トランザクションの中で調べる版）
    /// </summary>
    public static bool Exists(SqliteConnection cn, SqliteTransaction tran, string sql, params SqliteParameter[] prms)
    {
        object? value = DbAccess.Scalar(cn, tran, sql, prms);
        if (value == null || value == DBNull.Value)
        {
            return false;
        }
        return Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture) > 0;
    }
}
