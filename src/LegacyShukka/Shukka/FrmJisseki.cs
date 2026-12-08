using System.Data;
using LegacyShukka.Common;
using LegacyShukka.Report;

namespace LegacyShukka.Shukka
{
    /// <summary>
    /// 出荷実績（伝票）。伝票は出荷予定の子で、キーは 予定のキー（出荷日＋出荷No＋枝番）＋累計台数（その予定の何台目か）。
    /// 伝票No は累計台数の数字（例: 2）で、出荷No-枝番（例: 001-01）は予定の欄・一覧の「出荷No」の列に別に出す。
    /// 当日伝票累計台数（その日の伝票の通し番号）も出す（入力はできない）。
    /// 出荷日を選ぶ → その日の伝票を発時刻順に一覧 → 行を選んで直すか「新規」で追加する。
    /// 新規のときはその日の予定を選び、累計台数は登録時にその予定の最大＋1、当日伝票累計台数はその日の最大＋1 を振る。
    /// 契約・配合は予定のもの（この画面では変えない）
    /// </summary>
    public partial class FrmJisseki : Form
    {
        /// <summary>出荷日を画面の処理で変えている間は true（日付を変えたときの再表示をしない）</summary>
        private bool _isHizukeSettei;

        /// <summary>新規の伝票を入力しているときは true（一覧の伝票を表示しているときは false）</summary>
        private bool _isShinki;

        /// <summary>表示している登録済みの伝票のキー（新規入力のときは null）</summary>
        private DenpyoKey? _sentakuKey;

        /// <summary>新規の伝票を入力している状態か（テストで使う）</summary>
        internal bool IsShinki => _isShinki;

        // 入力欄の桁数
        private const int KETA_SHA_BAN = 10;

        // 製造量の桁（整数2桁、小数2桁。m³）
        private const int KETA_SEIZO_SEISU = 2;
        private const int KETA_SEIZO_SHOSU = 2;

        // 契約コード・配合番号の入力欄とコンボボックスの連動（予定の契約・配合を出すだけ。入力はできない）
        private readonly CodeComboRendo _keiyakuRendo;
        private readonly CodeComboRendo _haigoRendo;

        /// <summary>
        /// 出荷実績の1件分の値
        /// </summary>
        internal sealed class JissekiData
        {
            /// <summary>親の予定のキー</summary>
            public YoteiKey Yotei { get; set; } = new("", 0, 0);

            /// <summary>累計台数（その予定の何台目か。新規のときは登録時に振るので 0 でよい）</summary>
            public int RuikeiDaisu { get; set; }
            public string ShaBan { get; set; } = "";
            public decimal SeizoRyo { get; set; }
            public string HatsuJikoku { get; set; } = "";

            /// <summary>伝票のキー（登録済みの伝票を直すとき）</summary>
            public DenpyoKey Key => DenpyoKey.Of(Yotei, RuikeiDaisu);
        }

        public FrmJisseki()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            dgvIchiran.AutoGenerateColumns = false;
            _keiyakuRendo = new CodeComboRendo(txtKeiyakuCd, cboKeiyaku, "契約コード");
            _haigoRendo = new CodeComboRendo(txtHaigoNo, cboHaigo, "配合番号");
            // 伝票No・出荷日・当日伝票累計台数・契約・配合はキーか自動で振る値か予定の値なので、入力はできない
            foreach (var txt in new[] { txtShukkaNo, txtShukkaBi, txtTojitsuRuikeiDaisu, txtKeiyakuCd, txtHaigoNo })
            {
                txt.ReadOnly = true;
                txt.TabStop = false;
            }
            cboKeiyaku.Enabled = false;
            cboHaigo.Enabled = false;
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
            cboShukkaNoEdaban.Focus();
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

        private void cboShukkaNoEdaban_SelectionChangeCommitted(object? sender, EventArgs e)
        {
            try
            {
                ChangeYotei();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "予定の情報を読み込めませんでした。", ex);
            }
        }

        private void btnShinki_Click(object? sender, EventArgs e)
        {
            ShowShinki();
            cboShukkaNoEdaban.Focus();
        }

        private void btnNonyusho_Click(object? sender, EventArgs e)
        {
            // 一覧で選んでいる伝票の納入書をプレビューする（設計書 7-2）
            DenpyoKey? key = GetNonyushoTaishoKey();
            if (key == null)
            {
                GamenUtil.ShowNyuryokuError(this, "納入書を出す伝票を一覧から選んでください。", dgvIchiran);
                return;
            }
            using var frm = new FrmNonyushoPreview(key);
            frm.ShowDialog(this);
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
                // 新規か更新かは画面の状態で決める
                string msg = _isShinki
                    ? "予定 " + data.Yotei.Bangou + " の伝票を追加します。よろしいですか？"
                    : data.Key.Hyoji + " を更新します。よろしいですか？";
                if (!GamenUtil.Confirm(this, msg))
                {
                    return;
                }
                DenpyoKey key = SaveJisseki(data, _isShinki);
                // 登録した伝票を表示している状態（更新）にする
                ShowIchiran(dtpShukkaBi.Value.Date, key);
                ShowSentakuGyo();
                GamenUtil.ShowInfo(this, "登録しました（" + key.Hyoji + "）。");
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
                DenpyoKey? key = _sentakuKey;
                if (_isShinki || key == null || !IsSonzai(key))
                {
                    GamenUtil.ShowNyuryokuError(this, "削除する出荷実績を一覧から選んでください。", dgvIchiran);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(key);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, key.Hyoji + " を削除します。よろしいですか？", true))
                {
                    return;
                }
                DeleteJisseki(key);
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
            GamenUtil.BindCombo(cboKeiyaku, ComboList.GetKeiyakuList(), "KEIYAKU_CD", "HYOJI");
            GamenUtil.BindCombo(cboHaigo, ComboList.GetHaigoList(), "HAIGO_NO", "HYOJI");
            ShowShukkaBi(GamenUtil.ToHizuke(GetSaishinShukkaBi()) ?? DateTime.Today);
        }

        /// <summary>
        /// 出荷日の一覧を出して、新規入力の状態にする（日付を変えたとき、削除したとき）
        /// </summary>
        internal void ShowShukkaBi(DateTime shukkaBi)
        {
            ShowIchiran(shukkaBi, null);
            ClearInput();
        }

        /// <summary>
        /// 出荷日を shukkaBi にして、その日の予定（コンボボックス）と伝票の一覧を表示する。sentaku があればその行を選ぶ
        /// </summary>
        private void ShowIchiran(DateTime shukkaBi, DenpyoKey? sentaku)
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
            GamenUtil.BindCombo(cboShukkaNoEdaban, GetYoteiList(GetSentakuShukkaBi()), "YOTEI_BANGOU", "HYOJI");
            dgvIchiran.DataSource = GetIchiran(GetSentakuShukkaBi());
            SelectIchiranGyo(sentaku);
        }

        /// <summary>一覧で伝票のキーが sentaku の行を選ぶ（null か、一覧にないときは何も選ばない）</summary>
        private void SelectIchiranGyo(DenpyoKey? sentaku)
        {
            dgvIchiran.ClearSelection();
            foreach (DataGridViewRow row in dgvIchiran.Rows)
            {
                if (sentaku != null && row.DataBoundItem is DataRowView drv && ToKey(drv) == sentaku)
                {
                    dgvIchiran.CurrentCell = row.Cells[colHatsuJikoku.Name];
                    row.Selected = true;
                    return;
                }
            }
        }

        /// <summary>選んでいる出荷日（yyyy-MM-dd）</summary>
        private string GetSentakuShukkaBi()
        {
            return GamenUtil.ToHizukeMojiretsu(dtpShukkaBi.Value);
        }

        /// <summary>
        /// 納入書の対象（一覧で選んでいる伝票のキー）。選んでいなければ null
        /// </summary>
        internal DenpyoKey? GetNonyushoTaishoKey()
        {
            if (dgvIchiran.SelectedRows.Count == 0 || dgvIchiran.SelectedRows[0].DataBoundItem is not DataRowView drv)
            {
                return null;
            }
            return ToKey(drv);
        }

        /// <summary>一覧の行の伝票のキー</summary>
        private static DenpyoKey ToKey(DataRowView drv)
        {
            return new DenpyoKey(DbAccess.ToStr(drv["SHUKKA_BI"]), DbAccess.ToInt(drv["SHUKKA_NO"]) ?? 0,
                DbAccess.ToInt(drv["EDABAN"]) ?? 0, DbAccess.ToInt(drv["RUIKEI_DAISU"]) ?? 0);
        }

        /// <summary>
        /// 新規入力の状態にする。出荷日は選んでいる出荷日
        /// </summary>
        internal void ShowShinki()
        {
            ClearInput();
            dgvIchiran.ClearSelection();
        }

        /// <summary>
        /// 入力欄を空にして、新規入力の状態にする（出荷日は選んでいる出荷日。予定はその日の予定から選ぶ）
        /// </summary>
        private void ClearInput()
        {
            _isShinki = true;
            _sentakuKey = null;
            txtShukkaNo.Text = "";
            cboShukkaNoEdaban.SelectedIndex = -1;
            cboShukkaNoEdaban.Enabled = true;
            txtShukkaBi.Text = GetSentakuShukkaBi();
            _keiyakuRendo.Clear();
            _haigoRendo.Clear();
            txtShaBan.Text = "";
            txtSeizoRyo.Text = "";
            txtTojitsuRuikeiDaisu.Text = "";
            txtHatsuJikoku.Text = "";
        }

        /// <summary>
        /// 新規の伝票で予定を選んだとき、予定の契約・配合と、振る予定の伝票No（その予定の累計台数の最大＋1）と
        /// 当日伝票累計台数（その日の最大＋1）を出す。登録までにほかの PC が伝票を足すと、実際に振る番号は変わる
        /// </summary>
        internal void ChangeYotei()
        {
            if (!_isShinki || cboShukkaNoEdaban.SelectedItem is not DataRowView drv)
            {
                return;
            }
            _keiyakuRendo.SetCode(DbAccess.ToStr(drv["KEIYAKU_CD"]));
            _haigoRendo.SetCode(DbAccess.ToStr(drv["HAIGO_NO"]));
            YoteiKey? yotei = GetSentakuYotei();
            if (yotei != null)
            {
                txtShukkaNo.Text = DenpyoKey.Of(yotei, GetNextRuikeiDaisu(yotei)).DenpyoNo;
                txtTojitsuRuikeiDaisu.Text = GetNextTojitsuRuikeiDaisu(yotei.ShukkaBi).ToString();
            }
        }

        /// <summary>選んでいる予定のキー（未選択は null）</summary>
        private YoteiKey? GetSentakuYotei()
        {
            return YoteiKey.Parse(GetSentakuShukkaBi(), DbAccess.ToStr(cboShukkaNoEdaban.SelectedValue));
        }

        /// <summary>
        /// 一覧で選んだ行を入力欄に表示する（予定は変えられない）
        /// </summary>
        private void ShowSentakuGyo()
        {
            if (dgvIchiran.SelectedRows.Count == 0 || dgvIchiran.SelectedRows[0].DataBoundItem is not DataRowView drv)
            {
                return;
            }
            _isShinki = false;
            _sentakuKey = ToKey(drv);
            txtShukkaNo.Text = _sentakuKey.DenpyoNo;
            GamenUtil.SelectCombo(cboShukkaNoEdaban, _sentakuKey.Yotei.Bangou);
            cboShukkaNoEdaban.Enabled = false;
            txtShukkaBi.Text = _sentakuKey.ShukkaBi;
            _keiyakuRendo.SetCode(DbAccess.ToStr(drv["KEIYAKU_CD"]));
            _haigoRendo.SetCode(DbAccess.ToStr(drv["HAIGO_NO"]));
            txtShaBan.Text = DbAccess.ToStr(drv["SHA_BAN"]);
            txtSeizoRyo.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["SEIZO_RYO"]), KETA_SEIZO_SHOSU);
            txtTojitsuRuikeiDaisu.Text = DbAccess.ToStr(drv["TOJITSU_RUIKEI_DAISU"]);
            txtHatsuJikoku.Text = DbAccess.ToStr(drv["HATSU_JIKOKU"]);
        }

        /// <summary>
        /// 入力チェック。エラーならメッセージを出してその欄にフォーカスを移し、false を返す
        /// </summary>
        private bool InputCheck()
        {
            return CheckYotei()
                && GamenUtil.CheckMojiretsu(this, txtShaBan, "車番", true, KETA_SHA_BAN)
                && CheckSeizoRyo()
                && GamenUtil.CheckTime(this, txtHatsuJikoku, "発時刻", true);
        }

        /// <summary>新規のとき、予定を選んでいるかのチェック（その日に予定がなければ、先に出荷予定の画面で登録する）</summary>
        private bool CheckYotei()
        {
            if (!_isShinki)
            {
                return true;
            }
            if (cboShukkaNoEdaban.Items.Count == 0)
            {
                return GamenUtil.ShowNyuryokuError(this,
                    "この出荷日の出荷予定がありません。先に「出荷予定」の画面で予定を登録してください。", dtpShukkaBi);
            }
            return GamenUtil.CheckCombo(this, cboShukkaNoEdaban, "予定");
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

        /// <summary>
        /// 入力欄の値を取り出す（新規は選んだ予定、更新は表示している伝票のキー）
        /// </summary>
        private JissekiData GetInputData()
        {
            return new JissekiData
            {
                Yotei = _isShinki ? GetSentakuYotei()! : _sentakuKey!.Yotei,
                RuikeiDaisu = _isShinki ? 0 : _sentakuKey!.RuikeiDaisu,
                ShaBan = txtShaBan.Text.Trim(),
                SeizoRyo = NyuryokuCheck.ToDecimal(txtSeizoRyo.Text),
                HatsuJikoku = txtHatsuJikoku.Text.Trim(),
            };
        }
    }
}
