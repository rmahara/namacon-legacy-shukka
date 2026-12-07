using System.Data;
using LegacyShukka.Common;
using LegacyShukka.Report;

namespace LegacyShukka.Master
{
    /// <summary>
    /// 計量ビンマスタ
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
        private const int KETA_ZAIRYO_MEI = 20;

        /// <summary>新規のビンを入力しているときは true（一覧のビンを表示しているときは false）</summary>
        private bool _isShinki;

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
        }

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
                // 使用中のビンの小数桁を減らすときは、そのことを知らせて「いいえ」を既定にする
                string? keikoku = GetKetaGenshoKakunin(data);
                if (keikoku != null)
                {
                    msg = keikoku + "\n\n" + msg;
                }
                if (!GamenUtil.Confirm(this, msg, keikoku != null))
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
                && CheckKeta(txtKeiryoKeta, "計量値の小数桁")
                && CheckKeta(txtTanniKeta, "単位量の小数桁");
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
            };
        }

        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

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
                "SELECT BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, TANNI_KETA, SHIYO_FLG FROM M_BIN ORDER BY BIN_NO");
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
                      "TANNI_KETA = @TANNI_KETA, SHIYO_FLG = @SHIYO_FLG WHERE BIN_NO = @BIN_NO"
                    : "INSERT INTO M_BIN (BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, TANNI_KETA, SHIYO_FLG) " +
                      "VALUES (@BIN_NO, @ZAIRYO_KBN, @ZAIRYO_MEI, @KEIRYO_KETA, @TANNI_KETA, @SHIYO_FLG)";
                DbAccess.Execute(cn, tran, sql,
                    DbAccess.P("@BIN_NO", data.BinNo),
                    DbAccess.P("@ZAIRYO_KBN", data.ZairyoKbn),
                    DbAccess.P("@ZAIRYO_MEI", data.ZairyoMei),
                    DbAccess.P("@KEIRYO_KETA", data.KeiryoKeta),
                    DbAccess.P("@TANNI_KETA", data.TanniKeta),
                    DbAccess.P("@SHIYO_FLG", data.IsShiyo ? 1 : 0));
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
        /// 使用を外したビンも数に入れる（帳票の列を取るため）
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
