using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 動荷重（表面水含む）の DB の処理。バッチは 伝票のキー（出荷日＋出荷No＋枝番＋累計台数）＋バッチ数 で決める
    /// </summary>
    public partial class FrmDokaju
    {
        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

        /// <summary>
        /// 新規のバッチで選ぶ、出荷日（yyyy-MM-dd）の伝票の一覧（発時刻順）。値はキーの文字（DENPYO_KEY。例: 001-01-02）。
        /// 表示（HYOJI）は「出荷No-枝番　伝票No 2　発時刻　現場名」。表示用の配合・製造量も持つ
        /// </summary>
        internal static DataTable GetShukkaList(string shukkaBi)
        {
            return DbAccess.Query(
                "SELECT " + DenpyoKey.BangouSql("J") + " AS DENPYO_KEY, " +
                YoteiKey.BangouSql("J") + " || '　伝票No ' || J.RUIKEI_DAISU || '　' || IFNULL(J.HATSU_JIKOKU, '') || '　' || " +
                "IFNULL(K.GENBA_MEI, '') AS HYOJI, " +
                "J.HAIGO_NO, J.SEIZO_RYO " +
                "FROM T_JISSEKI J " +
                "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
                "WHERE J.SHUKKA_BI = @SHUKKA_BI " +
                "ORDER BY J.HATSU_JIKOKU, J.SHUKKA_NO, J.EDABAN, J.RUIKEI_DAISU",
                DbAccess.P("@SHUKKA_BI", shukkaBi));
        }

        /// <summary>
        /// 出荷日（yyyy-MM-dd）に製造したバッチの一覧。計量時刻順（同じ時刻は当日累計バッチ数順）。
        /// 出荷No-枝番（YOTEI_BANGOU）・伝票No（DENPYO_NO。累計台数の数字）・キーの文字（DENPYO_KEY。一覧には出さない）と
        /// 伝票の車番・現場名・配合番号、バッチの当日累計バッチ数・バッチ数・練量を付ける。
        /// 計量時刻が未入力（前の版の DB）のバッチは空文字で、一覧の先頭に出る
        /// （NULL のままだと、先頭の行が NULL のとき DataTable の列の型が文字列にならないので空文字にする）。
        /// 練量は TEXT なので、数値として大きい値（CAST AS NUMERIC で並べる）を文字のまま取り、一覧用に decimal の列にする
        /// </summary>
        internal static DataTable GetBatchIchiran(string shukkaBi)
        {
            return DbAccess.ToSuchiRetsu(DbAccess.Query(
                "SELECT IFNULL(MAX(D.KEIRYO_JIKOKU), '') AS KEIRYO_JIKOKU, MAX(D.RUIKEI_BATCH_NO) AS RUIKEI_BATCH_NO, " +
                DenpyoKey.BangouSql("D") + " AS DENPYO_KEY, " + YoteiKey.BangouSql("D") + " AS YOTEI_BANGOU, D.RUIKEI_DAISU AS DENPYO_NO, " +
                "D.BATCH_NO, J.SHA_BAN, K.GENBA_MEI, J.HAIGO_NO, " +
                "(SELECT D2.NERI_RYO FROM T_DOKAJU D2 WHERE " + DenpyoKey.On("D2", "D") + " AND D2.BATCH_NO = D.BATCH_NO " +
                " ORDER BY CAST(D2.NERI_RYO AS NUMERIC) DESC LIMIT 1) AS NERI_RYO " +
                "FROM T_DOKAJU D " +
                "JOIN T_JISSEKI J ON " + DenpyoKey.On("J", "D") + " " +
                "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
                "WHERE D.SHUKKA_BI = @SHUKKA_BI " +
                "GROUP BY D.SHUKKA_NO, D.EDABAN, D.RUIKEI_DAISU, D.BATCH_NO, J.SHA_BAN, K.GENBA_MEI, J.HAIGO_NO " +
                "ORDER BY KEIRYO_JIKOKU, RUIKEI_BATCH_NO, D.SHUKKA_NO, D.EDABAN, D.RUIKEI_DAISU, D.BATCH_NO",
                DbAccess.P("@SHUKKA_BI", shukkaBi)), "NERI_RYO");
        }

        /// <summary>
        /// バッチのビンごとの値。使用中のビンと、そのバッチに登録済みのビンを行にする（未登録の値は NULL）。
        /// key が null（新規のバッチ）なら、使用中のビンが空欄で並ぶ
        /// </summary>
        internal static DataTable GetMeisai(DenpyoKey? key, int batchNo)
        {
            return DbAccess.Query(
                "SELECT B.BIN_NO, B.BIN_KIGO, B.ZAIRYO_MEI, B.ZAIRYO_KBN, B.KEIRYO_KETA, D.SETTEI_CHI, D.KEIRYO_CHI, D.HYOMENSUI_RITSU " +
                "FROM M_BIN B " +
                "LEFT JOIN T_DOKAJU D ON D.BIN_NO = B.BIN_NO AND " + DenpyoKey.Where("D") + " AND D.BATCH_NO = @BATCH_NO " +
                "WHERE B.SHIYO_FLG = 1 OR D.BIN_NO IS NOT NULL " +
                "ORDER BY B.BIN_NO",
                (key ?? NASHI_KEY).P(DbAccess.P("@BATCH_NO", batchNo)));
        }

        /// <summary>どの伝票にも当たらないキー（新規のバッチの明細を読むときに使う）</summary>
        private static readonly DenpyoKey NASHI_KEY = new("", 0, 0, 0);

        /// <summary>バッチを探す WHERE の条件（伝票のキー＋バッチ数）</summary>
        private const string WHERE_BATCH = DenpyoKey.WHERE + " AND BATCH_NO = @BATCH_NO";

        /// <summary>バッチの練量（バッチがなければ null）。TEXT なので数値として大きい値（CAST AS NUMERIC で並べる）を文字のまま取る</summary>
        internal static decimal? GetNeriRyo(DenpyoKey key, int batchNo)
        {
            return DbAccess.ToDecimal(DbAccess.Scalar(
                "SELECT NERI_RYO FROM T_DOKAJU WHERE " + WHERE_BATCH + " ORDER BY CAST(NERI_RYO AS NUMERIC) DESC LIMIT 1",
                key.P(DbAccess.P("@BATCH_NO", batchNo))));
        }

        /// <summary>バッチの計量時刻（バッチがない・未入力なら空文字）</summary>
        internal static string GetKeiryoJikoku(DenpyoKey key, int batchNo)
        {
            return DbAccess.ToStr(DbAccess.Scalar("SELECT MAX(KEIRYO_JIKOKU) FROM T_DOKAJU WHERE " + WHERE_BATCH,
                key.P(DbAccess.P("@BATCH_NO", batchNo))));
        }

        /// <summary>バッチの当日累計バッチ数（バッチがない・未入力なら null）</summary>
        internal static int? GetRuikeiBatchNo(DenpyoKey key, int batchNo)
        {
            return DbAccess.ToInt(DbAccess.Scalar(SQL_RUIKEI_BATCH_NO, key.P(DbAccess.P("@BATCH_NO", batchNo))));
        }

        /// <summary>バッチの当日累計バッチ数を読む SQL</summary>
        private const string SQL_RUIKEI_BATCH_NO = "SELECT MAX(RUIKEI_BATCH_NO) FROM T_DOKAJU WHERE " + WHERE_BATCH;

        /// <summary>次の当日累計バッチ数（その出荷日の最大＋1。その日のバッチがなければ 1）</summary>
        internal static int GetNextRuikeiBatchNo(string shukkaBi)
        {
            object? value = DbAccess.Scalar(
                "SELECT IFNULL(MAX(RUIKEI_BATCH_NO), 0) + 1 FROM T_DOKAJU WHERE SHUKKA_BI = @SHUKKA_BI",
                DbAccess.P("@SHUKKA_BI", shukkaBi));
            return DbAccess.ToInt(value) ?? 1;
        }

        /// <summary>次のバッチ数（その伝票の最大＋1。その伝票のバッチがなければ 1）</summary>
        internal static int GetNextBatchNo(DenpyoKey key)
        {
            object? value = DbAccess.Scalar("SELECT IFNULL(MAX(BATCH_NO), 0) + 1 FROM T_DOKAJU WHERE " + DenpyoKey.WHERE, key.P());
            return DbAccess.ToInt(value) ?? 1;
        }

        /// <summary>バッチ（伝票とバッチ数）が登録済みか</summary>
        internal static bool IsBatchSonzai(DenpyoKey key, int batchNo)
        {
            return DbHojo.Exists(SQL_BATCH_SONZAI, key.P(DbAccess.P("@BATCH_NO", batchNo)));
        }

        /// <summary>バッチがあるかを数える SQL</summary>
        private const string SQL_BATCH_SONZAI = "SELECT COUNT(*) FROM T_DOKAJU WHERE " + WHERE_BATCH;

        /// <summary>
        /// 出荷日（yyyy-MM-dd）に当日累計バッチ数を使っている伝票の名前（例: 出荷No 001-01 の伝票No 2。使っていなければ空文字）。
        /// jogai と jogaiBatchNo のバッチ（直している自分のバッチ）は数えない
        /// </summary>
        internal static string GetRuikeiShiyoDenpyoNo(string shukkaBi, int ruikeiBatchNo, DenpyoKey? jogai = null, int jogaiBatchNo = 0)
        {
            return DbAccess.ToStr(DbAccess.Scalar(SQL_RUIKEI_SHIYO, RuikeiShiyoP(shukkaBi, ruikeiBatchNo, jogai, jogaiBatchNo)));
        }

        /// <summary>当日累計バッチ数を使っている、ほかのバッチの伝票を探す SQL</summary>
        private static readonly string SQL_RUIKEI_SHIYO =
            "SELECT " + DenpyoKey.HyojiSql("D") + " FROM T_DOKAJU D " +
            "WHERE D.SHUKKA_BI = @SHUKKA_BI AND D.RUIKEI_BATCH_NO = @RUIKEI_BATCH_NO " +
            "AND NOT (D.SHUKKA_NO = @JOGAI_SHUKKA_NO AND D.EDABAN = @JOGAI_EDABAN AND D.RUIKEI_DAISU = @JOGAI_RUIKEI_DAISU " +
            "AND D.BATCH_NO = @JOGAI_BATCH_NO) " +
            "ORDER BY D.SHUKKA_NO, D.EDABAN, D.RUIKEI_DAISU LIMIT 1";

        /// <summary>SQL_RUIKEI_SHIYO のパラメータ</summary>
        private static Microsoft.Data.Sqlite.SqliteParameter[] RuikeiShiyoP(string shukkaBi, int ruikeiBatchNo, DenpyoKey? jogai, int jogaiBatchNo)
        {
            return new[]
            {
                DbAccess.P("@SHUKKA_BI", shukkaBi), DbAccess.P("@RUIKEI_BATCH_NO", ruikeiBatchNo),
                DbAccess.P("@JOGAI_SHUKKA_NO", jogai?.ShukkaNo ?? 0), DbAccess.P("@JOGAI_EDABAN", jogai?.Edaban ?? 0),
                DbAccess.P("@JOGAI_RUIKEI_DAISU", jogai?.RuikeiDaisu ?? 0), DbAccess.P("@JOGAI_BATCH_NO", jogaiBatchNo),
            };
        }

        /// <summary>
        /// バッチを登録する（トランザクション）。そのバッチの行をいったん消して、gyoList の行を入れ直す。
        /// 当日累計バッチ数・計量時刻・練量はバッチ単位の値なので、すべてのビンの行に同じ値を入れる。
        /// isShinki が true のときは、その伝票にすでにあるバッチ数なら例外にする（既存のバッチを置き換えない）。
        /// 当日累計バッチ数がその出荷日のほかのバッチと重なるときも例外にする
        /// （登録済みのバッチで番号を変えていないときは調べない。前の版の DB で重なっていても直せるようにする）
        /// </summary>
        internal static void SaveBatch(DenpyoKey key, int batchNo, int ruikeiBatchNo, string keiryoJikoku, decimal neriRyo,
            IReadOnlyCollection<DokajuGyo> gyoList, bool isShinki)
        {
            if (gyoList.Count == 0)
            {
                throw new InvalidOperationException("登録するビンがありません。");
            }
            DbAccess.RunInTransaction((cn, tran) =>
            {
                CheckBatchBangou(cn, tran, key, batchNo, ruikeiBatchNo, isShinki);
                DbAccess.Execute(cn, tran, "DELETE FROM T_DOKAJU WHERE " + WHERE_BATCH, key.P(DbAccess.P("@BATCH_NO", batchNo)));
                foreach (var gyo in gyoList)
                {
                    DbAccess.Execute(cn, tran,
                        "INSERT INTO T_DOKAJU (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, BATCH_NO, BIN_NO, RUIKEI_BATCH_NO, KEIRYO_JIKOKU, " +
                        "NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU) VALUES (@SHUKKA_BI, @SHUKKA_NO, @EDABAN, @RUIKEI_DAISU, @BATCH_NO, " +
                        "@BIN_NO, @RUIKEI_BATCH_NO, @KEIRYO_JIKOKU, @NERI_RYO, @SETTEI_CHI, @KEIRYO_CHI, @HYOMENSUI_RITSU)",
                        key.P(DbAccess.P("@BATCH_NO", batchNo), DbAccess.P("@BIN_NO", gyo.BinNo),
                            DbAccess.P("@RUIKEI_BATCH_NO", ruikeiBatchNo), DbAccess.P("@KEIRYO_JIKOKU", keiryoJikoku),
                            DbAccess.P("@NERI_RYO", neriRyo), DbAccess.P("@SETTEI_CHI", gyo.SetteiChi),
                            DbAccess.P("@KEIRYO_CHI", gyo.KeiryoChi), DbAccess.P("@HYOMENSUI_RITSU", gyo.HyomensuiRitsu)));
                }
            });
        }

        /// <summary>
        /// 登録するバッチの伝票と2つの番号を調べて、伝票がない・番号が重なっていたら例外にする（登録のトランザクションの中で調べる）
        /// </summary>
        private static void CheckBatchBangou(Microsoft.Data.Sqlite.SqliteConnection cn, Microsoft.Data.Sqlite.SqliteTransaction tran,
            DenpyoKey key, int batchNo, int ruikeiBatchNo, bool isShinki)
        {
            if (!DbHojo.Exists(cn, tran, "SELECT COUNT(*) FROM T_JISSEKI WHERE " + DenpyoKey.WHERE, key.P()))
            {
                throw new InvalidOperationException(key.Hyoji + "（出荷日 " + key.ShukkaBi + "）の出荷実績がありません。");
            }
            if (isShinki && DbHojo.Exists(cn, tran, SQL_BATCH_SONZAI, key.P(DbAccess.P("@BATCH_NO", batchNo))))
            {
                throw new InvalidOperationException("バッチ数 " + batchNo + " は、" + key.Hyoji + " ですでに使っています。");
            }
            int? imaRuikei = DbAccess.ToInt(DbAccess.Scalar(cn, tran, SQL_RUIKEI_BATCH_NO, key.P(DbAccess.P("@BATCH_NO", batchNo))));
            if (!isShinki && imaRuikei == ruikeiBatchNo)
            {
                return;
            }
            string shiyoNo = DbAccess.ToStr(DbAccess.Scalar(cn, tran, SQL_RUIKEI_SHIYO, RuikeiShiyoP(key.ShukkaBi, ruikeiBatchNo, key, batchNo)));
            if (shiyoNo != "")
            {
                throw new InvalidOperationException(
                    "当日累計バッチ数 " + ruikeiBatchNo + " は、同じ出荷日の " + shiyoNo + " で使っています。");
            }
        }

        /// <summary>バッチを削除する</summary>
        internal static void DeleteBatch(DenpyoKey key, int batchNo)
        {
            DbAccess.Execute("DELETE FROM T_DOKAJU WHERE " + WHERE_BATCH, key.P(DbAccess.P("@BATCH_NO", batchNo)));
        }
    }
}
