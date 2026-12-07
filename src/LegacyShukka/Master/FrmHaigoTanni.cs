using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Master
{
    /// <summary>
    /// 配合表単位量マスタ。
    /// 配合番号を選ぶと、使用中（SHIYO_FLG=1）のビンを行にした一覧を出し、単位量と混合比率をまとめて登録する
    /// </summary>
    public partial class FrmHaigoTanni : Form
    {
        // 単位量の整数部の桁（小数部の桁はビンの KEIRYO_KETA）
        private const int KETA_TANNI_SEISU = 5;

        // 混合比率の桁（整数3桁、小数1桁）と上限
        private const int KETA_HIRITSU_SEISU = 3;
        private const int KETA_HIRITSU_SHOSU = 1;
        private const decimal HIRITSU_MAX = 100m;

        /// <summary>
        /// 一覧の1行分（1ビン分）の値
        /// </summary>
        internal sealed class TanniGyo
        {
            public int BinNo { get; set; }

            /// <summary>単位量（null は未登録。そのビンの行を消す）</summary>
            public decimal? TanniRyo { get; set; }

            /// <summary>骨材の混合比率（null 可）</summary>
            public decimal? KongoHiritsu { get; set; }
        }

        public FrmHaigoTanni()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
        }

        // ============================================================
        // イベント
        // ============================================================

        private void FrmHaigoTanni_Load(object? sender, EventArgs e)
        {
            try
            {
                ShokiHyoji();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "配合の一覧を読み込めませんでした。", ex);
            }
        }

        private void cboHaigoNo_SelectionChangeCommitted(object? sender, EventArgs e)
        {
            try
            {
                ShowTanni(GetSentakuHaigoNo());
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "単位量を読み込めませんでした。", ex);
            }
        }

        private void btnShinki_Click(object? sender, EventArgs e)
        {
            ClearGamen();
            cboHaigoNo.Focus();
        }

        private void btnToroku_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!GamenUtil.CheckCombo(this, cboHaigoNo, "配合番号"))
                {
                    return;
                }
                dgvTanni.EndEdit();
                if (!CheckMeisai())
                {
                    return;
                }
                string haigoNo = GetSentakuHaigoNo();
                List<TanniGyo> meisai = GetMeisai();
                string? riyu = GetTorokuFukaRiyu(haigoNo, meisai);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, "配合番号 " + haigoNo + " の単位量を登録します。よろしいですか？"))
                {
                    return;
                }
                SaveTanni(haigoNo, meisai);
                ShowTanni(haigoNo);
                GamenUtil.ShowInfo(this, "登録しました。");
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "登録できませんでした。", ex);
            }
        }

        private void btnSakujo_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!GamenUtil.CheckCombo(this, cboHaigoNo, "削除する配合番号"))
                {
                    return;
                }
                string haigoNo = GetSentakuHaigoNo();
                long kensu = GetTorokuKensu(haigoNo);
                if (kensu == 0)
                {
                    GamenUtil.ShowNyuryokuError(this, "配合番号 " + haigoNo + " の単位量は登録されていません。", cboHaigoNo);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(haigoNo);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, "配合番号 " + haigoNo + " の単位量（" + kensu + " 件）をすべて削除します。よろしいですか？", true))
                {
                    return;
                }
                DeleteTanni(haigoNo);
                ShowTanni(haigoNo);
                GamenUtil.ShowInfo(this, "削除しました。");
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "削除できませんでした。", ex);
            }
        }

        private void btnTojiru_Click(object? sender, EventArgs e)
        {
            Close();
        }

        // ============================================================
        // 画面の処理
        // ============================================================

        /// <summary>
        /// 開いたときの表示（配合のコンボボックスを作り、未選択の状態にする）
        /// </summary>
        internal void ShokiHyoji()
        {
            GamenUtil.BindCombo(cboHaigoNo, ComboList.GetHaigoList(), "HAIGO_NO", "HYOJI");
            ClearGamen();
        }

        /// <summary>
        /// 配合を選んでいない状態にする
        /// </summary>
        private void ClearGamen()
        {
            cboHaigoNo.SelectedIndex = -1;
            lblHaigoJoho.Text = "";
            dgvTanni.Rows.Clear();
        }

        /// <summary>選んでいる配合番号（未選択は空文字）</summary>
        private string GetSentakuHaigoNo()
        {
            return DbAccess.ToStr(cboHaigoNo.SelectedValue);
        }

        /// <summary>
        /// 配合番号の単位量を一覧に表示する（使用中のビンを行にする）
        /// </summary>
        internal void ShowTanni(string haigoNo)
        {
            GamenUtil.SelectCombo(cboHaigoNo, haigoNo);
            lblHaigoJoho.Text = GetHaigoJoho();
            dgvTanni.Rows.Clear();
            if (haigoNo == "")
            {
                return;
            }
            foreach (DataRow row in GetTanniIchiran(haigoNo).Rows)
            {
                AddGyo(row);
            }
            if (dgvTanni.Rows.Count > 0)
            {
                // 一覧に入ったら最初の行の単位量から入力できるようにする
                dgvTanni.CurrentCell = dgvTanni.Rows[0].Cells[colTanniRyo.Name];
            }
        }

        /// <summary>
        /// 一覧に1行（1ビン）を足す。単位量はビンの KEIRYO_KETA の桁で表示する
        /// （保存値の小数桁の方が多いときはその桁。ビンの桁を減らしても値を丸めない）
        /// </summary>
        private void AddGyo(DataRow row)
        {
            int kbn = DbAccess.ToInt(row["ZAIRYO_KBN"]) ?? 0;
            int keta = DbAccess.ToInt(row["KEIRYO_KETA"]) ?? 0;
            int idx = dgvTanni.Rows.Add(
                DbAccess.ToStr(row["BIN_NO"]),
                DbAccess.ToStr(row["ZAIRYO_MEI"]),
                kbn,
                keta,
                "",
                NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(row["KONGO_HIRITSU"]), KETA_HIRITSU_SHOSU));
            GamenUtil.SetSuchiCell(dgvTanni.Rows[idx].Cells[colTanniRyo.Name], DbAccess.ToDecimal(row["TANNI_RYO"]), keta);
            if (!ZairyoKbn.IsKotsuzai(kbn))
            {
                // 混合比率は骨材だけ入力できる
                GamenUtil.SetCellReadOnly(dgvTanni.Rows[idx].Cells[colKongoHiritsu.Name]);
            }
        }

        /// <summary>選んでいる配合の呼び方と容積割増（ラベルに出す）</summary>
        private string GetHaigoJoho()
        {
            if (cboHaigoNo.SelectedItem is not DataRowView drv)
            {
                return "";
            }
            return "呼び方: " + DbAccess.ToStr(drv["YOBIKATA"]) +
                   "　　容積割増: " + NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["YOSEKI_WARIMASHI"]), 3);
        }

        /// <summary>
        /// 一覧の入力チェック。エラーならメッセージを出してそのセルにフォーカスを移し、false を返す
        /// </summary>
        private bool CheckMeisai()
        {
            for (int i = 0; i < dgvTanni.Rows.Count; i++)
            {
                string? msg = GetGyoError(i, out string colName);
                if (msg != null)
                {
                    return CellError(msg, i, colName);
                }
            }
            return true;
        }

        /// <summary>
        /// 1行分の入力チェック。エラーならメッセージを返し、colName にフォーカスを移す列を入れる（問題なければ null）
        /// </summary>
        internal string? GetGyoError(int rowIndex, out string colName)
        {
            var row = dgvTanni.Rows[rowIndex];
            string zairyo = DbAccess.ToStr(row.Cells[colZairyoMei.Name].Value);
            int keta = Convert.ToInt32(row.Cells[colKeiryoKeta.Name].Value);
            string tanni = DbAccess.ToStr(row.Cells[colTanniRyo.Name].Value).Trim();
            string hiritsu = DbAccess.ToStr(row.Cells[colKongoHiritsu.Name].Value).Trim();

            colName = colTanniRyo.Name;
            // 変更していない登録済みの値は、表示した桁まで許す
            int kyoyoKeta = GamenUtil.GetKyoyoShosuKeta(row.Cells[colTanniRyo.Name], tanni, keta);
            if (tanni != "" && !NyuryokuCheck.IsSuchi(tanni, KETA_TANNI_SEISU, kyoyoKeta))
            {
                return zairyo + "の単位量は" + GamenUtil.SuchiKetaSetsumei(KETA_TANNI_SEISU, keta) + "で入力してください。";
            }
            if (hiritsu == "")
            {
                return null;
            }
            if (tanni == "")
            {
                return zairyo + "の混合比率を入れるときは、単位量も入力してください。";
            }
            colName = colKongoHiritsu.Name;
            if (!NyuryokuCheck.IsSuchi(hiritsu, KETA_HIRITSU_SEISU, KETA_HIRITSU_SHOSU) || NyuryokuCheck.ToDecimal(hiritsu) > HIRITSU_MAX)
            {
                return zairyo + "の混合比率は 0～100 の数値（小数 1 桁以内）で入力してください。";
            }
            return null;
        }

        /// <summary>セルの入力エラーを出して、そのセルにフォーカスを移す。常に false</summary>
        private bool CellError(string msg, int rowIndex, string colName)
        {
            GamenUtil.ShowNyuryokuError(this, msg, null);
            GamenUtil.FocusCell(dgvTanni, rowIndex, colName);
            return false;
        }

        /// <summary>
        /// 一覧の値を取り出す（チェック済みであること）
        /// </summary>
        internal List<TanniGyo> GetMeisai()
        {
            var list = new List<TanniGyo>();
            foreach (DataGridViewRow row in dgvTanni.Rows)
            {
                list.Add(new TanniGyo
                {
                    BinNo = Convert.ToInt32(row.Cells[colBinNo.Name].Value),
                    TanniRyo = NyuryokuCheck.ToDecimalOrNull(DbAccess.ToStr(row.Cells[colTanniRyo.Name].Value)),
                    KongoHiritsu = NyuryokuCheck.ToDecimalOrNull(DbAccess.ToStr(row.Cells[colKongoHiritsu.Name].Value)),
                });
            }
            return list;
        }

        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

        /// <summary>
        /// 使用中のビンと、その配合の単位量・混合比率（未登録は NULL）。
        /// 配合表の順（セメント→混和材→水→細骨材→粗骨材→混和剤＝材料区分の順）で、区分の中はビン番号順
        /// </summary>
        internal static DataTable GetTanniIchiran(string haigoNo)
        {
            return DbAccess.Query(
                "SELECT B.BIN_NO, B.ZAIRYO_MEI, B.ZAIRYO_KBN, B.KEIRYO_KETA, T.TANNI_RYO, T.KONGO_HIRITSU " +
                "FROM M_BIN B " +
                "LEFT JOIN M_HAIGO_TANNI T ON T.BIN_NO = B.BIN_NO AND T.HAIGO_NO = @HAIGO_NO " +
                "WHERE B.SHIYO_FLG = 1 " +
                "ORDER BY B.ZAIRYO_KBN, B.BIN_NO",
                DbAccess.P("@HAIGO_NO", haigoNo));
        }

        /// <summary>配合の単位量の登録件数</summary>
        internal static long GetTorokuKensu(string haigoNo)
        {
            return DbHojo.Count("SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO", DbAccess.P("@HAIGO_NO", haigoNo));
        }

        /// <summary>
        /// 一覧の行をまとめて登録する（トランザクション）。
        /// 単位量があれば追加または更新、単位量が空欄（null）ならそのビンの行を消す。
        /// 一覧に出ていないビン（未使用のビン）の行は変えない
        /// </summary>
        internal static void SaveTanni(string haigoNo, IEnumerable<TanniGyo> gyoList)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                foreach (var gyo in gyoList)
                {
                    DbAccess.Execute(cn, tran, "DELETE FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO AND BIN_NO = @BIN_NO",
                        DbAccess.P("@HAIGO_NO", haigoNo), DbAccess.P("@BIN_NO", gyo.BinNo));
                    if (gyo.TanniRyo == null)
                    {
                        continue;
                    }
                    DbAccess.Execute(cn, tran,
                        "INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES (@HAIGO_NO, @BIN_NO, @TANNI_RYO, @KONGO_HIRITSU)",
                        DbAccess.P("@HAIGO_NO", haigoNo), DbAccess.P("@BIN_NO", gyo.BinNo),
                        DbAccess.P("@TANNI_RYO", gyo.TanniRyo), DbAccess.P("@KONGO_HIRITSU", gyo.KongoHiritsu));
                }
            });
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 出荷実績がある配合の単位量は、帳票の配合計画値に使うので削除できない
        /// </summary>
        internal static string? GetSakujoFukaRiyu(string haigoNo)
        {
            long jisseki = DbHojo.Count("SELECT COUNT(*) FROM T_JISSEKI WHERE HAIGO_NO = @HAIGO_NO", DbAccess.P("@HAIGO_NO", haigoNo));
            if (jisseki > 0)
            {
                return "この配合は出荷実績（" + jisseki + " 件）で使われているため、単位量を削除できません。\n" +
                       "（帳票の配合計画値に使います）";
            }
            return null;
        }

        /// <summary>
        /// 一覧の行で登録できない理由を返す。登録できるときは null。
        /// 単位量を空欄にした行は登録で削除になるので、登録済みの単位量を空欄にする行が1つでもあれば、
        /// 「削除」ボタンと同じ理由（出荷実績がある配合は削除できない）で止める
        /// </summary>
        internal static string? GetTorokuFukaRiyu(string haigoNo, IEnumerable<TanniGyo> gyoList)
        {
            bool isSakujoAri = gyoList.Any(g => g.TanniRyo == null && DbHojo.Exists(
                "SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO AND BIN_NO = @BIN_NO",
                DbAccess.P("@HAIGO_NO", haigoNo), DbAccess.P("@BIN_NO", g.BinNo)));
            if (!isSakujoAri)
            {
                return null;
            }
            string? riyu = GetSakujoFukaRiyu(haigoNo);
            return riyu == null ? null : "登録済みの単位量を空欄にすると、その単位量は削除されます。\n" + riyu;
        }

        /// <summary>配合の単位量をすべて削除する（削除できるかは GetSakujoFukaRiyu で先に調べること）</summary>
        internal static void DeleteTanni(string haigoNo)
        {
            DbAccess.Execute("DELETE FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO", DbAccess.P("@HAIGO_NO", haigoNo));
        }
    }
}
