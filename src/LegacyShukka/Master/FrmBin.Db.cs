using System.Data;
using System.Text.RegularExpressions;
using LegacyShukka.Common;
using LegacyShukka.Report;

namespace LegacyShukka.Master
{
    /// <summary>
    /// 計量ビンマスタの DB の処理と入力値の決まり（テストから呼ぶので internal static にしている）
    /// </summary>
    public partial class FrmBin
    {
        // ビン記号（半角英数字 1～5 文字）
        private static readonly Regex BinKigoRegex = new(@"^[0-9A-Za-z]{1," + KETA_BIN_KIGO + "}$", RegexOptions.Compiled);

        /// <summary>
        /// ビンの1件分の値
        /// </summary>
        internal sealed class BinData
        {
            public int BinNo { get; set; }
            public int ZairyoKbn { get; set; }
            public string ZairyoMei { get; set; } = "";
            public int KeiryoKeta { get; set; }
            public int TanniKeta { get; set; }
            public bool IsShiyo { get; set; }

            /// <summary>ビン記号（例: G1）</summary>
            public string BinKigo { get; set; } = "";
        }

        /// <summary>ビン記号の入力が正しいか（必須、半角英数字 5 文字以内）</summary>
        internal static bool IsBinKigoOk(string text)
        {
            return BinKigoRegex.IsMatch(text.Trim());
        }

        /// <summary>材料区分のコンボボックス用の一覧（"1 セメント" など）</summary>
        private static DataTable GetZairyoKbnList()
        {
            var dt = new DataTable();
            dt.Columns.Add("ZAIRYO_KBN", typeof(string));
            dt.Columns.Add("HYOJI", typeof(string));
            for (int kbn = ZairyoKbn.CEMENT; kbn <= ZairyoKbn.Max; kbn++)
            {
                dt.Rows.Add(kbn.ToString(), kbn + " " + ZairyoKbn.GetMei(kbn));
            }
            return dt;
        }

        /// <summary>一覧のデータ（ビン番号順）。材料区分の名前と使用の表示を足す</summary>
        internal static DataTable GetIchiran()
        {
            var dt = DbAccess.Query(
                "SELECT BIN_NO, BIN_KIGO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, TANNI_KETA, SHIYO_FLG " +
                "FROM M_BIN ORDER BY BIN_NO");
            dt.Columns.Add("ZAIRYO_KBN_MEI", typeof(string));
            dt.Columns.Add("SHIYO_MEI", typeof(string));
            foreach (DataRow row in dt.Rows)
            {
                row["ZAIRYO_KBN_MEI"] = ZairyoKbn.GetMei(DbAccess.ToInt(row["ZAIRYO_KBN"]) ?? 0);
                row["SHIYO_MEI"] = DbAccess.ToInt(row["SHIYO_FLG"]) == 1 ? "使用" : "未使用";
            }
            return dt;
        }

        /// <summary>ビン番号が登録済みか</summary>
        internal static bool IsSonzai(int binNo)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM M_BIN WHERE BIN_NO = @BIN_NO", DbAccess.P("@BIN_NO", binNo));
        }

        /// <summary>ビン記号がほかのビン（binNo 以外）で使われているか。大文字・小文字の違いだけのものも同じとみなす</summary>
        internal static bool IsBinKigoJufuku(string binKigo, int binNo)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM M_BIN WHERE UPPER(BIN_KIGO) = UPPER(@BIN_KIGO) AND BIN_NO <> @BIN_NO",
                DbAccess.P("@BIN_KIGO", binKigo.Trim()), DbAccess.P("@BIN_NO", binNo));
        }

        /// <summary>
        /// 登録する（トランザクション）。
        /// isShinki が true（新規）のときは追加し、ビン番号がすでにあれば例外にする（既存のビンを置き換えない）。
        /// false（一覧のビンを直す）のときは、ビン番号があれば更新、なければ追加
        /// </summary>
        internal static void SaveBin(BinData data, bool isShinki)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                bool isSonzai = DbHojo.Exists(cn, tran, "SELECT COUNT(*) FROM M_BIN WHERE BIN_NO = @BIN_NO",
                    DbAccess.P("@BIN_NO", data.BinNo));
                if (isShinki && isSonzai)
                {
                    throw new InvalidOperationException("ビン番号 " + data.BinNo + " はすでに登録されています。");
                }
                string sql = isSonzai
                    ? "UPDATE M_BIN SET ZAIRYO_KBN = @ZAIRYO_KBN, ZAIRYO_MEI = @ZAIRYO_MEI, KEIRYO_KETA = @KEIRYO_KETA, " +
                      "TANNI_KETA = @TANNI_KETA, SHIYO_FLG = @SHIYO_FLG, BIN_KIGO = @BIN_KIGO WHERE BIN_NO = @BIN_NO"
                    : "INSERT INTO M_BIN (BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, TANNI_KETA, SHIYO_FLG, BIN_KIGO) " +
                      "VALUES (@BIN_NO, @ZAIRYO_KBN, @ZAIRYO_MEI, @KEIRYO_KETA, @TANNI_KETA, @SHIYO_FLG, @BIN_KIGO)";
                DbAccess.Execute(cn, tran, sql,
                    DbAccess.P("@BIN_NO", data.BinNo),
                    DbAccess.P("@ZAIRYO_KBN", data.ZairyoKbn),
                    DbAccess.P("@ZAIRYO_MEI", data.ZairyoMei),
                    DbAccess.P("@KEIRYO_KETA", data.KeiryoKeta),
                    DbAccess.P("@TANNI_KETA", data.TanniKeta),
                    DbAccess.P("@SHIYO_FLG", data.IsShiyo ? 1 : 0),
                    DbAccess.P("@BIN_KIGO", data.BinKigo.Trim()));
            });
        }

        /// <summary>
        /// 小数桁を減らすときの確認のメッセージを返す。確認がいらないときは null
        /// </summary>
        internal static string? GetKetaGenshoKakunin(BinData data)
        {
            DataTable dt = DbAccess.Query("SELECT KEIRYO_KETA, TANNI_KETA FROM M_BIN WHERE BIN_NO = @BIN_NO", DbAccess.P("@BIN_NO", data.BinNo));
            if (dt.Rows.Count == 0)
            {
                return null;
            }
            bool isGensho = data.KeiryoKeta < (DbAccess.ToInt(dt.Rows[0]["KEIRYO_KETA"]) ?? 0)
                         || data.TanniKeta < (DbAccess.ToInt(dt.Rows[0]["TANNI_KETA"]) ?? 0);
            if (!isGensho || !IsShiyoChu(data.BinNo))
            {
                return null;
            }
            return "このビンは使用中です（動荷重または配合表単位量で使われています）。\n" +
                   "小数桁を減らしても既存のデータは変更されませんが、帳票の表示桁が変わります。";
        }

        /// <summary>
        /// 材料区分のビンの数が上限（帳票のその区分の列の数）を超えるときのエラーメッセージを返す。超えないときは null。
        /// 使用を外したビンも数に入れる（使用に戻したときに、その区分のビンを全部使う配合が帳票の列に入りきるように）
        /// </summary>
        internal static string? GetKbnJogenError(BinData data)
        {
            int jogen = TanniryoCalc.GetBinSuMax(data.ZairyoKbn);
            long hoka = DbHojo.Count("SELECT COUNT(*) FROM M_BIN WHERE ZAIRYO_KBN = @ZAIRYO_KBN AND BIN_NO <> @BIN_NO",
                DbAccess.P("@ZAIRYO_KBN", data.ZairyoKbn), DbAccess.P("@BIN_NO", data.BinNo));
            if (hoka < jogen)
            {
                return null;
            }
            return ZairyoKbn.GetMei(data.ZairyoKbn) + "のビンは " + jogen + " つまでです（帳票の" +
                   ZairyoKbn.GetMei(data.ZairyoKbn) + "の列が " + jogen + " 列のため）。\n" +
                   "使わなくなったビンを削除するか、ほかの材料区分にしてから登録してください。";
        }

        /// <summary>配合表単位量・動荷重で使われているビンか</summary>
        private static bool IsShiyoChu(int binNo)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE BIN_NO = @BIN_NO", DbAccess.P("@BIN_NO", binNo))
                || DbHojo.Exists("SELECT COUNT(*) FROM T_DOKAJU WHERE BIN_NO = @BIN_NO", DbAccess.P("@BIN_NO", binNo));
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 配合表単位量・動荷重で使われているビンは削除できない（使わなくなったビンは「使用」を外す）
        /// </summary>
        internal static string? GetSakujoFukaRiyu(int binNo)
        {
            long tanni = DbHojo.Count("SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE BIN_NO = @BIN_NO", DbAccess.P("@BIN_NO", binNo));
            if (tanni > 0)
            {
                return "このビンは配合表単位量（" + tanni + " 件）で使われているため、削除できません。\n" +
                       "使わなくなったビンは「使用する」を外して登録してください。";
            }
            long dokaju = DbHojo.Count("SELECT COUNT(*) FROM T_DOKAJU WHERE BIN_NO = @BIN_NO", DbAccess.P("@BIN_NO", binNo));
            if (dokaju > 0)
            {
                return "このビンは動荷重（" + dokaju + " 件）で使われているため、削除できません。\n" +
                       "使わなくなったビンは「使用する」を外して登録してください。";
            }
            return null;
        }

        /// <summary>削除する（削除できるかは GetSakujoFukaRiyu で先に調べること）</summary>
        internal static void DeleteBin(int binNo)
        {
            DbAccess.Execute("DELETE FROM M_BIN WHERE BIN_NO = @BIN_NO", DbAccess.P("@BIN_NO", binNo));
        }
    }
}
