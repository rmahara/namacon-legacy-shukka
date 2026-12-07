using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 出荷予定
    /// </summary>
    public partial class FrmYotei : Form
    {
        // 予定数量の桁（整数3桁、小数2桁。m³）
        private const int KETA_SURYO_SEISU = 3;
        private const int KETA_SURYO_SHOSU = 2;

        // 備考の桁数
        private const int KETA_BIKO = 200;

        // 契約コード・配合番号の入力欄とコンボボックスの連動
        private readonly CodeComboRendo _keiyakuRendo;
        private readonly CodeComboRendo _haigoRendo;

        /// <summary>
        /// 出荷予定の1件分の値
        /// </summary>
        internal sealed class YoteiData
        {
            /// <summary>予定番号（null は新規。登録時に自動で振る）</summary>
            public int? YoteiNo { get; set; }
            public string ShukkaBi { get; set; } = "";
            public string KeiyakuCd { get; set; } = "";
            public string HaigoNo { get; set; } = "";
            public decimal YoteiSuryo { get; set; }
            public string KaishiJikoku { get; set; } = "";
            public string Biko { get; set; } = "";
        }

        public FrmYotei()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            dgvIchiran.AutoGenerateColumns = false;
            _keiyakuRendo = new CodeComboRendo(txtKeiyakuCd, cboKeiyaku, "契約コード");
            _haigoRendo = new CodeComboRendo(txtHaigoNo, cboHaigo, "配合番号");
        }

        // ============================================================
        // イベント
        // ============================================================

        private void FrmYotei_Load(object? sender, EventArgs e)
        {
            try
            {
                ShokiHyoji();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "出荷予定の一覧を読み込めませんでした。", ex);
            }
        }

        private void FrmYotei_Shown(object? sender, EventArgs e)
        {
            // 開いた直後は一覧を選んでいない状態にする（新規入力の状態）
            dgvIchiran.ClearSelection();
            txtShukkaBi.Focus();
        }

        private void dgvIchiran_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                ShowSentakuGyo();
            }
        }

        private void dgvIchiran_SelectionChanged(object? sender, EventArgs e)
        {
            // キーボードで行を移したときだけ表示する
            if (dgvIchiran.Focused)
            {
                ShowSentakuGyo();
            }
        }

        private void btnShinki_Click(object? sender, EventArgs e)
        {
            ShowShinki();
            txtShukkaBi.Focus();
        }

        private void btnToroku_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!InputCheck())
                {
                    return;
                }
                var data = GetInputData();
                bool isKoshin = data.YoteiNo.HasValue && IsSonzai(data.YoteiNo.Value);
                string msg = isKoshin ? "予定番号 " + data.YoteiNo + " を更新します。よろしいですか？" : "出荷予定を追加します。よろしいですか？";
                if (!GamenUtil.Confirm(this, msg))
                {
                    return;
                }
                int yoteiNo = SaveYotei(data);
                ShowIchiran(yoteiNo.ToString());
                txtYoteiNo.Text = yoteiNo.ToString();
                GamenUtil.ShowInfo(this, "登録しました（予定番号 " + yoteiNo + "）。");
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
                int? yoteiNo = NyuryokuCheck.ToIntOrNull(txtYoteiNo.Text);
                if (yoteiNo == null || !IsSonzai(yoteiNo.Value))
                {
                    GamenUtil.ShowNyuryokuError(this, "削除する出荷予定を一覧から選んでください。", dgvIchiran);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(yoteiNo.Value);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, "予定番号 " + yoteiNo + " を削除します。よろしいですか？", true))
                {
                    return;
                }
                DeleteYotei(yoteiNo.Value);
                ShowIchiran("");
                ClearInput();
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
        /// 開いたときの表示（コンボボックスと一覧を作り、新規入力の状態にする）
        /// </summary>
        internal void ShokiHyoji()
        {
            GamenUtil.BindCombo(cboKeiyaku, ComboList.GetKeiyakuList(), "KEIYAKU_CD", "HYOJI");
            GamenUtil.BindCombo(cboHaigo, ComboList.GetHaigoList(), "HAIGO_NO", "HYOJI");
            ShowIchiran("");
            ClearInput();
        }

        /// <summary>
        /// 一覧を表示する。sentakuNo があればその行を選ぶ
        /// </summary>
        internal void ShowIchiran(string sentakuNo)
        {
            dgvIchiran.DataSource = GetIchiran();
            GamenUtil.SelectIchiranRow(dgvIchiran, colYoteiNo.Name, sentakuNo);
        }

        /// <summary>
        /// 一覧の予定番号の行を選んで、入力欄に表示する（一覧にないときは何もしない）
        /// </summary>
        internal void SelectYotei(string yoteiNo)
        {
            GamenUtil.SelectIchiranRow(dgvIchiran, colYoteiNo.Name, yoteiNo);
            ShowSentakuGyo();
        }

        /// <summary>
        /// 新規入力の状態にする（「新規」を押したとき）
        /// </summary>
        internal void ShowShinki()
        {
            ClearInput();
            dgvIchiran.ClearSelection();
        }

        /// <summary>
        /// 入力欄を空にして、新規入力の状態にする
        /// </summary>
        private void ClearInput()
        {
            txtYoteiNo.Text = "";
            txtShukkaBi.Text = "";
            _keiyakuRendo.Clear();
            _haigoRendo.Clear();
            txtYoteiSuryo.Text = "";
            txtKaishiJikoku.Text = "";
            txtBiko.Text = "";
        }

        /// <summary>
        /// 一覧で選んだ行を入力欄に表示する
        /// </summary>
        private void ShowSentakuGyo()
        {
            if (dgvIchiran.SelectedRows.Count == 0 || dgvIchiran.SelectedRows[0].DataBoundItem is not DataRowView drv)
            {
                return;
            }
            txtYoteiNo.Text = DbAccess.ToStr(drv["YOTEI_NO"]);
            txtShukkaBi.Text = DbAccess.ToStr(drv["SHUKKA_BI"]);
            _keiyakuRendo.SetCode(DbAccess.ToStr(drv["KEIYAKU_CD"]));
            _haigoRendo.SetCode(DbAccess.ToStr(drv["HAIGO_NO"]));
            txtYoteiSuryo.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["YOTEI_SURYO"]), KETA_SURYO_SHOSU);
            txtKaishiJikoku.Text = DbAccess.ToStr(drv["KAISHI_JIKOKU"]);
            txtBiko.Text = DbAccess.ToStr(drv["BIKO"]);
        }

        /// <summary>
        /// 入力チェック。エラーならメッセージを出してその欄にフォーカスを移し、false を返す
        /// </summary>
        private bool InputCheck()
        {
            return GamenUtil.CheckDate(this, txtShukkaBi, "出荷日", true)
                && _keiyakuRendo.Check(this)
                && _haigoRendo.Check(this)
                && CheckYoteiSuryo()
                && GamenUtil.CheckTime(this, txtKaishiJikoku, "開始時刻", true)
                && GamenUtil.CheckMojiretsu(this, txtBiko, "備考", false, KETA_BIKO);
        }

        /// <summary>予定数量のチェック（0 より大きい）</summary>
        private bool CheckYoteiSuryo()
        {
            if (!GamenUtil.CheckSuchi(this, txtYoteiSuryo, "予定数量", true, KETA_SURYO_SEISU, KETA_SURYO_SHOSU))
            {
                return false;
            }
            if (NyuryokuCheck.ToDecimal(txtYoteiSuryo.Text) <= 0)
            {
                return GamenUtil.ShowNyuryokuError(this, "予定数量は 0 より大きい値を入力してください。", txtYoteiSuryo);
            }
            return true;
        }

        /// <summary>
        /// 入力欄の値を取り出す
        /// </summary>
        private YoteiData GetInputData()
        {
            return new YoteiData
            {
                YoteiNo = NyuryokuCheck.ToIntOrNull(txtYoteiNo.Text),
                ShukkaBi = txtShukkaBi.Text.Trim(),
                KeiyakuCd = _keiyakuRendo.Code,
                HaigoNo = _haigoRendo.Code,
                YoteiSuryo = NyuryokuCheck.ToDecimal(txtYoteiSuryo.Text),
                KaishiJikoku = txtKaishiJikoku.Text.Trim(),
                Biko = txtBiko.Text.Trim(),
            };
        }

        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

        /// <summary>一覧のデータ（出荷日・開始時刻・予定番号の順）。現場名と呼び方を付ける</summary>
        internal static DataTable GetIchiran()
        {
            // 小数の列（TEXT）は一覧の書式（0.00）が効くよう decimal の列にする
            return DbAccess.ToSuchiRetsu(DbAccess.Query(
                "SELECT Y.YOTEI_NO, Y.SHUKKA_BI, Y.KAISHI_JIKOKU, Y.KEIYAKU_CD, K.GENBA_MEI, Y.HAIGO_NO, H.YOBIKATA, " +
                "Y.YOTEI_SURYO, Y.BIKO " +
                "FROM T_YOTEI Y " +
                "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = Y.KEIYAKU_CD " +
                "LEFT JOIN M_HAIGO H ON H.HAIGO_NO = Y.HAIGO_NO " +
                "ORDER BY Y.SHUKKA_BI, Y.KAISHI_JIKOKU, Y.YOTEI_NO"), "YOTEI_SURYO");
        }

        /// <summary>予定番号が登録済みか</summary>
        internal static bool IsSonzai(int yoteiNo)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM T_YOTEI WHERE YOTEI_NO = @YOTEI_NO", DbAccess.P("@YOTEI_NO", yoteiNo));
        }

        /// <summary>
        /// 登録する。予定番号があれば更新、なければ追加（予定番号は自動で振る）。登録した予定番号を返す
        /// </summary>
        internal static int SaveYotei(YoteiData data)
        {
            if (data.YoteiNo.HasValue && IsSonzai(data.YoteiNo.Value))
            {
                DbAccess.Execute(
                    "UPDATE T_YOTEI SET SHUKKA_BI = @SHUKKA_BI, KEIYAKU_CD = @KEIYAKU_CD, HAIGO_NO = @HAIGO_NO, " +
                    "YOTEI_SURYO = @YOTEI_SURYO, KAISHI_JIKOKU = @KAISHI_JIKOKU, BIKO = @BIKO WHERE YOTEI_NO = @YOTEI_NO",
                    DbAccess.P("@YOTEI_NO", data.YoteiNo.Value), DbAccess.P("@SHUKKA_BI", data.ShukkaBi),
                    DbAccess.P("@KEIYAKU_CD", data.KeiyakuCd), DbAccess.P("@HAIGO_NO", data.HaigoNo),
                    DbAccess.P("@YOTEI_SURYO", data.YoteiSuryo), DbAccess.P("@KAISHI_JIKOKU", data.KaishiJikoku),
                    DbAccess.P("@BIKO", data.Biko));
                return data.YoteiNo.Value;
            }

            int newNo = 0;
            DbAccess.RunInTransaction((cn, tran) =>
            {
                DbAccess.Execute(cn, tran,
                    "INSERT INTO T_YOTEI (SHUKKA_BI, KEIYAKU_CD, HAIGO_NO, YOTEI_SURYO, KAISHI_JIKOKU, BIKO) " +
                    "VALUES (@SHUKKA_BI, @KEIYAKU_CD, @HAIGO_NO, @YOTEI_SURYO, @KAISHI_JIKOKU, @BIKO)",
                    DbAccess.P("@SHUKKA_BI", data.ShukkaBi), DbAccess.P("@KEIYAKU_CD", data.KeiyakuCd),
                    DbAccess.P("@HAIGO_NO", data.HaigoNo), DbAccess.P("@YOTEI_SURYO", data.YoteiSuryo),
                    DbAccess.P("@KAISHI_JIKOKU", data.KaishiJikoku), DbAccess.P("@BIKO", data.Biko));
                // 同じ接続で、いま振られた予定番号を取る
                newNo = Convert.ToInt32(DbAccess.Scalar(cn, tran, "SELECT last_insert_rowid()"));
            });
            return newNo;
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 出荷実績で使われている予定は削除できない
        /// </summary>
        internal static string? GetSakujoFukaRiyu(int yoteiNo)
        {
            long jisseki = DbHojo.Count("SELECT COUNT(*) FROM T_JISSEKI WHERE YOTEI_NO = @YOTEI_NO", DbAccess.P("@YOTEI_NO", yoteiNo));
            if (jisseki > 0)
            {
                return "この予定は出荷実績（" + jisseki + " 件）で使われているため、削除できません。";
            }
            return null;
        }

        /// <summary>削除する（削除できるかは GetSakujoFukaRiyu で先に調べること）</summary>
        internal static void DeleteYotei(int yoteiNo)
        {
            DbAccess.Execute("DELETE FROM T_YOTEI WHERE YOTEI_NO = @YOTEI_NO", DbAccess.P("@YOTEI_NO", yoteiNo));
        }
    }
}
