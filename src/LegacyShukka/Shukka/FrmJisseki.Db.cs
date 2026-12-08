using System.Data;
using LegacyShukka.Common;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 出荷実績（伝票）の DB の処理
    /// </summary>
    public partial class FrmJisseki
    {
        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

        /// <summary>
        /// 予定のコンボボックス用の一覧。出荷日（yyyy-MM-dd）の予定を出荷No・枝番の順に返す。
        /// 値は「出荷No-枝番」（YOTEI_BANGOU）。選んだときに出す契約・配合も持つ
        /// </summary>
        internal static DataTable GetYoteiList(string shukkaBi)
        {
            return DbAccess.Query(
                "SELECT " + YoteiKey.BangouSql("Y") + " AS YOTEI_BANGOU, " +
                YoteiKey.BangouSql("Y") + " || '　' || IFNULL(Y.KEIYAKU_CD, '') || ' ' || IFNULL(K.GENBA_MEI, '') || '　' || IFNULL(Y.HAIGO_NO, '') AS HYOJI, " +
                "Y.KEIYAKU_CD, Y.HAIGO_NO " +
                "FROM T_YOTEI Y LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = Y.KEIYAKU_CD " +
                "WHERE Y.SHUKKA_BI = @SHUKKA_BI " +
                "ORDER BY Y.SHUKKA_NO, Y.EDABAN",
                DbAccess.P("@SHUKKA_BI", shukkaBi));
        }

        /// <summary>
        /// 一覧のデータ。出荷日（yyyy-MM-dd）の伝票を発時刻順（同じ時刻は出荷No・枝番・伝票No の順）に返す。
        /// 出荷No-枝番（YOTEI_BANGOU）、伝票No（DENPYO_NO。累計台数の数字）、当日伝票累計台数、施工者名・現場名を付ける。
        /// DENPYO_KEY はキーの文字（出荷No-枝番-累計台数。行を探すのに使い、一覧には出さない）
        /// </summary>
        internal static DataTable GetIchiran(string shukkaBi)
        {
            // 小数の列（TEXT）は一覧の書式（0.00）が効くよう decimal の列にする
            return DbAccess.ToSuchiRetsu(DbAccess.Query(
                "SELECT " + DenpyoKey.BangouSql("J") + " AS DENPYO_KEY, " + YoteiKey.BangouSql("J") + " AS YOTEI_BANGOU, " +
                "J.RUIKEI_DAISU AS DENPYO_NO, J.SHUKKA_BI, J.SHUKKA_NO, J.EDABAN, J.RUIKEI_DAISU, J.TOJITSU_RUIKEI_DAISU, " +
                "J.KEIYAKU_CD, K.SEKOSHA_MEI, K.GENBA_MEI, J.HAIGO_NO, J.SHA_BAN, J.SEIZO_RYO, J.HATSU_JIKOKU " +
                "FROM T_JISSEKI J LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
                "WHERE J.SHUKKA_BI = @SHUKKA_BI " +
                "ORDER BY J.HATSU_JIKOKU, J.SHUKKA_NO, J.EDABAN, J.RUIKEI_DAISU",
                DbAccess.P("@SHUKKA_BI", shukkaBi)), "SEIZO_RYO");
        }

        /// <summary>実績がある最新の出荷日（yyyy-MM-dd）。実績がなければ空文字。動荷重の画面でも使う</summary>
        internal static string GetSaishinShukkaBi()
        {
            return DbAccess.ToStr(DbAccess.Scalar("SELECT MAX(SHUKKA_BI) FROM T_JISSEKI"));
        }

        /// <summary>予定の次の累計台数（その予定の伝票の最大＋1。伝票がなければ 1）</summary>
        internal static int GetNextRuikeiDaisu(YoteiKey yotei)
        {
            return DbAccess.ToInt(DbAccess.Scalar(SQL_NEXT_DAISU, yotei.P())) ?? 1;
        }

        /// <summary>予定の次の累計台数を読む SQL</summary>
        private const string SQL_NEXT_DAISU = "SELECT IFNULL(MAX(RUIKEI_DAISU), 0) + 1 FROM T_JISSEKI WHERE " + YoteiKey.WHERE;

        /// <summary>出荷日（yyyy-MM-dd）の次の当日伝票累計台数（その日の伝票の最大＋1。伝票がなければ 1）</summary>
        internal static int GetNextTojitsuRuikeiDaisu(string shukkaBi)
        {
            return DbAccess.ToInt(DbAccess.Scalar(SQL_NEXT_TOJITSU, DbAccess.P("@SHUKKA_BI", shukkaBi))) ?? 1;
        }

        /// <summary>出荷日の次の当日伝票累計台数を読む SQL</summary>
        private const string SQL_NEXT_TOJITSU = "SELECT IFNULL(MAX(TOJITSU_RUIKEI_DAISU), 0) + 1 FROM T_JISSEKI WHERE SHUKKA_BI = @SHUKKA_BI";

        /// <summary>伝票が登録済みか</summary>
        internal static bool IsSonzai(DenpyoKey key)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM T_JISSEKI WHERE " + DenpyoKey.WHERE, key.P());
        }

        /// <summary>
        /// 登録する（トランザクション）。登録した伝票のキーを返す。
        /// isShinki が true（新規）のときは、累計台数（伝票No）をその予定の最大＋1、当日伝票累計台数をその出荷日の最大＋1 にして追加する。
        /// 契約・配合は予定から写す（予定がなければ例外）。
        /// false（一覧の伝票を直す）のときは、車番・製造量・発時刻を更新する（伝票がなければ例外。当日伝票累計台数は変えない）
        /// </summary>
        internal static DenpyoKey SaveJisseki(JissekiData data, bool isShinki)
        {
            DenpyoKey key = data.Key;
            DbAccess.RunInTransaction((cn, tran) =>
            {
                var hoka = new[]
                {
                    DbAccess.P("@SHA_BAN", data.ShaBan), DbAccess.P("@SEIZO_RYO", data.SeizoRyo), DbAccess.P("@HATSU_JIKOKU", data.HatsuJikoku),
                };
                if (!isShinki)
                {
                    int kensu = DbAccess.Execute(cn, tran,
                        "UPDATE T_JISSEKI SET SHA_BAN = @SHA_BAN, SEIZO_RYO = @SEIZO_RYO, HATSU_JIKOKU = @HATSU_JIKOKU WHERE " + DenpyoKey.WHERE,
                        key.P(hoka));
                    if (kensu == 0)
                    {
                        throw new InvalidOperationException(key.Hyoji + "（出荷日 " + key.ShukkaBi + "）の伝票がありません。");
                    }
                    return;
                }
                key = InsertJisseki(cn, tran, data.Yotei, hoka);
            });
            return key;
        }

        /// <summary>
        /// 新規の伝票を追加する（登録のトランザクションの中で呼ぶ）。追加した伝票のキーを返す。
        /// 次の累計台数・当日伝票累計台数は、ほかの PC が同じ予定・同じ日に伝票を足すことがあるので、トランザクションの中で読む
        /// </summary>
        private static DenpyoKey InsertJisseki(SqliteConnection cn, SqliteTransaction tran, YoteiKey yotei, SqliteParameter[] hoka)
        {
            if (!DbHojo.Exists(cn, tran, "SELECT COUNT(*) FROM T_YOTEI WHERE " + YoteiKey.WHERE, yotei.P()))
            {
                throw new InvalidOperationException("出荷日 " + yotei.ShukkaBi + " の予定 " + yotei.Bangou + " がありません。");
            }
            DenpyoKey key = DenpyoKey.Of(yotei, DbAccess.ToInt(DbAccess.Scalar(cn, tran, SQL_NEXT_DAISU, yotei.P())) ?? 1);
            int tojitsu = DbAccess.ToInt(DbAccess.Scalar(cn, tran, SQL_NEXT_TOJITSU, DbAccess.P("@SHUKKA_BI", yotei.ShukkaBi))) ?? 1;
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_JISSEKI (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, KEIYAKU_CD, HAIGO_NO, SHA_BAN, SEIZO_RYO, HATSU_JIKOKU, " +
                "TOJITSU_RUIKEI_DAISU) " +
                "SELECT Y.SHUKKA_BI, Y.SHUKKA_NO, Y.EDABAN, @RUIKEI_DAISU, Y.KEIYAKU_CD, Y.HAIGO_NO, @SHA_BAN, @SEIZO_RYO, @HATSU_JIKOKU, @TOJITSU " +
                "FROM T_YOTEI Y WHERE " + YoteiKey.Where("Y"),
                key.P(hoka.Append(DbAccess.P("@TOJITSU", tojitsu)).ToArray()));
            return key;
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 動荷重が登録されている出荷実績は削除できない（先に動荷重の画面でバッチを削除する）
        /// </summary>
        internal static string? GetSakujoFukaRiyu(DenpyoKey key)
        {
            using var cn = DbAccess.GetConnection();
            return GetSakujoFukaRiyu(cn, null, key);
        }

        private static string? GetSakujoFukaRiyu(SqliteConnection cn, SqliteTransaction? tran, DenpyoKey key)
        {
            long dokaju = DbHojo.Count(cn, tran, "SELECT COUNT(DISTINCT BATCH_NO) FROM T_DOKAJU WHERE " + DenpyoKey.WHERE, key.P());
            if (dokaju > 0)
            {
                return "この出荷実績には動荷重（" + dokaju + " バッチ）が登録されているため、削除できません。\n" +
                       "先に「動荷重（表面水含む）」の画面でバッチを削除してください。";
            }
            return null;
        }

        /// <summary>
        /// 削除する。画面では GetSakujoFukaRiyu で先に調べるが、調べた後にほかの PC がバッチを足すことがあるので、
        /// 削除のトランザクションの中でも調べ直し、削除できなければ例外にする。
        /// 残った伝票の累計台数（伝票No）・当日伝票累計台数は振り直さない（欠番にする。一番大きい番号を消したときだけ、次の登録で同じ番号を振る）
        /// </summary>
        internal static void DeleteJisseki(DenpyoKey key)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                string? riyu = GetSakujoFukaRiyu(cn, tran, key);
                if (riyu != null)
                {
                    throw new InvalidOperationException(riyu);
                }
                DbAccess.Execute(cn, tran, "DELETE FROM T_JISSEKI WHERE " + DenpyoKey.WHERE, key.P());
            });
        }
    }
}
