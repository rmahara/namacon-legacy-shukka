using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 動荷重（表面水含む）の DB の処理
    /// </summary>
    public partial class FrmDokaju
    {
        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

        /// <summary>
        /// 新規のバッチで選ぶ、出荷日（yyyy-MM-dd）の伝票の一覧（発時刻順）。表示用の配合・製造量も持つ
        /// </summary>
        internal static DataTable GetShukkaList(string shukkaBi)
        {
            return DbAccess.Query(
                "SELECT J.SHUKKA_NO, J.SHUKKA_NO || '　' || IFNULL(J.HATSU_JIKOKU, '') || '　' || IFNULL(K.GENBA_MEI, '') AS HYOJI, " +
                "J.HAIGO_NO, J.SEIZO_RYO " +
                "FROM T_JISSEKI J " +
                "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
                "WHERE J.SHUKKA_BI = @SHUKKA_BI " +
                "ORDER BY J.HATSU_JIKOKU, J.SHUKKA_NO",
                DbAccess.P("@SHUKKA_BI", shukkaBi));
        }

        /// <summary>
        /// 出荷日（yyyy-MM-dd）に製造したバッチの一覧。計量時刻順（同じ時刻は当日累計バッチ数順）。
        /// 伝票の車番・現場名・配合番号と、バッチの当日累計バッチ数・バッチ数・練量を付ける。
        /// 計量時刻が未入力（前の版の DB）のバッチは空文字で、一覧の先頭に出る
        /// （NULL のままだと、先頭の行が NULL のとき DataTable の列の型が文字列にならないので空文字にする）。
        /// 練量は TEXT なので、数値として大きい値（CAST AS NUMERIC で並べる）を文字のまま取り、一覧用に decimal の列にする
        /// </summary>
        internal static DataTable GetBatchIchiran(string shukkaBi)
        {
            return DbAccess.ToSuchiRetsu(DbAccess.Query(
                "SELECT IFNULL(MAX(D.KEIRYO_JIKOKU), '') AS KEIRYO_JIKOKU, MAX(D.RUIKEI_BATCH_NO) AS RUIKEI_BATCH_NO, " +
                "D.SHUKKA_NO, D.BATCH_NO, J.SHA_BAN, K.GENBA_MEI, J.HAIGO_NO, " +
                "(SELECT D2.NERI_RYO FROM T_DOKAJU D2 WHERE D2.SHUKKA_NO = D.SHUKKA_NO AND D2.BATCH_NO = D.BATCH_NO " +
                " ORDER BY CAST(D2.NERI_RYO AS NUMERIC) DESC LIMIT 1) AS NERI_RYO " +
                "FROM T_DOKAJU D " +
                "JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO " +
                "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
                "WHERE J.SHUKKA_BI = @SHUKKA_BI " +
                "GROUP BY D.SHUKKA_NO, D.BATCH_NO, J.SHA_BAN, K.GENBA_MEI, J.HAIGO_NO " +
                "ORDER BY KEIRYO_JIKOKU, RUIKEI_BATCH_NO, D.SHUKKA_NO, D.BATCH_NO",
                DbAccess.P("@SHUKKA_BI", shukkaBi)), "NERI_RYO");
        }

        /// <summary>
        /// バッチのビンごとの値。使用中のビンと、そのバッチに登録済みのビンを行にする（未登録の値は NULL）
        /// </summary>
        internal static DataTable GetMeisai(string shukkaNo, int batchNo)
        {
            return DbAccess.Query(
                "SELECT B.BIN_NO, B.BIN_KIGO, B.ZAIRYO_MEI, B.ZAIRYO_KBN, B.KEIRYO_KETA, D.SETTEI_CHI, D.KEIRYO_CHI, D.HYOMENSUI_RITSU " +
                "FROM M_BIN B " +
                "LEFT JOIN T_DOKAJU D ON D.BIN_NO = B.BIN_NO AND D.SHUKKA_NO = @SHUKKA_NO AND D.BATCH_NO = @BATCH_NO " +
                "WHERE B.SHIYO_FLG = 1 OR D.BIN_NO IS NOT NULL " +
                "ORDER BY B.BIN_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo));
        }

        /// <summary>バッチの練量（バッチがなければ null）。TEXT なので数値として大きい値（CAST AS NUMERIC で並べる）を文字のまま取る</summary>
        internal static decimal? GetNeriRyo(string shukkaNo, int batchNo)
        {
            return DbAccess.ToDecimal(DbAccess.Scalar(
                "SELECT NERI_RYO FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO " +
                "ORDER BY CAST(NERI_RYO AS NUMERIC) DESC LIMIT 1",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo)));
        }

        /// <summary>バッチの計量時刻（バッチがない・未入力なら空文字）</summary>
        internal static string GetKeiryoJikoku(string shukkaNo, int batchNo)
        {
            return DbAccess.ToStr(DbAccess.Scalar(
                "SELECT MAX(KEIRYO_JIKOKU) FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo)));
        }

        /// <summary>バッチの当日累計バッチ数（バッチがない・未入力なら null）</summary>
        internal static int? GetRuikeiBatchNo(string shukkaNo, int batchNo)
        {
            return DbAccess.ToInt(DbAccess.Scalar(SQL_RUIKEI_BATCH_NO,
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo)));
        }

        /// <summary>バッチの当日累計バッチ数を読む SQL</summary>
        private const string SQL_RUIKEI_BATCH_NO =
            "SELECT MAX(RUIKEI_BATCH_NO) FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO";

        /// <summary>次の当日累計バッチ数（その出荷日の最大＋1。その日のバッチがなければ 1）</summary>
        internal static int GetNextRuikeiBatchNo(string shukkaBi)
        {
            object? value = DbAccess.Scalar(
                "SELECT IFNULL(MAX(D.RUIKEI_BATCH_NO), 0) + 1 FROM T_DOKAJU D " +
                "JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO WHERE J.SHUKKA_BI = @SHUKKA_BI",
                DbAccess.P("@SHUKKA_BI", shukkaBi));
            return DbAccess.ToInt(value) ?? 1;
        }

        /// <summary>次のバッチ数（その伝票の最大＋1。その伝票のバッチがなければ 1）</summary>
        internal static int GetNextBatchNo(string shukkaNo)
        {
            object? value = DbAccess.Scalar(
                "SELECT IFNULL(MAX(BATCH_NO), 0) + 1 FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo));
            return DbAccess.ToInt(value) ?? 1;
        }

        /// <summary>バッチ（伝票とバッチ数）が登録済みか</summary>
        internal static bool IsBatchSonzai(string shukkaNo, int batchNo)
        {
            return DbHojo.Exists(SQL_BATCH_SONZAI, DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo));
        }

        /// <summary>バッチがあるかを数える SQL</summary>
        private const string SQL_BATCH_SONZAI = "SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO";

        /// <summary>
        /// 出荷日（yyyy-MM-dd）に当日累計バッチ数を使っている伝票の出荷No（使っていなければ空文字）。
        /// jogaiShukkaNo と jogaiBatchNo のバッチ（直している自分のバッチ）は数えない
        /// </summary>
        internal static string GetRuikeiShiyoShukkaNo(string shukkaBi, int ruikeiBatchNo, string jogaiShukkaNo = "", int jogaiBatchNo = 0)
        {
            return DbAccess.ToStr(DbAccess.Scalar(SQL_RUIKEI_SHIYO,
                DbAccess.P("@SHUKKA_BI", shukkaBi), DbAccess.P("@RUIKEI_BATCH_NO", ruikeiBatchNo),
                DbAccess.P("@JOGAI_SHUKKA_NO", jogaiShukkaNo), DbAccess.P("@JOGAI_BATCH_NO", jogaiBatchNo)));
        }

        /// <summary>当日累計バッチ数を使っている、ほかのバッチの伝票を探す SQL</summary>
        private const string SQL_RUIKEI_SHIYO =
            "SELECT MIN(D.SHUKKA_NO) FROM T_DOKAJU D JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO " +
            "WHERE J.SHUKKA_BI = @SHUKKA_BI AND D.RUIKEI_BATCH_NO = @RUIKEI_BATCH_NO " +
            "AND NOT (D.SHUKKA_NO = @JOGAI_SHUKKA_NO AND D.BATCH_NO = @JOGAI_BATCH_NO)";

        /// <summary>
        /// バッチを登録する（トランザクション）。そのバッチの行をいったん消して、gyoList の行を入れ直す。
        /// 当日累計バッチ数・計量時刻・練量はバッチ単位の値なので、すべてのビンの行に同じ値を入れる。
        /// isShinki が true のときは、その伝票にすでにあるバッチ数なら例外にする（既存のバッチを置き換えない）。
        /// 当日累計バッチ数がその出荷日のほかのバッチと重なるときも例外にする
        /// （登録済みのバッチで番号を変えていないときは調べない。前の版の DB で重なっていても直せるようにする）
        /// </summary>
        internal static void SaveBatch(string shukkaNo, int batchNo, int ruikeiBatchNo, string keiryoJikoku, decimal neriRyo,
            IReadOnlyCollection<DokajuGyo> gyoList, bool isShinki)
        {
            if (gyoList.Count == 0)
            {
                throw new InvalidOperationException("登録するビンがありません。");
            }
            DbAccess.RunInTransaction((cn, tran) =>
            {
                CheckBatchBangou(cn, tran, shukkaNo, batchNo, ruikeiBatchNo, isShinki);
                DbAccess.Execute(cn, tran, "DELETE FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO",
                    DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo));
                foreach (var gyo in gyoList)
                {
                    DbAccess.Execute(cn, tran,
                        "INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, RUIKEI_BATCH_NO, KEIRYO_JIKOKU, NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU) " +
                        "VALUES (@SHUKKA_NO, @BATCH_NO, @BIN_NO, @RUIKEI_BATCH_NO, @KEIRYO_JIKOKU, @NERI_RYO, @SETTEI_CHI, @KEIRYO_CHI, @HYOMENSUI_RITSU)",
                        DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo), DbAccess.P("@BIN_NO", gyo.BinNo),
                        DbAccess.P("@RUIKEI_BATCH_NO", ruikeiBatchNo), DbAccess.P("@KEIRYO_JIKOKU", keiryoJikoku),
                        DbAccess.P("@NERI_RYO", neriRyo), DbAccess.P("@SETTEI_CHI", gyo.SetteiChi),
                        DbAccess.P("@KEIRYO_CHI", gyo.KeiryoChi), DbAccess.P("@HYOMENSUI_RITSU", gyo.HyomensuiRitsu));
                }
            });
        }

        /// <summary>
        /// 登録するバッチの2つの番号を調べて、重なっていたら例外にする（登録のトランザクションの中で調べる）
        /// </summary>
        private static void CheckBatchBangou(Microsoft.Data.Sqlite.SqliteConnection cn, Microsoft.Data.Sqlite.SqliteTransaction tran,
            string shukkaNo, int batchNo, int ruikeiBatchNo, bool isShinki)
        {
            if (isShinki && DbHojo.Exists(cn, tran, SQL_BATCH_SONZAI, DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo)))
            {
                throw new InvalidOperationException("バッチ数 " + batchNo + " は、出荷No " + shukkaNo + " ですでに使っています。");
            }
            int? imaRuikei = DbAccess.ToInt(DbAccess.Scalar(cn, tran, SQL_RUIKEI_BATCH_NO,
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo)));
            if (!isShinki && imaRuikei == ruikeiBatchNo)
            {
                return;
            }
            string shukkaBi = DbAccess.ToStr(DbAccess.Scalar(cn, tran,
                "SELECT SHUKKA_BI FROM T_JISSEKI WHERE SHUKKA_NO = @SHUKKA_NO", DbAccess.P("@SHUKKA_NO", shukkaNo)));
            string shiyoNo = DbAccess.ToStr(DbAccess.Scalar(cn, tran, SQL_RUIKEI_SHIYO,
                DbAccess.P("@SHUKKA_BI", shukkaBi), DbAccess.P("@RUIKEI_BATCH_NO", ruikeiBatchNo),
                DbAccess.P("@JOGAI_SHUKKA_NO", shukkaNo), DbAccess.P("@JOGAI_BATCH_NO", batchNo)));
            if (shiyoNo != "")
            {
                throw new InvalidOperationException(
                    "当日累計バッチ数 " + ruikeiBatchNo + " は、同じ出荷日の出荷No " + shiyoNo + " で使っています。");
            }
        }

        /// <summary>バッチを削除する</summary>
        internal static void DeleteBatch(string shukkaNo, int batchNo)
        {
            DbAccess.Execute("DELETE FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo));
        }
    }
}
