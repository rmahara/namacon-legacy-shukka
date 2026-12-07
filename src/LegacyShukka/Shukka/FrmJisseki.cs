using System.Data;
using LegacyShukka.Common;
using LegacyShukka.Report;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 出荷実績。
    /// 出荷日を選ぶ → その日の伝票を発時刻順に一覧 → 行を選んで直すか「新規」で追加する
    /// </summary>
    public partial class FrmJisseki : Form
    {
        /// <summary>出荷日を画面の処理で変えている間は true（日付を変えたときの再表示をしない）</summary>
        private bool _isHizukeSettei;

        /// <summary>新規の伝票を入力しているときは true（一覧の伝票を表示しているときは false）</summary>
        private bool _isShinki;

        /// <summary>新規の伝票を入力している状態か（テストで使う）</summary>
        internal bool IsShinki => _isShinki;

        // 入力欄の桁数
        private const int KETA_SHUKKA_NO = 10;
        private const int KETA_SHA_BAN = 10;
        private const int KETA_RUIKEI_DAISU = 4;

        // 製造量の桁（整数2桁、小数2桁。m³）
        private const int KETA_SEIZO_SEISU = 2;
        private const int KETA_SEIZO_SHOSU = 2;

        // 契約コード・配合番号の入力欄とコンボボックスの連動
        private readonly CodeComboRendo _keiyakuRendo;
        private readonly CodeComboRendo _haigoRendo;

        /// <summary>
        /// 出荷実績の1件分の値
        /// </summary>
        internal sealed class JissekiData
        {
            public string ShukkaNo { get; set; } = "";
            public string ShukkaBi { get; set; } = "";

            /// <summary>予定番号（null は予定なし）</summary>
            public int? YoteiNo { get; set; }
            public string KeiyakuCd { get; set; } = "";
            public string HaigoNo { get; set; } = "";
            public string ShaBan { get; set; } = "";
            public decimal SeizoRyo { get; set; }
            public int RuikeiDaisu { get; set; }
            public string HatsuJikoku { get; set; } = "";
        }

        public FrmJisseki()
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

        private void FrmJisseki_Load(object? sender, EventArgs e)
        {
            try
            {
                ShokiHyoji();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "出荷実績の一覧を読み込めませんでした。", ex);
            }
        }

        private void FrmJisseki_Shown(object? sender, EventArgs e)
        {
            // 開いた直後は一覧を選んでいない状態にする（新規入力の状態）
            dgvIchiran.ClearSelection();
            txtShukkaNo.Focus();
        }

        private void dtpShukkaBi_ValueChanged(object? sender, EventArgs e)
        {
            if (_isHizukeSettei)
            {
                return;
            }
            try
            {
                ShowShukkaBi(dtpShukkaBi.Value.Date);
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "出荷実績の一覧を読み込めませんでした。", ex);
            }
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

        private void cboYoteiNo_SelectionChangeCommitted(object? sender, EventArgs e)
        {
            // 予定を選んだら、出荷日・契約・配合を引き継ぐ
            if (cboYoteiNo.SelectedItem is not DataRowView drv || DbAccess.ToStr(drv["YOTEI_NO"]) == "")
            {
                return;
            }
            txtShukkaBi.Text = DbAccess.ToStr(drv["SHUKKA_BI"]);
            _keiyakuRendo.SetCode(DbAccess.ToStr(drv["KEIYAKU_CD"]));
            _haigoRendo.SetCode(DbAccess.ToStr(drv["HAIGO_NO"]));
        }

        private void btnShinki_Click(object? sender, EventArgs e)
        {
            ShowShinki();
            txtShukkaNo.Focus();
        }

        private void btnNonyusho_Click(object? sender, EventArgs e)
        {
            // 一覧で選んでいる伝票の納入書をプレビューする（設計書 7-2）
            string? shukkaNo = GetNonyushoTaishoNo();
            if (shukkaNo == null)
            {
                GamenUtil.ShowNyuryokuError(this, "納入書を出す伝票を一覧から選んでください。", dgvIchiran);
                return;
            }
            using var frm = new FrmNonyushoPreview(shukkaNo);
            frm.ShowDialog(this);
        }

        private void btnToroku_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!InputCheck() || !CheckShinkiJufuku() || !CheckRuikeiBatchJufuku())
                {
                    return;
                }
                var data = GetInputData();
                // 新規か更新かは画面の状態で決める（存在チェックだけで決めると、ほかの日の伝票を上書きする）
                string msg = _isShinki
                    ? "出荷No " + data.ShukkaNo + " を追加します。よろしいですか？"
                    : "出荷No " + data.ShukkaNo + " を更新します。よろしいですか？";
                if (!GamenUtil.Confirm(this, msg))
                {
                    return;
                }
                SaveJisseki(data, _isShinki);
                // 登録した伝票を表示している状態（更新）にする
                _isShinki = false;
                txtShukkaNo.ReadOnly = true;
                // 出荷日を変えたときは、その日の一覧に移って選ぶ
                ShowIchiran(GamenUtil.ToHizuke(data.ShukkaBi) ?? dtpShukkaBi.Value.Date, data.ShukkaNo);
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
                string shukkaNo = txtShukkaNo.Text.Trim();
                if (shukkaNo == "" || !IsSonzai(shukkaNo))
                {
                    GamenUtil.ShowNyuryokuError(this, "削除する出荷実績を一覧から選んでください。", dgvIchiran);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(shukkaNo);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, "出荷No " + shukkaNo + " を削除します。よろしいですか？", true))
                {
                    return;
                }
                DeleteJisseki(shukkaNo);
                ShowShukkaBi(dtpShukkaBi.Value.Date);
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
        /// 開いたときの表示（コンボボックスを作り、実績がある最新の日の一覧を出して、新規入力の状態にする）
        /// </summary>
        internal void ShokiHyoji()
        {
            GamenUtil.BindCombo(cboYoteiNo, GetYoteiList(), "YOTEI_NO", "HYOJI");
            GamenUtil.BindCombo(cboKeiyaku, ComboList.GetKeiyakuList(), "KEIYAKU_CD", "HYOJI");
            GamenUtil.BindCombo(cboHaigo, ComboList.GetHaigoList(), "HAIGO_NO", "HYOJI");
            ShowShukkaBi(GamenUtil.ToHizuke(GetSaishinShukkaBi()) ?? DateTime.Today);
        }

        /// <summary>
        /// 出荷日の一覧を出して、新規入力の状態にする（日付を変えたとき、削除したとき）
        /// </summary>
        internal void ShowShukkaBi(DateTime shukkaBi)
        {
            ShowIchiran(shukkaBi, "");
            ClearInput();
        }

        /// <summary>
        /// 出荷日を shukkaBi にして、その日の一覧を表示する。sentakuNo があればその行を選ぶ
        /// </summary>
        private void ShowIchiran(DateTime shukkaBi, string sentakuNo)
        {
            _isHizukeSettei = true;
            try
            {
                GamenUtil.SetHizuke(dtpShukkaBi, shukkaBi);
            }
            finally
            {
                _isHizukeSettei = false;
            }
            dgvIchiran.DataSource = GetIchiran(GetSentakuShukkaBi());
            GamenUtil.SelectIchiranRow(dgvIchiran, colShukkaNo.Name, sentakuNo);
        }

        /// <summary>選んでいる出荷日（yyyy-MM-dd）</summary>
        private string GetSentakuShukkaBi()
        {
            return GamenUtil.ToHizukeMojiretsu(dtpShukkaBi.Value);
        }

        /// <summary>
        /// 一覧の出荷No の行を選んで、入力欄に表示する（その日の一覧にないときは何もしない）
        /// </summary>
        internal void SelectShukka(string shukkaNo)
        {
            GamenUtil.SelectIchiranRow(dgvIchiran, colShukkaNo.Name, shukkaNo);
            ShowSentakuGyo();
        }

        /// <summary>
        /// 納入書の対象（一覧で選んでいる伝票の出荷No）。選んでいなければ null
        /// </summary>
        internal string? GetNonyushoTaishoNo()
        {
            if (dgvIchiran.SelectedRows.Count == 0 || dgvIchiran.SelectedRows[0].DataBoundItem is not DataRowView drv)
            {
                return null;
            }
            string shukkaNo = DbAccess.ToStr(drv["SHUKKA_NO"]);
            return shukkaNo == "" ? null : shukkaNo;
        }

        /// <summary>
        /// 新規入力の状態にする。出荷日は選んでいる出荷日から始める
        /// </summary>
        internal void ShowShinki()
        {
            ClearInput();
            dgvIchiran.ClearSelection();
        }

        /// <summary>
        /// 入力欄を空にして、新規入力の状態にする（出荷日は選んでいる出荷日）
        /// </summary>
        private void ClearInput()
        {
            _isShinki = true;
            txtShukkaNo.ReadOnly = false;
            txtShukkaNo.Text = "";
            cboYoteiNo.SelectedIndex = -1;
            txtShukkaBi.Text = GetSentakuShukkaBi();
            _keiyakuRendo.Clear();
            _haigoRendo.Clear();
            txtShaBan.Text = "";
            txtSeizoRyo.Text = "";
            txtRuikeiDaisu.Text = "";
            txtHatsuJikoku.Text = "";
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
            _isShinki = false;
            txtShukkaNo.Text = DbAccess.ToStr(drv["SHUKKA_NO"]);
            txtShukkaNo.ReadOnly = true;
            GamenUtil.SelectCombo(cboYoteiNo, DbAccess.ToStr(drv["YOTEI_NO"]));
            txtShukkaBi.Text = DbAccess.ToStr(drv["SHUKKA_BI"]);
            _keiyakuRendo.SetCode(DbAccess.ToStr(drv["KEIYAKU_CD"]));
            _haigoRendo.SetCode(DbAccess.ToStr(drv["HAIGO_NO"]));
            txtShaBan.Text = DbAccess.ToStr(drv["SHA_BAN"]);
            txtSeizoRyo.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["SEIZO_RYO"]), KETA_SEIZO_SHOSU);
            txtRuikeiDaisu.Text = DbAccess.ToStr(drv["RUIKEI_DAISU"]);
            txtHatsuJikoku.Text = DbAccess.ToStr(drv["HATSU_JIKOKU"]);
        }

        /// <summary>
        /// 入力チェック。エラーならメッセージを出してその欄にフォーカスを移し、false を返す
        /// </summary>
        private bool InputCheck()
        {
            return GamenUtil.CheckCode(this, txtShukkaNo, "出荷No", KETA_SHUKKA_NO)
                && GamenUtil.CheckDate(this, txtShukkaBi, "出荷日", true)
                && _keiyakuRendo.Check(this)
                && _haigoRendo.Check(this)
                && GamenUtil.CheckMojiretsu(this, txtShaBan, "車番", true, KETA_SHA_BAN)
                && CheckSeizoRyo()
                && CheckRuikeiDaisu()
                && GamenUtil.CheckTime(this, txtHatsuJikoku, "発時刻", true);
        }

        /// <summary>
        /// 新規のとき、出荷No がまだ登録されていないかのチェック
        /// （画面に出ていないほかの日の伝票を、新規のつもりで丸ごと置き換えない）
        /// </summary>
        private bool CheckShinkiJufuku()
        {
            string shukkaNo = txtShukkaNo.Text.Trim();
            if (!_isShinki || !IsSonzai(shukkaNo))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "出荷No " + shukkaNo + " はすでに登録されています（出荷日 " + GetShukkaBi(shukkaNo) + "）。\n" +
                "その伝票を直すときは、出荷日を選んで一覧から伝票を選んでください。", txtShukkaNo);
        }

        /// <summary>
        /// 出荷日を変えるとき、動荷重の当日累計バッチ数がその日のほかの伝票と重ならないかのチェック
        /// （当日累計バッチ数は1日の通し番号なので、同じ出荷日の中で重複させない。バッチ数は伝票の中の番号なので調べない）。
        /// DB にある今の出荷日と入力した出荷日が同じときは調べない（GetJufukuRuikeiBatchNo が空を返す）
        /// </summary>
        private bool CheckRuikeiBatchJufuku()
        {
            string shukkaNo = txtShukkaNo.Text.Trim();
            string shukkaBi = txtShukkaBi.Text.Trim();
            var jufuku = GetJufukuRuikeiBatchNo(shukkaNo, shukkaBi);
            if (jufuku.Count == 0)
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "出荷日を " + shukkaBi + " にすると、この出荷実績の動荷重の当日累計バッチ数 " + string.Join("、", jufuku) +
                " が、その日のほかの出荷実績の当日累計バッチ数と重なります。\n" +
                "当日累計バッチ数は1日の通し番号のため、出荷日を変えられません。" +
                "先に「動荷重（表面水含む）」の画面で当日累計バッチ数を直してください。", txtShukkaBi);
        }

        /// <summary>製造量のチェック。単位量の計算で割る数に使うので 0 は不可</summary>
        private bool CheckSeizoRyo()
        {
            if (!GamenUtil.CheckSuchi(this, txtSeizoRyo, "製造量", true, KETA_SEIZO_SEISU, KETA_SEIZO_SHOSU))
            {
                return false;
            }
            if (NyuryokuCheck.ToDecimal(txtSeizoRyo.Text) <= 0)
            {
                return GamenUtil.ShowNyuryokuError(this, "製造量は 0 より大きい値を入力してください。", txtSeizoRyo);
            }
            return true;
        }

        /// <summary>累計台数のチェック（1 以上）</summary>
        private bool CheckRuikeiDaisu()
        {
            if (!GamenUtil.CheckSuchi(this, txtRuikeiDaisu, "累計台数", true, KETA_RUIKEI_DAISU, 0))
            {
                return false;
            }
            if (NyuryokuCheck.ToInt(txtRuikeiDaisu.Text) < 1)
            {
                return GamenUtil.ShowNyuryokuError(this, "累計台数は 1 以上を入力してください。", txtRuikeiDaisu);
            }
            return true;
        }

        /// <summary>
        /// 入力欄の値を取り出す
        /// </summary>
        private JissekiData GetInputData()
        {
            return new JissekiData
            {
                ShukkaNo = txtShukkaNo.Text.Trim(),
                ShukkaBi = txtShukkaBi.Text.Trim(),
                YoteiNo = NyuryokuCheck.ToIntOrNull(DbAccess.ToStr(cboYoteiNo.SelectedValue)),
                KeiyakuCd = _keiyakuRendo.Code,
                HaigoNo = _haigoRendo.Code,
                ShaBan = txtShaBan.Text.Trim(),
                SeizoRyo = NyuryokuCheck.ToDecimal(txtSeizoRyo.Text),
                RuikeiDaisu = NyuryokuCheck.ToInt(txtRuikeiDaisu.Text),
                HatsuJikoku = txtHatsuJikoku.Text.Trim(),
            };
        }

        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

        /// <summary>
        /// 予定のコンボボックス用の一覧。先頭は「予定なし」（YOTEI_NO が空文字）。
        /// 選んだときに引き継ぐ出荷日・契約・配合も持つ
        /// </summary>
        internal static DataTable GetYoteiList()
        {
            var src = DbAccess.Query(
                "SELECT Y.YOTEI_NO, Y.SHUKKA_BI, Y.KEIYAKU_CD, K.GENBA_MEI, Y.HAIGO_NO " +
                "FROM T_YOTEI Y LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = Y.KEIYAKU_CD " +
                "ORDER BY Y.SHUKKA_BI, Y.YOTEI_NO");
            var dt = new DataTable();
            dt.Columns.Add("YOTEI_NO", typeof(string));
            dt.Columns.Add("HYOJI", typeof(string));
            dt.Columns.Add("SHUKKA_BI", typeof(string));
            dt.Columns.Add("KEIYAKU_CD", typeof(string));
            dt.Columns.Add("HAIGO_NO", typeof(string));
            dt.Rows.Add("", "（予定なし）", "", "", "");
            foreach (DataRow r in src.Rows)
            {
                string no = DbAccess.ToStr(r["YOTEI_NO"]);
                string hyoji = no + "　" + DbAccess.ToStr(r["SHUKKA_BI"]) + "　" + DbAccess.ToStr(r["KEIYAKU_CD"]) + " " +
                               DbAccess.ToStr(r["GENBA_MEI"]) + "　" + DbAccess.ToStr(r["HAIGO_NO"]);
                dt.Rows.Add(no, hyoji, DbAccess.ToStr(r["SHUKKA_BI"]), DbAccess.ToStr(r["KEIYAKU_CD"]), DbAccess.ToStr(r["HAIGO_NO"]));
            }
            return dt;
        }

        /// <summary>
        /// 一覧のデータ。出荷日（yyyy-MM-dd）の伝票を発時刻順（同じ時刻は出荷No順）に返す。施工者名・現場名を付ける
        /// </summary>
        internal static DataTable GetIchiran(string shukkaBi)
        {
            // 小数の列（TEXT）は一覧の書式（0.00）が効くよう decimal の列にする
            return DbAccess.ToSuchiRetsu(DbAccess.Query(
                "SELECT J.SHUKKA_NO, J.SHUKKA_BI, J.YOTEI_NO, J.KEIYAKU_CD, K.SEKOSHA_MEI, K.GENBA_MEI, J.HAIGO_NO, J.SHA_BAN, " +
                "J.SEIZO_RYO, J.RUIKEI_DAISU, J.HATSU_JIKOKU " +
                "FROM T_JISSEKI J LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
                "WHERE J.SHUKKA_BI = @SHUKKA_BI " +
                "ORDER BY J.HATSU_JIKOKU, J.SHUKKA_NO",
                DbAccess.P("@SHUKKA_BI", shukkaBi)), "SEIZO_RYO");
        }

        /// <summary>実績がある最新の出荷日（yyyy-MM-dd）。実績がなければ空文字。動荷重の画面でも使う</summary>
        internal static string GetSaishinShukkaBi()
        {
            return DbAccess.ToStr(DbAccess.Scalar("SELECT MAX(SHUKKA_BI) FROM T_JISSEKI"));
        }

        /// <summary>
        /// 出荷No の出荷日を shukkaBi に変えたとき、その日のほかの伝票の当日累計バッチ数と重なる、この伝票の当日累計バッチ数（小さい順）。
        /// DB にある今の出荷日と同じ（出荷日を変えない）ときは調べずに空を返す
        /// （最初の版の DB から移した当日累計は伝票ごとに 1、2 なので、同じ日の伝票どうしで番号が重なっていることがある）
        /// </summary>
        internal static IReadOnlyList<int> GetJufukuRuikeiBatchNo(string shukkaNo, string shukkaBi)
        {
            using var cn = DbAccess.GetConnection();
            return GetJufukuRuikeiBatchNo(cn, null, shukkaNo, shukkaBi);
        }

        /// <summary>GetJufukuRuikeiBatchNo を、渡した接続・トランザクションの中で調べる（登録のトランザクションでも使う）</summary>
        private static IReadOnlyList<int> GetJufukuRuikeiBatchNo(SqliteConnection cn, SqliteTransaction? tran, string shukkaNo, string shukkaBi)
        {
            string imaShukkaBi = DbAccess.ToStr(DbAccess.Scalar(cn, tran, "SELECT SHUKKA_BI FROM T_JISSEKI WHERE SHUKKA_NO = @SHUKKA_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo)));
            if (imaShukkaBi == shukkaBi)
            {
                return Array.Empty<int>();
            }
            DataTable dt = DbAccess.Query(cn, tran,
                "SELECT DISTINCT D.RUIKEI_BATCH_NO FROM T_DOKAJU D " +
                "WHERE D.SHUKKA_NO = @SHUKKA_NO AND D.RUIKEI_BATCH_NO IN (" +
                "SELECT D2.RUIKEI_BATCH_NO FROM T_DOKAJU D2 JOIN T_JISSEKI J2 ON J2.SHUKKA_NO = D2.SHUKKA_NO " +
                "WHERE J2.SHUKKA_BI = @SHUKKA_BI AND D2.SHUKKA_NO <> @SHUKKA_NO) " +
                "ORDER BY D.RUIKEI_BATCH_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@SHUKKA_BI", shukkaBi));
            return dt.Rows.Cast<DataRow>().Select(r => DbAccess.ToInt(r["RUIKEI_BATCH_NO"]) ?? 0).ToList();
        }

        /// <summary>DB にある出荷No の出荷日（yyyy-MM-dd）。未登録なら空文字</summary>
        internal static string GetShukkaBi(string shukkaNo)
        {
            return DbAccess.ToStr(DbAccess.Scalar("SELECT SHUKKA_BI FROM T_JISSEKI WHERE SHUKKA_NO = @SHUKKA_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo)));
        }

        /// <summary>出荷Noが登録済みか</summary>
        internal static bool IsSonzai(string shukkaNo)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM T_JISSEKI WHERE SHUKKA_NO = @SHUKKA_NO", DbAccess.P("@SHUKKA_NO", shukkaNo));
        }

        /// <summary>
        /// 登録する（トランザクション）。
        /// isShinki が true（新規）のときは追加し、出荷No がすでにあれば例外にする（ほかの日の伝票を置き換えない）。
        /// false（一覧の伝票を直す）のときは、出荷Noがあれば更新、なければ追加
        /// </summary>
        internal static void SaveJisseki(JissekiData data, bool isShinki)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                bool isSonzai = DbHojo.Exists(cn, tran, "SELECT COUNT(*) FROM T_JISSEKI WHERE SHUKKA_NO = @SHUKKA_NO",
                    DbAccess.P("@SHUKKA_NO", data.ShukkaNo));
                if (isShinki && isSonzai)
                {
                    throw new InvalidOperationException("出荷No " + data.ShukkaNo + " はすでに登録されています。");
                }
                // 画面でも調べるが、調べた後にほかの PC が同じ日にバッチを足すことがあるので、登録のトランザクションの中でも調べる
                var jufuku = GetJufukuRuikeiBatchNo(cn, tran, data.ShukkaNo, data.ShukkaBi);
                if (jufuku.Count > 0)
                {
                    throw new InvalidOperationException("出荷日 " + data.ShukkaBi + " のほかの伝票と、当日累計バッチ数（" +
                        string.Join("、", jufuku) + "）が重なります。");
                }
                string sql = isSonzai
                    ? "UPDATE T_JISSEKI SET SHUKKA_BI = @SHUKKA_BI, YOTEI_NO = @YOTEI_NO, KEIYAKU_CD = @KEIYAKU_CD, " +
                      "HAIGO_NO = @HAIGO_NO, SHA_BAN = @SHA_BAN, SEIZO_RYO = @SEIZO_RYO, RUIKEI_DAISU = @RUIKEI_DAISU, " +
                      "HATSU_JIKOKU = @HATSU_JIKOKU WHERE SHUKKA_NO = @SHUKKA_NO"
                    : "INSERT INTO T_JISSEKI (SHUKKA_NO, SHUKKA_BI, YOTEI_NO, KEIYAKU_CD, HAIGO_NO, SHA_BAN, SEIZO_RYO, RUIKEI_DAISU, HATSU_JIKOKU) " +
                      "VALUES (@SHUKKA_NO, @SHUKKA_BI, @YOTEI_NO, @KEIYAKU_CD, @HAIGO_NO, @SHA_BAN, @SEIZO_RYO, @RUIKEI_DAISU, @HATSU_JIKOKU)";
                DbAccess.Execute(cn, tran, sql,
                    DbAccess.P("@SHUKKA_NO", data.ShukkaNo),
                    DbAccess.P("@SHUKKA_BI", data.ShukkaBi),
                    DbAccess.P("@YOTEI_NO", data.YoteiNo),
                    DbAccess.P("@KEIYAKU_CD", data.KeiyakuCd),
                    DbAccess.P("@HAIGO_NO", data.HaigoNo),
                    DbAccess.P("@SHA_BAN", data.ShaBan),
                    DbAccess.P("@SEIZO_RYO", data.SeizoRyo),
                    DbAccess.P("@RUIKEI_DAISU", data.RuikeiDaisu),
                    DbAccess.P("@HATSU_JIKOKU", data.HatsuJikoku));
            });
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 動荷重が登録されている出荷実績は削除できない（先に動荷重の画面でバッチを削除する）
        /// </summary>
        internal static string? GetSakujoFukaRiyu(string shukkaNo)
        {
            long dokaju = DbHojo.Count("SELECT COUNT(DISTINCT BATCH_NO) FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo));
            if (dokaju > 0)
            {
                return "この出荷実績には動荷重（" + dokaju + " バッチ）が登録されているため、削除できません。\n" +
                       "先に「動荷重（表面水含む）」の画面でバッチを削除してください。";
            }
            return null;
        }

        /// <summary>削除する（削除できるかは GetSakujoFukaRiyu で先に調べること）</summary>
        internal static void DeleteJisseki(string shukkaNo)
        {
            DbAccess.Execute("DELETE FROM T_JISSEKI WHERE SHUKKA_NO = @SHUKKA_NO", DbAccess.P("@SHUKKA_NO", shukkaNo));
        }
    }
}
