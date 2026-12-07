using System.Data;

namespace LegacyShukka.Common;

/// <summary>
/// コンボボックスに出す一覧（コードと名称）。複数の画面で使う
/// </summary>
public static class ComboList
{
    /// <summary>
    /// 契約の一覧。KEIYAKU_CD と HYOJI（"K001　架空中央倉庫新築工事"）。契約コード順
    /// </summary>
    public static DataTable GetKeiyakuList()
    {
        return DbAccess.Query(
            "SELECT KEIYAKU_CD, KEIYAKU_CD || '　' || IFNULL(GENBA_MEI, '') AS HYOJI FROM M_KEIYAKU ORDER BY KEIYAKU_CD");
    }

    /// <summary>
    /// 配合の一覧。HAIGO_NO と HYOJI（"A04163　普通 21-15-20 N"）、YOBIKATA、YOSEKI_WARIMASHI。配合番号順
    /// </summary>
    public static DataTable GetHaigoList()
    {
        return DbAccess.Query(
            "SELECT HAIGO_NO, HAIGO_NO || '　' || IFNULL(YOBIKATA, '') AS HYOJI, YOBIKATA, YOSEKI_WARIMASHI " +
            "FROM M_HAIGO ORDER BY HAIGO_NO");
    }
}
