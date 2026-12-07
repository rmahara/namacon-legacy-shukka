using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Master
{
    /// <summary>
    /// 配合情報の DB の処理（テストから呼ぶので internal static にしている）
    /// </summary>
    public partial class FrmHaigo
    {
        /// <summary>登録の前に「配合表単位量に反映」していないときのエラー</summary>
        internal const string MSG_HANEI_MAE = "配合表単位量に反映してから登録してください。";

        /// <summary>
        /// 単位量の一覧の1行分（1ビン分）の値
        /// </summary>
        internal sealed class TanniGyo
        {
            public int BinNo { get; set; }

            /// <summary>材料区分</summary>
            public int ZairyoKbn { get; set; }

            /// <summary>ビンの小数桁（KEIRYO_KETA）。反映で四捨五入する桁</summary>
            public int Keta { get; set; }

            /// <summary>ビンの比率（計量ビンマスタの HIRITSU。null は空欄）</summary>
            public decimal? Hiritsu { get; set; }

            /// <summary>入力した単位量（HAIGO_RYO。null は空欄）</summary>
            public decimal? HaigoRyo { get; set; }

            /// <summary>配合表単位量（TANNI_RYO。反映の結果。null は空欄）</summary>
            public decimal? TanniRyo { get; set; }

            /// <summary>反映に使った比率（KONGO_HIRITSU。null は比率で分けていない）</summary>
            public decimal? KongoHiritsu { get; set; }
        }

        /// <summary>一覧のデータ（配合番号順）</summary>
        internal static DataTable GetIchiran()
        {
            return DbAccess.Query(
                "SELECT HAIGO_NO, YOBIKATA, YOBI_KYODO, SLUMP, SAIDAI_SUNPO, CEMENT_SHURUI, YOSEKI_WARIMASHI, BIKO, SAIKOTSUZAI_RITSU " +
                "FROM M_HAIGO ORDER BY HAIGO_NO");
        }

        /// <summary>配合番号が登録済みか</summary>
        internal static bool IsSonzai(string haigoNo)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM M_HAIGO WHERE HAIGO_NO = @HAIGO_NO", DbAccess.P("@HAIGO_NO", haigoNo));
        }

        /// <summary>
        /// 使用中（SHIYO_FLG=1）のビンと、その配合の単位量（未登録は NULL）。ビン番号順。
        /// 材料名は実際の材料名。比率は計量ビンマスタの今の値（配合に控えた KONGO_HIRITSU とは別）
        /// </summary>
        internal static DataTable GetMeisai(string haigoNo)
        {
            return DbAccess.Query(
                "SELECT B.BIN_NO, B.BIN_KIGO, B.ZAIRYO_MEI, B.ZAIRYO_KBN, B.KEIRYO_KETA, B.HIRITSU, " +
                "T.HAIGO_RYO, T.TANNI_RYO, T.KONGO_HIRITSU " +
                "FROM M_BIN B " +
                "LEFT JOIN M_HAIGO_TANNI T ON T.BIN_NO = B.BIN_NO AND T.HAIGO_NO = @HAIGO_NO " +
                "WHERE B.SHIYO_FLG = 1 " +
                "ORDER BY B.BIN_NO",
                DbAccess.P("@HAIGO_NO", haigoNo));
        }

        /// <summary>配合の単位量の登録件数</summary>
        internal static long GetTanniKensu(string haigoNo)
        {
            return DbHojo.Count("SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO", DbAccess.P("@HAIGO_NO", haigoNo));
        }

        /// <summary>
        /// 一覧の値を反映し直した結果が、一覧の配合表単位量・使った比率と同じか調べる。違えば理由を返す（同じなら null）。
        /// 入力も結果も全部空欄なら、単位量なしの配合として登録できる。
        /// 比率がない区分は、反映しても使った比率を今の値のまま返すので、その区分の使った比率は実質比べない（単位量だけ比べる）
        /// </summary>
        internal static string? GetHaneiMachigaiRiyu(IReadOnlyList<TanniGyo> meisai)
        {
            if (meisai.All(g => g.HaigoRyo == null && g.TanniRyo == null))
            {
                return null;
            }
            string? error = HaigoHanei.Hanei(ToHaneiNyuryoku(meisai), out var kekka);
            if (error != null)
            {
                return error;
            }
            for (int i = 0; i < meisai.Count; i++)
            {
                if (meisai[i].TanniRyo != kekka[i].TanniRyo || meisai[i].KongoHiritsu != kekka[i].KongoHiritsu)
                {
                    return MSG_HANEI_MAE;
                }
            }
            return null;
        }

        /// <summary>一覧の行を反映の入力にする（今の使った比率も渡す。比率がない区分ではそのまま残す）</summary>
        internal static List<HaigoHanei.HaneiNyuryoku> ToHaneiNyuryoku(IEnumerable<TanniGyo> meisai)
        {
            return meisai.Select(g => new HaigoHanei.HaneiNyuryoku(g.BinNo, g.ZairyoKbn, g.Keta, g.Hiritsu, g.HaigoRyo, g.KongoHiritsu)).ToList();
        }

        /// <summary>
        /// 登録する（トランザクション）。配合と単位量の一覧を同じトランザクションで登録する。
        /// isShinki が true（新規）のときは追加し、配合番号がすでにあれば例外にする（既存の配合を置き換えない）。
        /// false（一覧の配合を直す）のときは、配合番号があれば更新、なければ追加。
        /// meisai が null のときは配合だけ登録する
        /// </summary>
        internal static void SaveHaigo(HaigoData data, bool isShinki, IEnumerable<TanniGyo>? meisai = null)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                bool isSonzai = DbHojo.Exists(cn, tran, "SELECT COUNT(*) FROM M_HAIGO WHERE HAIGO_NO = @HAIGO_NO",
                    DbAccess.P("@HAIGO_NO", data.HaigoNo));
                if (isShinki && isSonzai)
                {
                    throw new InvalidOperationException("配合番号 " + data.HaigoNo + " はすでに登録されています。");
                }
                string sql = isSonzai
                    ? "UPDATE M_HAIGO SET YOBIKATA = @YOBIKATA, YOBI_KYODO = @YOBI_KYODO, SLUMP = @SLUMP, " +
                      "SAIDAI_SUNPO = @SAIDAI_SUNPO, CEMENT_SHURUI = @CEMENT_SHURUI, YOSEKI_WARIMASHI = @YOSEKI_WARIMASHI, " +
                      "BIKO = @BIKO, SAIKOTSUZAI_RITSU = @SAIKOTSUZAI_RITSU WHERE HAIGO_NO = @HAIGO_NO"
                    : "INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOBI_KYODO, SLUMP, SAIDAI_SUNPO, CEMENT_SHURUI, YOSEKI_WARIMASHI, BIKO, SAIKOTSUZAI_RITSU) " +
                      "VALUES (@HAIGO_NO, @YOBIKATA, @YOBI_KYODO, @SLUMP, @SAIDAI_SUNPO, @CEMENT_SHURUI, @YOSEKI_WARIMASHI, @BIKO, @SAIKOTSUZAI_RITSU)";
                DbAccess.Execute(cn, tran, sql,
                    DbAccess.P("@HAIGO_NO", data.HaigoNo),
                    DbAccess.P("@YOBIKATA", data.Yobikata),
                    DbAccess.P("@YOBI_KYODO", data.YobiKyodo),
                    DbAccess.P("@SLUMP", data.Slump),
                    DbAccess.P("@SAIDAI_SUNPO", data.SaidaiSunpo),
                    DbAccess.P("@CEMENT_SHURUI", data.CementShurui),
                    DbAccess.P("@YOSEKI_WARIMASHI", data.YosekiWarimashi),
                    DbAccess.P("@BIKO", data.Biko),
                    DbAccess.P("@SAIKOTSUZAI_RITSU", data.SaikotsuzaiRitsu));
                if (meisai != null)
                {
                    SaveTanni(cn, tran, data.HaigoNo, meisai);
                }
            });
        }

        /// <summary>
        /// 単位量の一覧の行を登録する。入力した単位量か配合表単位量があれば追加または更新、どちらも空欄ならそのビンの行を消す。
        /// 未使用のビン（SHIYO_FLG = 0。一覧に出ないビン）の行は消す（単位量の行は使用中のビンの分だけ持つ）
        /// </summary>
        private static void SaveTanni(Microsoft.Data.Sqlite.SqliteConnection cn, Microsoft.Data.Sqlite.SqliteTransaction tran,
            string haigoNo, IEnumerable<TanniGyo> meisai)
        {
            DbAccess.Execute(cn, tran,
                "DELETE FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO AND BIN_NO IN (SELECT BIN_NO FROM M_BIN WHERE SHIYO_FLG = 0)",
                DbAccess.P("@HAIGO_NO", haigoNo));
            foreach (var gyo in meisai)
            {
                DbAccess.Execute(cn, tran, "DELETE FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO AND BIN_NO = @BIN_NO",
                    DbAccess.P("@HAIGO_NO", haigoNo), DbAccess.P("@BIN_NO", gyo.BinNo));
                if (gyo.HaigoRyo == null && gyo.TanniRyo == null)
                {
                    continue;
                }
                DbAccess.Execute(cn, tran,
                    "INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, HAIGO_RYO, TANNI_RYO, KONGO_HIRITSU) " +
                    "VALUES (@HAIGO_NO, @BIN_NO, @HAIGO_RYO, @TANNI_RYO, @KONGO_HIRITSU)",
                    DbAccess.P("@HAIGO_NO", haigoNo), DbAccess.P("@BIN_NO", gyo.BinNo), DbAccess.P("@HAIGO_RYO", gyo.HaigoRyo),
                    DbAccess.P("@TANNI_RYO", gyo.TanniRyo), DbAccess.P("@KONGO_HIRITSU", gyo.KongoHiritsu));
            }
        }

        /// <summary>
        /// 単位量の一覧で登録できない理由を返す。登録できるときは null。
        /// 出荷実績がある配合で、登録済みの配合表単位量を空欄にする行が1つでもあれば止める
        /// （配合表単位量は帳票の配合計画値に使うので、出荷実績がある配合では消せない）
        /// </summary>
        internal static string? GetTorokuFukaRiyu(string haigoNo, IEnumerable<TanniGyo> meisai)
        {
            bool isSakujoAri = meisai.Any(g => g.TanniRyo == null && DbHojo.Exists(
                "SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO AND BIN_NO = @BIN_NO AND TANNI_RYO IS NOT NULL",
                DbAccess.P("@HAIGO_NO", haigoNo), DbAccess.P("@BIN_NO", g.BinNo)));
            if (!isSakujoAri)
            {
                return null;
            }
            long jisseki = GetJissekiKensu(haigoNo);
            if (jisseki == 0)
            {
                return null;
            }
            return "登録済みの配合表単位量を空欄にすると、その単位量は削除されます。\n" +
                   "この配合は出荷実績（" + jisseki + " 件）で使われているため、配合表単位量を削除できません。\n" +
                   "（帳票の配合計画値に使います）";
        }

        /// <summary>配合を使っている出荷実績の件数</summary>
        private static long GetJissekiKensu(string haigoNo)
        {
            return DbHojo.Count("SELECT COUNT(*) FROM T_JISSEKI WHERE HAIGO_NO = @HAIGO_NO", DbAccess.P("@HAIGO_NO", haigoNo));
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 出荷予定・出荷実績で使われている配合は削除できない
        /// </summary>
        internal static string? GetSakujoFukaRiyu(string haigoNo)
        {
            long jisseki = GetJissekiKensu(haigoNo);
            if (jisseki > 0)
            {
                return "この配合は出荷実績（" + jisseki + " 件）で使われているため、削除できません。";
            }
            long yotei = DbHojo.Count("SELECT COUNT(*) FROM T_YOTEI WHERE HAIGO_NO = @HAIGO_NO",
                DbAccess.P("@HAIGO_NO", haigoNo));
            if (yotei > 0)
            {
                return "この配合は出荷予定（" + yotei + " 件）で使われているため、削除できません。";
            }
            return null;
        }

        /// <summary>
        /// 削除する。配合表単位量もいっしょに削除する（トランザクション）。
        /// 削除できるかは GetSakujoFukaRiyu で先に調べること
        /// </summary>
        internal static void DeleteHaigo(string haigoNo)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                DbAccess.Execute(cn, tran, "DELETE FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO", DbAccess.P("@HAIGO_NO", haigoNo));
                DbAccess.Execute(cn, tran, "DELETE FROM M_HAIGO WHERE HAIGO_NO = @HAIGO_NO", DbAccess.P("@HAIGO_NO", haigoNo));
            });
        }
    }
}
