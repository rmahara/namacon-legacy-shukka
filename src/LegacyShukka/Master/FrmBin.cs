using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Master
{
    /// <summary>
    /// 計量ビンマスタ。
    /// 材料名はそのビンに入れている実際の材料名（例: 砕石2005、陸砂）。「粗骨材①」のような配合表の列の名前は持たない
    /// （材料区分と区分の中のビン番号の順番から TanniryoCalc.GetRetsuMei で作る）。
    /// ビン記号と、配合情報で「配合表単位量に反映」するときに材料区分の単位量を分ける比率もここで登録する
    /// </summary>
    public partial class FrmBin : Form
    {
        // ビン番号の範囲（帳票の列が 13 ビン固定なので、1～13 だけ登録できる）
        internal const int BIN_NO_MIN = 1;
        internal const int BIN_NO_MAX = 13;

        // 小数桁の上限
        private const int KETA_MAX = 4;

        // 入力欄の桁数
        private const int KETA_BIN_NO = 2;
        internal const int KETA_ZAIRYO_MEI = 20;
        internal const int KETA_BIN_KIGO = 5;

        // 比率（%）の桁（整数3桁、小数1桁）と、材料区分の比率の合計
        private const int KETA_HIRITSU_SEISU = 3;
        private const int KETA_HIRITSU_SHOSU = 1;
        private const decimal HIRITSU_GOKEI = 100m;

        /// <summary>新規のビンを入力しているときは true（一覧のビンを表示しているときは false）</summary>
        private bool _isShinki;

        public FrmBin()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            dgvIchiran.AutoGenerateColumns = false;
        }

        // ============================================================
        // イベント
        // ============================================================

        private void FrmBin_Load(object? sender, EventArgs e)
        {
            try
            {
                ShokiHyoji();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "ビンの一覧を読み込めませんでした。", ex);
            }
        }

        private void FrmBin_Shown(object? sender, EventArgs e)
        {
            // 開いた直後は一覧を選んでいない状態にする（新規入力の状態）
            dgvIchiran.ClearSelection();
            txtBinNo.Focus();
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
            ClearInput();
            dgvIchiran.ClearSelection();
            txtBinNo.Focus();
        }

        private void btnToroku_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!InputCheck() || !CheckShinkiJufuku())
                {
                    return;
                }
                var data = GetInputData();
                // 材料区分ごとのビンの数は帳票の列の数まで
                string? jogenError = GetKbnJogenError(data);
                if (jogenError != null)
                {
                    GamenUtil.ShowNyuryokuError(this, jogenError, cboZairyoKbn);
                    return;
                }
                // 新規か更新かは画面の状態で決める（存在チェックだけで決めると、既存のビンを上書きする）
                string msg = _isShinki
                    ? "ビン番号 " + data.BinNo + " を追加します。よろしいですか？"
                    : "ビン番号 " + data.BinNo + " を更新します。よろしいですか？";
                // 使用中のビンの小数桁を減らすとき、材料区分の比率の合計が 100 でないときは、
                // そのことを知らせて「いいえ」を既定にする（エラーにはしない）
                string[] keikoku = new[] { GetKetaGenshoKakunin(data), GetHiritsuGokeiKakunin(data) }
                    .OfType<string>().ToArray();
                if (keikoku.Length > 0)
                {
                    msg = string.Join("\n\n", keikoku) + "\n\n" + msg;
                }
                if (!GamenUtil.Confirm(this, msg, keikoku.Length > 0))
                {
                    return;
                }
                SaveBin(data, _isShinki);
                // 登録したビンを表示している状態（更新）にする
                _isShinki = false;
                txtBinNo.ReadOnly = true;
                ShowIchiran(data.BinNo.ToString());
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
                int? binNo = NyuryokuCheck.IsSeisu(txtBinNo.Text, KETA_BIN_NO) ? NyuryokuCheck.ToInt(txtBinNo.Text) : null;
                if (binNo == null || !IsSonzai(binNo.Value))
                {
                    GamenUtil.ShowNyuryokuError(this, "削除するビンを一覧から選んでください。", dgvIchiran);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(binNo.Value);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, "ビン番号 " + binNo + " を削除します。よろしいですか？", true))
                {
                    return;
                }
                DeleteBin(binNo.Value);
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
            GamenUtil.BindCombo(cboZairyoKbn, GetZairyoKbnList(), "ZAIRYO_KBN", "HYOJI");
            ShowIchiran("");
            ClearInput();
        }

        /// <summary>
        /// 一覧を表示する。sentakuNo があればその行を選ぶ
        /// </summary>
        internal void ShowIchiran(string sentakuNo)
        {
            dgvIchiran.DataSource = GetIchiran();
            GamenUtil.SelectIchiranRow(dgvIchiran, colBinNo.Name, sentakuNo);
        }

        /// <summary>
        /// 一覧を作り直してビンを選び、入力欄に表示する
        /// </summary>
        internal void SelectBin(int binNo)
        {
            ShowIchiran(binNo.ToString());
            ShowSentakuGyo();
        }

        /// <summary>
        /// 入力欄を空にして、新規入力の状態にする
        /// </summary>
        private void ClearInput()
        {
            _isShinki = true;
            txtBinNo.ReadOnly = false;
            txtBinNo.Text = "";
            cboZairyoKbn.SelectedIndex = -1;
            txtZairyoMei.Text = "";
            txtKeiryoKeta.Text = "";
            txtTanniKeta.Text = "";
            txtBinKigo.Text = "";
            txtHiritsu.Text = "";
            chkShiyoFlg.Checked = true;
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
            txtBinNo.Text = DbAccess.ToStr(drv["BIN_NO"]);
            txtBinNo.ReadOnly = true;
            GamenUtil.SelectCombo(cboZairyoKbn, DbAccess.ToStr(drv["ZAIRYO_KBN"]));
            txtZairyoMei.Text = DbAccess.ToStr(drv["ZAIRYO_MEI"]);
            txtKeiryoKeta.Text = DbAccess.ToStr(drv["KEIRYO_KETA"]);
            txtTanniKeta.Text = DbAccess.ToStr(drv["TANNI_KETA"]);
            txtBinKigo.Text = DbAccess.ToStr(drv["BIN_KIGO"]);
            txtHiritsu.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["HIRITSU"]), KETA_HIRITSU_SHOSU);
            chkShiyoFlg.Checked = DbAccess.ToInt(drv["SHIYO_FLG"]) == 1;
        }

        /// <summary>
        /// 入力チェック。エラーならメッセージを出してその欄にフォーカスを移し、false を返す
        /// </summary>
        private bool InputCheck()
        {
            return CheckBinNo()
                && GamenUtil.CheckCombo(this, cboZairyoKbn, "材料区分")
                && GamenUtil.CheckMojiretsu(this, txtZairyoMei, "材料名", true, KETA_ZAIRYO_MEI)
                && CheckBinKigo()
                && CheckKeta(txtKeiryoKeta, "計量値の小数桁")
                && CheckKeta(txtTanniKeta, "単位量の小数桁")
                && CheckHiritsu();
        }

        /// <summary>
        /// ビン記号のチェック（必須、半角英数字 5 文字以内、ほかのビンと重ならない）。
        /// CheckBinNo のあとに呼ぶこと（ビン番号は整数として正しい）
        /// </summary>
        private bool CheckBinKigo()
        {
            if (!IsBinKigoOk(txtBinKigo.Text))
            {
                return GamenUtil.ShowNyuryokuError(this,
                    "ビン記号は半角英数字 " + KETA_BIN_KIGO + " 文字以内で入力してください（例: G1）。", txtBinKigo);
            }
            if (IsBinKigoJufuku(txtBinKigo.Text, NyuryokuCheck.ToInt(txtBinNo.Text)))
            {
                return GamenUtil.ShowNyuryokuError(this,
                    "ビン記号 " + txtBinKigo.Text.Trim() + " はほかのビンで使われています。", txtBinKigo);
            }
            return true;
        }

        /// <summary>比率のチェック（空欄可。0 より大きく 100 以下の小数1桁まで）</summary>
        private bool CheckHiritsu()
        {
            if (IsHiritsuOk(txtHiritsu.Text))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "比率は 0 より大きく 100 以下の数値（小数1桁まで）を入力してください。空欄でもかまいません。", txtHiritsu);
        }

        /// <summary>ビン番号のチェック（1～13）</summary>
        private bool CheckBinNo()
        {
            if (!GamenUtil.CheckSuchi(this, txtBinNo, "ビン番号", true, KETA_BIN_NO, 0))
            {
                return false;
            }
            int binNo = NyuryokuCheck.ToInt(txtBinNo.Text);
            if (binNo < BIN_NO_MIN || binNo > BIN_NO_MAX)
            {
                return GamenUtil.ShowNyuryokuError(this,
                    "ビン番号は " + BIN_NO_MIN + "～" + BIN_NO_MAX + " で入力してください（帳票の列が " + BIN_NO_MAX + " ビン分のため）。", txtBinNo);
            }
            return true;
        }

        /// <summary>
        /// 新規のとき、ビン番号がまだ登録されていないかのチェック（新規のつもりで既存のビンを置き換えない）。
        /// CheckBinNo のあとに呼ぶこと（ビン番号は整数として正しい）
        /// </summary>
        private bool CheckShinkiJufuku()
        {
            int binNo = NyuryokuCheck.ToInt(txtBinNo.Text);
            if (!_isShinki || !IsSonzai(binNo))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "ビン番号 " + binNo + " はすでに登録されています。\n" +
                "そのビンを直すときは、一覧から選んでください。", txtBinNo);
        }

        /// <summary>小数桁のチェック（0～4）</summary>
        private bool CheckKeta(TextBox txt, string komoku)
        {
            if (!GamenUtil.CheckSuchi(this, txt, komoku, true, 1, 0))
            {
                return false;
            }
            if (NyuryokuCheck.ToInt(txt.Text) > KETA_MAX)
            {
                return GamenUtil.ShowNyuryokuError(this, komoku + "は 0～" + KETA_MAX + " で入力してください。", txt);
            }
            return true;
        }

        /// <summary>
        /// 入力欄の値を取り出す
        /// </summary>
        private BinData GetInputData()
        {
            return new BinData
            {
                BinNo = NyuryokuCheck.ToInt(txtBinNo.Text),
                ZairyoKbn = NyuryokuCheck.ToInt(DbAccess.ToStr(cboZairyoKbn.SelectedValue)),
                ZairyoMei = txtZairyoMei.Text.Trim(),
                KeiryoKeta = NyuryokuCheck.ToInt(txtKeiryoKeta.Text),
                TanniKeta = NyuryokuCheck.ToInt(txtTanniKeta.Text),
                IsShiyo = chkShiyoFlg.Checked,
                BinKigo = txtBinKigo.Text.Trim(),
                Hiritsu = NyuryokuCheck.ToDecimalOrNull(txtHiritsu.Text),
            };
        }
    }
}
