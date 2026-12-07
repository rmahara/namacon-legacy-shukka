using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 動荷重（表面水含む）。
    /// 出荷日を選ぶ → その日に製造したバッチを計量時刻順に一覧 → 行を選んで直すか「新規」でバッチを追加する。
    /// バッチ番号はその出荷日の累計計量回数（1日の通し番号）で、同じ出荷日の中で伝票をまたいで重複させない
    /// </summary>
    public partial class FrmDokaju : Form
    {
        // バッチ番号の桁（1～999。1日の累計計量回数なので3桁にしている）
        private const int KETA_BATCH_NO = 3;

        // 練量の桁（整数2桁、小数2桁。m³）
        private const int KETA_NERI_SEISU = 2;
        private const int KETA_NERI_SHOSU = 2;

        // 設定値・計量値の整数部の桁（小数部の桁はビンの KEIRYO_KETA）
        private const int KETA_CHI_SEISU = 5;

        // 表面水率の桁（整数2桁、小数1桁。%）
        private const int KETA_HYOMENSUI_SEISU = 2;
        private const int KETA_HYOMENSUI_SHOSU = 1;

        /// <summary>新規のバッチを入力しているときは true（登録済みのバッチを表示しているときは false）</summary>
        private bool _isShinki;

        /// <summary>新規のバッチを入力している状態か（テストで使う）</summary>
        internal bool IsShinki => _isShinki;

        /// <summary>出荷日を画面の処理で変えている間は true（日付を変えたときの再表示をしない）</summary>
        private bool _isHizukeSettei;

        /// <summary>
        /// 一覧の1行分（1ビン分）の値
        /// </summary>
        internal sealed class DokajuGyo
        {
            public int BinNo { get; set; }
            public decimal SetteiChi { get; set; }
            public decimal KeiryoChi { get; set; }

            /// <summary>表面水率（骨材だけ。null 可）</summary>
            public decimal? HyomensuiRitsu { get; set; }
        }

        /// <summary>
        /// バッチ単位の値（入力欄の出荷No・バッチ番号・計量時刻・練量）
        /// </summary>
        internal sealed class BatchData
        {
            public string ShukkaNo { get; set; } = "";
            public int BatchNo { get; set; }

            /// <summary>計量時刻（HH:mm）</summary>
            public string KeiryoJikoku { get; set; } = "";
            public decimal NeriRyo { get; set; }
        }

        public FrmDokaju()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            dgvBatch.AutoGenerateColumns = false;
        }

        // ============================================================
        // イベント
        // ============================================================

        private void FrmDokaju_Load(object? sender, EventArgs e)
        {
            try
            {
                ShokiHyoji();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "動荷重の一覧を読み込めませんでした。", ex);
            }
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
                GamenUtil.ShowException(this, "動荷重の一覧を読み込めませんでした。", ex);
            }
        }

        private void cboShukkaNo_SelectionChangeCommitted(object? sender, EventArgs e)
        {
            lblShukkaJoho.Text = GetShukkaJoho();
        }

        private void dgvBatch_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                ShowSentakuBatch();
            }
        }

        private void dgvBatch_SelectionChanged(object? sender, EventArgs e)
        {
            // キーボードで行を移したときだけ表示する
            if (dgvBatch.Focused)
            {
                ShowSentakuBatch();
            }
        }

        private void btnShinki_Click(object? sender, EventArgs e)
        {
            try
            {
                if (cboShukkaNo.Items.Count == 0)
                {
                    GamenUtil.ShowNyuryokuError(this, "この出荷日の出荷実績がありません。先に「出荷実績」の画面で伝票を登録してください。", dtpShukkaBi);
                    return;
                }
                ShowShinkiBatch();
                cboShukkaNo.Focus();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "バッチを追加できませんでした。", ex);
            }
        }

        private void btnToroku_Click(object? sender, EventArgs e)
        {
            try
            {
                Toroku();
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
                Sakujo();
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
        // 登録・削除
        // ============================================================

        /// <summary>
        /// 登録ボタンの処理。入力チェック → 確認 → 登録（トランザクション）→ 表示し直す
        /// </summary>
        private void Toroku()
        {
            if (!GamenUtil.CheckCombo(this, cboShukkaNo, "出荷No"))
            {
                return;
            }
            dgvMeisai.EndEdit();
            if (!CheckBatch() || !CheckMeisai() || !CheckBatchNoJufuku())
            {
                return;
            }
            var data = GetBatchData();
            string msg = _isShinki
                ? "出荷No " + data.ShukkaNo + " にバッチ " + data.BatchNo + " を追加します。よろしいですか？"
                : "出荷No " + data.ShukkaNo + " のバッチ " + data.BatchNo + " を更新します。よろしいですか？";
            if (!GamenUtil.Confirm(this, msg))
            {
                return;
            }
            SaveBatch(data.ShukkaNo, data.BatchNo, data.KeiryoJikoku, data.NeriRyo, GetMeisaiData(), _isShinki);
            ShowBatchIchiran();
            SelectBatch(data.ShukkaNo, data.BatchNo);
            GamenUtil.ShowInfo(this, "登録しました。");
        }

        /// <summary>
        /// 削除ボタンの処理。表示中のバッチを削除する
        /// </summary>
        private void Sakujo()
        {
            string shukkaNo = GetSentakuShukkaNo();
            int? batchNo = NyuryokuCheck.IsSeisu(txtBatchNo.Text, KETA_BATCH_NO) ? NyuryokuCheck.ToInt(txtBatchNo.Text) : null;
            if (_isShinki || shukkaNo == "" || batchNo == null || !IsBatchSonzai(shukkaNo, batchNo.Value))
            {
                GamenUtil.ShowNyuryokuError(this, "削除するバッチを一覧から選んでください。", dgvBatch);
                return;
            }
            if (!GamenUtil.Confirm(this, "出荷No " + shukkaNo + " のバッチ " + batchNo + " を削除します。よろしいですか？", true))
            {
                return;
            }
            DeleteBatch(shukkaNo, batchNo.Value);
            ShowShukkaBi(dtpShukkaBi.Value.Date);
            GamenUtil.ShowInfo(this, "削除しました。");
        }

        // ============================================================
        // 画面の表示
        // ============================================================

        /// <summary>
        /// 開いたときの表示（実績がある最新の日のバッチ一覧を出す）
        /// </summary>
        internal void ShokiHyoji()
        {
            ShowShukkaBi(GamenUtil.ToHizuke(FrmJisseki.GetSaishinShukkaBi()) ?? DateTime.Today);
        }

        /// <summary>
        /// 出荷日を shukkaBi にして、その日の伝票（新規用）とバッチ一覧を出す。
        /// バッチがあれば一番早いバッチを表示し、なければ入力欄を空にする
        /// </summary>
        internal void ShowShukkaBi(DateTime shukkaBi)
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
            GamenUtil.BindCombo(cboShukkaNo, GetShukkaList(GetSentakuShukkaBi()), "SHUKKA_NO", "HYOJI");
            DataTable batch = ShowBatchIchiran();
            if (batch.Rows.Count > 0)
            {
                SelectBatch(DbAccess.ToStr(batch.Rows[0]["SHUKKA_NO"]), DbAccess.ToInt(batch.Rows[0]["BATCH_NO"]) ?? 0);
            }
            else
            {
                ClearBatch();
            }
        }

        /// <summary>選んでいる出荷日（yyyy-MM-dd）</summary>
        private string GetSentakuShukkaBi()
        {
            return GamenUtil.ToHizukeMojiretsu(dtpShukkaBi.Value);
        }

        /// <summary>選んでいる出荷No（未選択は空文字）</summary>
        private string GetSentakuShukkaNo()
        {
            return DbAccess.ToStr(cboShukkaNo.SelectedValue);
        }

        /// <summary>選んでいる伝票の配合と製造量（ラベルに出す）</summary>
        private string GetShukkaJoho()
        {
            if (cboShukkaNo.SelectedItem is not DataRowView drv)
            {
                return "";
            }
            return "配合 " + DbAccess.ToStr(drv["HAIGO_NO"]) +
                   "　製造量 " + NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["SEIZO_RYO"]), 2) + " m³";
        }

        /// <summary>選んでいる出荷日のバッチ一覧を表示する（行は選ばない）。表示したデータを返す</summary>
        private DataTable ShowBatchIchiran()
        {
            var dt = GetBatchIchiran(GetSentakuShukkaBi());
            dgvBatch.DataSource = dt;
            dgvBatch.ClearSelection();
            return dt;
        }

        /// <summary>
        /// バッチ一覧の行（出荷No とバッチ番号）を選んで、そのバッチを表示する
        /// （古い DB では同じ日にバッチ番号が重なることがあるので、出荷No とバッチ番号の両方で探す）
        /// </summary>
        internal void SelectBatch(string shukkaNo, int batchNo)
        {
            // 先に DB から読む（読めなかったときは、一覧の選択も入力欄も変えない）
            BatchYomikomi yomikomi = YomuBatch(shukkaNo, batchNo);
            dgvBatch.ClearSelection();
            foreach (DataGridViewRow row in dgvBatch.Rows)
            {
                if (DbAccess.ToStr(row.Cells[colBatchShukkaNo.Name].Value) == shukkaNo &&
                    DbAccess.ToStr(row.Cells[colBatchBatchNo.Name].Value) == batchNo.ToString())
                {
                    dgvBatch.CurrentCell = row.Cells[colBatchKeiryoJikoku.Name];
                    row.Selected = true;
                    break;
                }
            }
            ShowBatch(shukkaNo, batchNo, yomikomi);
        }

        /// <summary>バッチ一覧で選んだバッチを表示する</summary>
        private void ShowSentakuBatch()
        {
            if (dgvBatch.SelectedRows.Count == 0 || dgvBatch.SelectedRows[0].DataBoundItem is not DataRowView drv)
            {
                return;
            }
            try
            {
                string shukkaNo = DbAccess.ToStr(drv["SHUKKA_NO"]);
                int batchNo = DbAccess.ToInt(drv["BATCH_NO"]) ?? 0;
                ShowBatch(shukkaNo, batchNo, YomuBatch(shukkaNo, batchNo));
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "バッチを読み込めませんでした。", ex);
            }
        }

        /// <summary>
        /// 表示するバッチの、DB から読んだ値（計量時刻・練量・ビンごとの値）
        /// </summary>
        private sealed record BatchYomikomi(string KeiryoJikoku, decimal? NeriRyo, DataTable Meisai);

        /// <summary>表示するバッチの値を DB から全部読む（画面は変えない）</summary>
        private static BatchYomikomi YomuBatch(string shukkaNo, int batchNo)
        {
            return new BatchYomikomi(GetKeiryoJikoku(shukkaNo, batchNo), GetNeriRyo(shukkaNo, batchNo), GetMeisai(shukkaNo, batchNo));
        }

        /// <summary>
        /// 登録済みのバッチを表示する（出荷Noとバッチ番号は変えられない）。
        /// 値は先に YomuBatch で全部読んでおき、ここでは DB を読まずに画面の状態をまとめて切り替える
        /// （読む途中で DB の例外が出たときに、新規の状態や入力途中の値と食い違わないようにするため）
        /// </summary>
        private void ShowBatch(string shukkaNo, int batchNo, BatchYomikomi yomikomi)
        {
            _isShinki = false;
            GamenUtil.SelectCombo(cboShukkaNo, shukkaNo);
            cboShukkaNo.Enabled = false;
            lblShukkaJoho.Text = GetShukkaJoho();
            txtBatchNo.Text = batchNo.ToString();
            txtBatchNo.ReadOnly = true;
            txtKeiryoJikoku.Text = yomikomi.KeiryoJikoku;
            txtNeriRyo.Text = NyuryokuCheck.FormatSuchi(yomikomi.NeriRyo, KETA_NERI_SHOSU);
            ShowMeisai(yomikomi.Meisai);
        }

        /// <summary>
        /// 新規バッチの入力状態にする。伝票はその日の伝票から選ぶ（表示していたバッチの伝票を初めから選んでおく）。
        /// バッチ番号はその出荷日の最大＋1（変えてもよい）
        /// </summary>
        internal void ShowShinkiBatch()
        {
            string shukkaNo = GetSentakuShukkaNo();
            _isShinki = true;
            dgvBatch.ClearSelection();
            GamenUtil.SelectCombo(cboShukkaNo, shukkaNo);
            cboShukkaNo.Enabled = true;
            lblShukkaJoho.Text = GetShukkaJoho();
            txtBatchNo.Text = GetNextBatchNo(GetSentakuShukkaBi()).ToString();
            txtBatchNo.ReadOnly = false;
            txtKeiryoJikoku.Text = "";
            txtNeriRyo.Text = "";
            // まだないバッチ（番号 0）を読むと、使用中のビンが空欄で並ぶ
            ShowMeisai(GetMeisai("", 0));
        }

        /// <summary>バッチの入力欄と一覧を空にする（その日にバッチがないとき）</summary>
        private void ClearBatch()
        {
            _isShinki = false;
            cboShukkaNo.SelectedIndex = -1;
            cboShukkaNo.Enabled = false;
            lblShukkaJoho.Text = "";
            txtBatchNo.Text = "";
            txtBatchNo.ReadOnly = true;
            txtKeiryoJikoku.Text = "";
            txtNeriRyo.Text = "";
            dgvMeisai.Rows.Clear();
        }

        /// <summary>
        /// ビンごとの一覧を表示する。設定値・計量値はビンの KEIRYO_KETA の桁で表示する
        /// （保存値の小数桁の方が多いときはその桁。ビンの桁を減らしても値を丸めない）。
        /// 表面水率は骨材だけ入力できるようにする。meisai は GetMeisai で読んだもの
        /// </summary>
        private void ShowMeisai(DataTable meisai)
        {
            dgvMeisai.Rows.Clear();
            foreach (DataRow row in meisai.Rows)
            {
                int kbn = DbAccess.ToInt(row["ZAIRYO_KBN"]) ?? 0;
                int keta = DbAccess.ToInt(row["KEIRYO_KETA"]) ?? 0;
                int idx = dgvMeisai.Rows.Add(
                    DbAccess.ToStr(row["BIN_NO"]),
                    DbAccess.ToStr(row["ZAIRYO_MEI"]),
                    kbn,
                    keta,
                    "",
                    "",
                    NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(row["HYOMENSUI_RITSU"]), KETA_HYOMENSUI_SHOSU));
                GamenUtil.SetSuchiCell(dgvMeisai.Rows[idx].Cells[colSetteiChi.Name], DbAccess.ToDecimal(row["SETTEI_CHI"]), keta);
                GamenUtil.SetSuchiCell(dgvMeisai.Rows[idx].Cells[colKeiryoChi.Name], DbAccess.ToDecimal(row["KEIRYO_CHI"]), keta);
                if (!ZairyoKbn.IsKotsuzai(kbn))
                {
                    GamenUtil.SetCellReadOnly(dgvMeisai.Rows[idx].Cells[colHyomensuiRitsu.Name]);
                }
            }
            if (dgvMeisai.Rows.Count > 0)
            {
                // 一覧に入ったら最初の行の設定値から入力できるようにする
                dgvMeisai.CurrentCell = dgvMeisai.Rows[0].Cells[colSetteiChi.Name];
            }
        }

        // ============================================================
        // 入力チェック
        // ============================================================

        /// <summary>バッチ番号・計量時刻・練量のチェック</summary>
        private bool CheckBatch()
        {
            if (!GamenUtil.CheckSuchi(this, txtBatchNo, "バッチ番号", true, KETA_BATCH_NO, 0))
            {
                return false;
            }
            if (NyuryokuCheck.ToInt(txtBatchNo.Text) < 1)
            {
                return GamenUtil.ShowNyuryokuError(this, "バッチ番号は 1 以上を入力してください。", txtBatchNo);
            }
            if (!GamenUtil.CheckTime(this, txtKeiryoJikoku, "計量時刻", true))
            {
                return false;
            }
            if (!GamenUtil.CheckSuchi(this, txtNeriRyo, "練量", true, KETA_NERI_SEISU, KETA_NERI_SHOSU))
            {
                return false;
            }
            if (NyuryokuCheck.ToDecimal(txtNeriRyo.Text) <= 0)
            {
                return GamenUtil.ShowNyuryokuError(this, "練量は 0 より大きい値を入力してください。", txtNeriRyo);
            }
            return true;
        }

        /// <summary>
        /// 新規のバッチ番号が、その出荷日にすでに使われていないかのチェック
        /// （同じ伝票の既存のバッチを丸ごと置き換えない。ほかの伝票と番号を重ねない）
        /// </summary>
        private bool CheckBatchNoJufuku()
        {
            if (!_isShinki)
            {
                return true;
            }
            int batchNo = NyuryokuCheck.ToInt(txtBatchNo.Text);
            string shiyoNo = GetBatchShiyoShukkaNo(GetSentakuShukkaBi(), batchNo);
            if (shiyoNo == "")
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "バッチ番号 " + batchNo + " は、この出荷日に出荷No " + shiyoNo + " で使っています。\n" +
                "バッチ番号は1日の通し番号です。ほかの番号（次の番号は " + GetNextBatchNo(GetSentakuShukkaBi()) + "）を入力してください。",
                txtBatchNo);
        }

        /// <summary>
        /// ビンごとの一覧のチェック。1ビン以上の入力が必要
        /// </summary>
        private bool CheckMeisai()
        {
            int nyuryokuSu = 0;
            for (int i = 0; i < dgvMeisai.Rows.Count; i++)
            {
                string? msg = GetGyoError(i, out bool isNyuryoku, out string colName);
                if (msg != null)
                {
                    return CellError(msg, i, colName);
                }
                nyuryokuSu += isNyuryoku ? 1 : 0;
            }
            if (nyuryokuSu == 0)
            {
                GamenUtil.ShowNyuryokuError(this, "設定値と計量値を1ビン以上入力してください。", null);
                if (dgvMeisai.Rows.Count > 0)
                {
                    GamenUtil.FocusCell(dgvMeisai, 0, colSetteiChi.Name);
                }
                return false;
            }
            return true;
        }

        /// <summary>
        /// 1行分のチェック。設定値と計量値は両方入れるか、両方空欄にする。
        /// エラーならメッセージを返し、colName にフォーカスを移す列を入れる（問題なければ null）
        /// </summary>
        internal string? GetGyoError(int rowIndex, out bool isNyuryoku, out string colName)
        {
            var row = dgvMeisai.Rows[rowIndex];
            string zairyo = DbAccess.ToStr(row.Cells[colZairyoMei.Name].Value);
            string settei = CellText(row, colSetteiChi.Name);
            string keiryo = CellText(row, colKeiryoChi.Name);
            string hyomensui = CellText(row, colHyomensuiRitsu.Name);
            isNyuryoku = settei != "" || keiryo != "";

            colName = colSetteiChi.Name;
            if (!isNyuryoku)
            {
                return hyomensui == "" ? null : zairyo + "の表面水率を入れるときは、設定値と計量値も入力してください。";
            }
            int keta = Convert.ToInt32(row.Cells[colKeiryoKeta.Name].Value);
            string? msg = GetChiError(settei, zairyo + "の設定値", GamenUtil.GetKyoyoShosuKeta(row.Cells[colSetteiChi.Name], settei, keta));
            if (msg != null)
            {
                return msg;
            }
            colName = colKeiryoChi.Name;
            msg = GetChiError(keiryo, zairyo + "の計量値", GamenUtil.GetKyoyoShosuKeta(row.Cells[colKeiryoChi.Name], keiryo, keta));
            if (msg != null)
            {
                return msg;
            }
            colName = colHyomensuiRitsu.Name;
            return GetHyomensuiError(hyomensui, zairyo);
        }

        /// <summary>
        /// 設定値・計量値のチェック（必須、整数5桁・小数は keta 桁以内）。
        /// keta は KEIRYO_KETA（変更していない登録済みの値は、表示した桁）
        /// </summary>
        private static string? GetChiError(string text, string komoku, int keta)
        {
            if (text == "")
            {
                return komoku + "を入力してください。";
            }
            if (!NyuryokuCheck.IsSuchi(text, KETA_CHI_SEISU, keta))
            {
                return komoku + "は" + GamenUtil.SuchiKetaSetsumei(KETA_CHI_SEISU, keta) + "で入力してください。";
            }
            return null;
        }

        /// <summary>表面水率のチェック（空欄可、整数2桁・小数1桁以内）</summary>
        private static string? GetHyomensuiError(string text, string zairyo)
        {
            if (text == "" || NyuryokuCheck.IsSuchi(text, KETA_HYOMENSUI_SEISU, KETA_HYOMENSUI_SHOSU))
            {
                return null;
            }
            return zairyo + "の表面水率は" + GamenUtil.SuchiKetaSetsumei(KETA_HYOMENSUI_SEISU, KETA_HYOMENSUI_SHOSU) + "で入力してください。";
        }

        /// <summary>セルの入力エラーを出して、そのセルにフォーカスを移す。常に false</summary>
        private bool CellError(string msg, int rowIndex, string colName)
        {
            GamenUtil.ShowNyuryokuError(this, msg, null);
            GamenUtil.FocusCell(dgvMeisai, rowIndex, colName);
            return false;
        }

        /// <summary>セルの文字列（前後の空白を除く）</summary>
        private static string CellText(DataGridViewRow row, string colName)
        {
            return DbAccess.ToStr(row.Cells[colName].Value).Trim();
        }

        /// <summary>入力欄のバッチ単位の値を取り出す（チェック済みであること）</summary>
        internal BatchData GetBatchData()
        {
            return new BatchData
            {
                ShukkaNo = GetSentakuShukkaNo(),
                BatchNo = NyuryokuCheck.ToInt(txtBatchNo.Text),
                KeiryoJikoku = txtKeiryoJikoku.Text.Trim(),
                NeriRyo = NyuryokuCheck.ToDecimal(txtNeriRyo.Text),
            };
        }

        /// <summary>
        /// 一覧の値を取り出す（チェック済みであること）。設定値・計量値が空欄の行は入れない
        /// </summary>
        internal List<DokajuGyo> GetMeisaiData()
        {
            var list = new List<DokajuGyo>();
            foreach (DataGridViewRow row in dgvMeisai.Rows)
            {
                string settei = CellText(row, colSetteiChi.Name);
                if (settei == "")
                {
                    continue;
                }
                list.Add(new DokajuGyo
                {
                    BinNo = Convert.ToInt32(row.Cells[colBinNo.Name].Value),
                    SetteiChi = NyuryokuCheck.ToDecimal(settei),
                    KeiryoChi = NyuryokuCheck.ToDecimal(CellText(row, colKeiryoChi.Name)),
                    HyomensuiRitsu = NyuryokuCheck.ToDecimalOrNull(CellText(row, colHyomensuiRitsu.Name)),
                });
            }
            return list;
        }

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
        /// 出荷日（yyyy-MM-dd）に製造したバッチの一覧。計量時刻順（同じ時刻はバッチ番号順）。
        /// 伝票の車番・現場名・配合番号と、バッチの練量を付ける。
        /// 計量時刻が未入力（前の版の DB）のバッチは空文字で、一覧の先頭に出る
        /// （NULL のままだと、先頭の行が NULL のとき DataTable の列の型が文字列にならないので空文字にする）
        /// </summary>
        internal static DataTable GetBatchIchiran(string shukkaBi)
        {
            return DbAccess.Query(
                "SELECT IFNULL(MAX(D.KEIRYO_JIKOKU), '') AS KEIRYO_JIKOKU, D.BATCH_NO, D.SHUKKA_NO, J.SHA_BAN, K.GENBA_MEI, J.HAIGO_NO, " +
                "MAX(D.NERI_RYO) AS NERI_RYO " +
                "FROM T_DOKAJU D " +
                "JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO " +
                "LEFT JOIN M_KEIYAKU K ON K.KEIYAKU_CD = J.KEIYAKU_CD " +
                "WHERE J.SHUKKA_BI = @SHUKKA_BI " +
                "GROUP BY D.SHUKKA_NO, D.BATCH_NO, J.SHA_BAN, K.GENBA_MEI, J.HAIGO_NO " +
                "ORDER BY KEIRYO_JIKOKU, D.BATCH_NO, D.SHUKKA_NO",
                DbAccess.P("@SHUKKA_BI", shukkaBi));
        }

        /// <summary>
        /// バッチのビンごとの値。使用中のビンと、そのバッチに登録済みのビンを行にする（未登録の値は NULL）
        /// </summary>
        internal static DataTable GetMeisai(string shukkaNo, int batchNo)
        {
            return DbAccess.Query(
                "SELECT B.BIN_NO, B.ZAIRYO_MEI, B.ZAIRYO_KBN, B.KEIRYO_KETA, D.SETTEI_CHI, D.KEIRYO_CHI, D.HYOMENSUI_RITSU " +
                "FROM M_BIN B " +
                "LEFT JOIN T_DOKAJU D ON D.BIN_NO = B.BIN_NO AND D.SHUKKA_NO = @SHUKKA_NO AND D.BATCH_NO = @BATCH_NO " +
                "WHERE B.SHIYO_FLG = 1 OR D.BIN_NO IS NOT NULL " +
                "ORDER BY B.BIN_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo));
        }

        /// <summary>バッチの練量（バッチがなければ null）</summary>
        internal static decimal? GetNeriRyo(string shukkaNo, int batchNo)
        {
            return DbAccess.ToDecimal(DbAccess.Scalar(
                "SELECT MAX(NERI_RYO) FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo)));
        }

        /// <summary>バッチの計量時刻（バッチがない・未入力なら空文字）</summary>
        internal static string GetKeiryoJikoku(string shukkaNo, int batchNo)
        {
            return DbAccess.ToStr(DbAccess.Scalar(
                "SELECT MAX(KEIRYO_JIKOKU) FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo)));
        }

        /// <summary>次のバッチ番号（その出荷日の最大＋1。その日のバッチがなければ 1）</summary>
        internal static int GetNextBatchNo(string shukkaBi)
        {
            object? value = DbAccess.Scalar(
                "SELECT IFNULL(MAX(D.BATCH_NO), 0) + 1 FROM T_DOKAJU D " +
                "JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO WHERE J.SHUKKA_BI = @SHUKKA_BI",
                DbAccess.P("@SHUKKA_BI", shukkaBi));
            return DbAccess.ToInt(value) ?? 1;
        }

        /// <summary>バッチが登録済みか</summary>
        internal static bool IsBatchSonzai(string shukkaNo, int batchNo)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo));
        }

        /// <summary>出荷日（yyyy-MM-dd）にバッチ番号を使っている伝票の出荷No（使っていなければ空文字）</summary>
        internal static string GetBatchShiyoShukkaNo(string shukkaBi, int batchNo)
        {
            return DbAccess.ToStr(DbAccess.Scalar(
                "SELECT MIN(D.SHUKKA_NO) FROM T_DOKAJU D JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO " +
                "WHERE J.SHUKKA_BI = @SHUKKA_BI AND D.BATCH_NO = @BATCH_NO",
                DbAccess.P("@SHUKKA_BI", shukkaBi), DbAccess.P("@BATCH_NO", batchNo)));
        }

        /// <summary>
        /// バッチを登録する（トランザクション）。そのバッチの行をいったん消して、gyoList の行を入れ直す。
        /// 計量時刻と練量はバッチ単位の値なので、すべてのビンの行に同じ値を入れる。
        /// isShinki が true のときは、その出荷日にすでにある番号なら例外にする（既存のバッチを置き換えない）
        /// </summary>
        internal static void SaveBatch(string shukkaNo, int batchNo, string keiryoJikoku, decimal neriRyo,
            IReadOnlyCollection<DokajuGyo> gyoList, bool isShinki)
        {
            if (gyoList.Count == 0)
            {
                throw new InvalidOperationException("登録するビンがありません。");
            }
            DbAccess.RunInTransaction((cn, tran) =>
            {
                if (isShinki)
                {
                    CheckShinkiBatchNo(cn, tran, shukkaNo, batchNo);
                }
                DbAccess.Execute(cn, tran, "DELETE FROM T_DOKAJU WHERE SHUKKA_NO = @SHUKKA_NO AND BATCH_NO = @BATCH_NO",
                    DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo));
                foreach (var gyo in gyoList)
                {
                    DbAccess.Execute(cn, tran,
                        "INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, KEIRYO_JIKOKU, NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU) " +
                        "VALUES (@SHUKKA_NO, @BATCH_NO, @BIN_NO, @KEIRYO_JIKOKU, @NERI_RYO, @SETTEI_CHI, @KEIRYO_CHI, @HYOMENSUI_RITSU)",
                        DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo), DbAccess.P("@BIN_NO", gyo.BinNo),
                        DbAccess.P("@KEIRYO_JIKOKU", keiryoJikoku), DbAccess.P("@NERI_RYO", neriRyo), DbAccess.P("@SETTEI_CHI", gyo.SetteiChi),
                        DbAccess.P("@KEIRYO_CHI", gyo.KeiryoChi), DbAccess.P("@HYOMENSUI_RITSU", gyo.HyomensuiRitsu));
                }
            });
        }

        /// <summary>
        /// 新規のバッチ番号が、伝票の出荷日にすでに使われていたら例外にする（登録のトランザクションの中で調べる）
        /// </summary>
        private static void CheckShinkiBatchNo(Microsoft.Data.Sqlite.SqliteConnection cn, Microsoft.Data.Sqlite.SqliteTransaction tran,
            string shukkaNo, int batchNo)
        {
            string shiyoNo = DbAccess.ToStr(DbAccess.Scalar(cn, tran,
                "SELECT MIN(D.SHUKKA_NO) FROM T_DOKAJU D JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO " +
                "WHERE D.BATCH_NO = @BATCH_NO AND J.SHUKKA_BI = (SELECT SHUKKA_BI FROM T_JISSEKI WHERE SHUKKA_NO = @SHUKKA_NO)",
                DbAccess.P("@SHUKKA_NO", shukkaNo), DbAccess.P("@BATCH_NO", batchNo)));
            if (shiyoNo != "")
            {
                throw new InvalidOperationException(
                    "バッチ番号 " + batchNo + " は、同じ出荷日の出荷No " + shiyoNo + " で使っています。");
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
