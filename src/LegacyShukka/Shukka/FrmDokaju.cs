using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 動荷重（表面水含む）。
    /// 出荷日を選ぶ → その日に製造したバッチを計量時刻順に一覧 → 行を選んで直すか「新規」でバッチを追加する。
    /// 伝票は伝票番号（出荷No-枝番-累計台数。例: 001-01-02）で選ぶ（出荷日は上で選んだ日）。
    /// バッチの番号は2つ持つ。
    /// ・当日累計バッチ数（RUIKEI_BATCH_NO）: その出荷日の製造順の通し番号。伝票や予定をまたいで続き、同じ出荷日の中で重複させない
    /// ・バッチ数（BATCH_NO）: その伝票の中の番号（2バッチ練りなら 1、2）。同じ伝票の中で重複させない。伝票のキーとバッチ数でバッチを決める
    /// </summary>
    public partial class FrmDokaju : Form
    {
        // 当日累計バッチ数の桁（1～999。1日の製造順の通し番号なので3桁にしている）
        private const int KETA_RUIKEI_BATCH_NO = 3;

        // バッチ数の桁（1～99。伝票の中の番号）
        private const int KETA_BATCH_NO = 2;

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
        /// バッチ単位の値（入力欄の伝票・バッチ数・当日累計バッチ数・計量時刻・練量）
        /// </summary>
        internal sealed class BatchData
        {
            /// <summary>伝票のキー（未選択は null）</summary>
            public DenpyoKey? Key { get; set; }

            /// <summary>バッチ数（その伝票の中の番号）</summary>
            public int BatchNo { get; set; }

            /// <summary>当日累計バッチ数（その出荷日の通し番号）</summary>
            public int RuikeiBatchNo { get; set; }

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
            try
            {
                ChangeShinkiShukka();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "伝票の情報を読み込めませんでした。", ex);
            }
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
            if (!GamenUtil.CheckCombo(this, cboShukkaNo, "伝票No"))
            {
                return;
            }
            dgvMeisai.EndEdit();
            if (!CheckBatch() || !CheckMeisai() || !CheckBatchNoJufuku() || !CheckRuikeiBatchNoJufuku())
            {
                return;
            }
            var data = GetBatchData();
            DenpyoKey key = data.Key!;
            string batch = "バッチ数 " + data.BatchNo + "（当日累計 " + data.RuikeiBatchNo + "）";
            string msg = _isShinki
                ? "伝票No " + key.Bangou + " に" + batch + "を追加します。よろしいですか？"
                : "伝票No " + key.Bangou + " の" + batch + "を更新します。よろしいですか？";
            if (!GamenUtil.Confirm(this, msg))
            {
                return;
            }
            SaveBatch(key, data.BatchNo, data.RuikeiBatchNo, data.KeiryoJikoku, data.NeriRyo, GetMeisaiData(), _isShinki);
            ShowBatchIchiran();
            SelectBatch(key, data.BatchNo);
            GamenUtil.ShowInfo(this, "登録しました。");
        }

        /// <summary>
        /// 削除ボタンの処理。表示中のバッチを削除する
        /// </summary>
        private void Sakujo()
        {
            DenpyoKey? key = GetSentakuKey();
            int? batchNo = NyuryokuCheck.IsSeisu(txtBatchNo.Text, KETA_BATCH_NO) ? NyuryokuCheck.ToInt(txtBatchNo.Text) : null;
            if (_isShinki || key == null || batchNo == null || !IsBatchSonzai(key, batchNo.Value))
            {
                GamenUtil.ShowNyuryokuError(this, "削除するバッチを一覧から選んでください。", dgvBatch);
                return;
            }
            if (!GamenUtil.Confirm(this, "伝票No " + key.Bangou + " のバッチ数 " + batchNo + " のバッチを削除します。よろしいですか？", true))
            {
                return;
            }
            DeleteBatch(key, batchNo.Value);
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
            GamenUtil.BindCombo(cboShukkaNo, GetShukkaList(GetSentakuShukkaBi()), "DENPYO_NO", "HYOJI");
            DataTable batch = ShowBatchIchiran();
            DenpyoKey? key = batch.Rows.Count > 0 ? DenpyoKey.Parse(GetSentakuShukkaBi(), DbAccess.ToStr(batch.Rows[0]["DENPYO_NO"])) : null;
            if (key != null)
            {
                SelectBatch(key, DbAccess.ToInt(batch.Rows[0]["BATCH_NO"]) ?? 0);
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

        /// <summary>選んでいる伝票のキー（未選択は null）。出荷日は上で選んでいる日</summary>
        private DenpyoKey? GetSentakuKey()
        {
            return DenpyoKey.Parse(GetSentakuShukkaBi(), DbAccess.ToStr(cboShukkaNo.SelectedValue));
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
        /// バッチ一覧の行（伝票とバッチ数）を選んで、そのバッチを表示する
        /// （バッチ数は伝票の中の番号なので、伝票番号とバッチ数の両方で探す）
        /// </summary>
        internal void SelectBatch(DenpyoKey key, int batchNo)
        {
            // 先に DB から読む（読めなかったときは、一覧の選択も入力欄も変えない）
            BatchYomikomi yomikomi = YomuBatch(key, batchNo);
            dgvBatch.ClearSelection();
            foreach (DataGridViewRow row in dgvBatch.Rows)
            {
                if (DbAccess.ToStr(row.Cells[colBatchShukkaNo.Name].Value) == key.Bangou &&
                    DbAccess.ToStr(row.Cells[colBatchBatchNo.Name].Value) == batchNo.ToString())
                {
                    dgvBatch.CurrentCell = row.Cells[colBatchKeiryoJikoku.Name];
                    row.Selected = true;
                    break;
                }
            }
            ShowBatch(key, batchNo, yomikomi);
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
                DenpyoKey? key = DenpyoKey.Parse(GetSentakuShukkaBi(), DbAccess.ToStr(drv["DENPYO_NO"]));
                int batchNo = DbAccess.ToInt(drv["BATCH_NO"]) ?? 0;
                if (key != null)
                {
                    ShowBatch(key, batchNo, YomuBatch(key, batchNo));
                }
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "バッチを読み込めませんでした。", ex);
            }
        }

        /// <summary>
        /// 表示するバッチの、DB から読んだ値（当日累計バッチ数・計量時刻・練量・ビンごとの値）
        /// </summary>
        private sealed record BatchYomikomi(int? RuikeiBatchNo, string KeiryoJikoku, decimal? NeriRyo, DataTable Meisai);

        /// <summary>表示するバッチの値を DB から全部読む（画面は変えない）</summary>
        private static BatchYomikomi YomuBatch(DenpyoKey key, int batchNo)
        {
            return new BatchYomikomi(GetRuikeiBatchNo(key, batchNo), GetKeiryoJikoku(key, batchNo),
                GetNeriRyo(key, batchNo), GetMeisai(key, batchNo));
        }

        /// <summary>
        /// 登録済みのバッチを表示する（伝票とバッチ数は変えられない。当日累計バッチ数は直せる）。
        /// 値は先に YomuBatch で全部読んでおき、ここでは DB を読まずに画面の状態をまとめて切り替える
        /// （読む途中で DB の例外が出たときに、新規の状態や入力途中の値と食い違わないようにするため）
        /// </summary>
        private void ShowBatch(DenpyoKey key, int batchNo, BatchYomikomi yomikomi)
        {
            _isShinki = false;
            GamenUtil.SelectCombo(cboShukkaNo, key.Bangou);
            cboShukkaNo.Enabled = false;
            lblShukkaJoho.Text = GetShukkaJoho();
            txtBatchNo.Text = batchNo.ToString();
            txtBatchNo.ReadOnly = true;
            txtRuikeiBatchNo.Text = yomikomi.RuikeiBatchNo?.ToString() ?? "";
            txtRuikeiBatchNo.ReadOnly = false;
            txtKeiryoJikoku.Text = yomikomi.KeiryoJikoku;
            txtNeriRyo.Text = NyuryokuCheck.FormatSuchi(yomikomi.NeriRyo, KETA_NERI_SHOSU);
            ShowMeisai(yomikomi.Meisai);
        }

        /// <summary>
        /// 新規バッチの入力状態にする。伝票はその日の伝票から選ぶ（表示していたバッチの伝票を初めから選んでおく）。
        /// 当日累計バッチ数はその出荷日の最大＋1、バッチ数はその伝票の最大＋1（どちらも変えてもよい）
        /// </summary>
        internal void ShowShinkiBatch()
        {
            DenpyoKey? key = GetSentakuKey();
            _isShinki = true;
            dgvBatch.ClearSelection();
            GamenUtil.SelectCombo(cboShukkaNo, key?.Bangou ?? "");
            cboShukkaNo.Enabled = true;
            lblShukkaJoho.Text = GetShukkaJoho();
            txtBatchNo.Text = key == null ? "" : GetNextBatchNo(key).ToString();
            txtBatchNo.ReadOnly = false;
            txtRuikeiBatchNo.Text = GetNextRuikeiBatchNo(GetSentakuShukkaBi()).ToString();
            txtRuikeiBatchNo.ReadOnly = false;
            txtKeiryoJikoku.Text = "";
            txtNeriRyo.Text = "";
            // まだないバッチ（伝票なし）を読むと、使用中のビンが空欄で並ぶ
            ShowMeisai(GetMeisai(null, 0));
        }

        /// <summary>
        /// 新規のバッチで伝票を選び直したとき、伝票の情報とバッチ数の初期値（その伝票の最大＋1）を出し直す
        /// </summary>
        internal void ChangeShinkiShukka()
        {
            lblShukkaJoho.Text = GetShukkaJoho();
            DenpyoKey? key = GetSentakuKey();
            if (_isShinki && key != null)
            {
                txtBatchNo.Text = GetNextBatchNo(key).ToString();
            }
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
            txtRuikeiBatchNo.Text = "";
            txtRuikeiBatchNo.ReadOnly = true;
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
                    DbAccess.ToStr(row["BIN_KIGO"]),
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

        /// <summary>当日累計バッチ数・バッチ数・計量時刻・練量のチェック</summary>
        private bool CheckBatch()
        {
            if (!CheckBangou(txtRuikeiBatchNo, "当日累計バッチ数", KETA_RUIKEI_BATCH_NO) || !CheckBangou(txtBatchNo, "バッチ数", KETA_BATCH_NO))
            {
                return false;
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

        /// <summary>番号（必須、1 以上の整数、keta 桁以内）のチェック</summary>
        private bool CheckBangou(TextBox txt, string komoku, int keta)
        {
            if (!GamenUtil.CheckSuchi(this, txt, komoku, true, keta, 0))
            {
                return false;
            }
            if (NyuryokuCheck.ToInt(txt.Text) < 1)
            {
                return GamenUtil.ShowNyuryokuError(this, komoku + "は 1 以上を入力してください。", txt);
            }
            return true;
        }

        /// <summary>
        /// 新規のバッチ数が、その伝票ですでに使われていないかのチェック（同じ伝票の既存のバッチを丸ごと置き換えない）
        /// </summary>
        private bool CheckBatchNoJufuku()
        {
            if (!_isShinki)
            {
                return true;
            }
            DenpyoKey key = GetSentakuKey()!;
            int batchNo = NyuryokuCheck.ToInt(txtBatchNo.Text);
            if (!IsBatchSonzai(key, batchNo))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "バッチ数 " + batchNo + " は、伝票No " + key.Bangou + " ですでに使っています。\n" +
                "バッチ数は伝票の中の番号です。ほかの番号（次の番号は " + GetNextBatchNo(key) + "）を入力してください。",
                txtBatchNo);
        }

        /// <summary>
        /// 当日累計バッチ数が、その出荷日のほかのバッチと重ならないかのチェック。
        /// 登録済みのバッチで番号を変えていないときは調べない（前の版の DB で重なっていても、ほかの値は直せるようにする）
        /// </summary>
        private bool CheckRuikeiBatchNoJufuku()
        {
            DenpyoKey key = GetSentakuKey()!;
            int batchNo = NyuryokuCheck.ToInt(txtBatchNo.Text);
            int ruikei = NyuryokuCheck.ToInt(txtRuikeiBatchNo.Text);
            if (!_isShinki && GetRuikeiBatchNo(key, batchNo) == ruikei)
            {
                return true;
            }
            string shiyoNo = GetRuikeiShiyoDenpyoNo(GetSentakuShukkaBi(), ruikei, key, batchNo);
            if (shiyoNo == "")
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "当日累計バッチ数 " + ruikei + " は、この出荷日に伝票No " + shiyoNo + " で使っています。\n" +
                "当日累計バッチ数は1日の通し番号です。ほかの番号（次の番号は " + GetNextRuikeiBatchNo(GetSentakuShukkaBi()) + "）を入力してください。",
                txtRuikeiBatchNo);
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
                Key = GetSentakuKey(),
                BatchNo = NyuryokuCheck.ToInt(txtBatchNo.Text),
                RuikeiBatchNo = NyuryokuCheck.ToInt(txtRuikeiBatchNo.Text),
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
    }
}
