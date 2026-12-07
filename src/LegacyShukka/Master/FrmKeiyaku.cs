using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Master
{
    /// <summary>
    /// 契約マスタ（現場情報）
    /// </summary>
    public partial class FrmKeiyaku : Form
    {
        // 入力欄の桁数
        private const int KETA_KEIYAKU_CD = 10;
        private const int KETA_SEKOSHA_MEI = 50;
        private const int KETA_GENBA_MEI = 50;
        private const int KETA_GENBA_JUSHO = 100;
        private const int KETA_TEL = 20;
        private const int KETA_BIKO = 200;

        /// <summary>新規の契約を入力しているときは true（一覧の契約を表示しているときは false）</summary>
        private bool _isShinki;

        /// <summary>
        /// 契約の1件分の値
        /// </summary>
        internal sealed class KeiyakuData
        {
            public string KeiyakuCd { get; set; } = "";
            public string SekoshaMei { get; set; } = "";
            public string GenbaMei { get; set; } = "";
            public string GenbaJusho { get; set; } = "";
            public string Tel { get; set; } = "";
            public string Biko { get; set; } = "";
        }

        public FrmKeiyaku()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            dgvIchiran.AutoGenerateColumns = false;
        }

        // ============================================================
        // イベント
        // ============================================================

        private void FrmKeiyaku_Load(object? sender, EventArgs e)
        {
            try
            {
                ShokiHyoji();
            }
            catch (Exception ex)
            {
                GamenUtil.ShowException(this, "契約の一覧を読み込めませんでした。", ex);
            }
        }

        private void FrmKeiyaku_Shown(object? sender, EventArgs e)
        {
            // 開いた直後は一覧を選んでいない状態にする（新規入力の状態）
            dgvIchiran.ClearSelection();
            txtKeiyakuCd.Focus();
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
            // キーボードで行を移したときだけ表示する（一覧を作り直したときの選択では表示しない）
            if (dgvIchiran.Focused)
            {
                ShowSentakuGyo();
            }
        }

        private void btnShinki_Click(object? sender, EventArgs e)
        {
            ClearInput();
            dgvIchiran.ClearSelection();
            txtKeiyakuCd.Focus();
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
                // 新規か更新かは画面の状態で決める（存在チェックだけで決めると、既存の契約を上書きする）
                string msg = _isShinki
                    ? "契約コード " + data.KeiyakuCd + " を追加します。よろしいですか？"
                    : "契約コード " + data.KeiyakuCd + " を更新します。よろしいですか？";
                if (!GamenUtil.Confirm(this, msg))
                {
                    return;
                }
                SaveKeiyaku(data, _isShinki);
                // 登録した契約を表示している状態（更新）にする
                _isShinki = false;
                txtKeiyakuCd.ReadOnly = true;
                ShowIchiran(data.KeiyakuCd);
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
                string keiyakuCd = txtKeiyakuCd.Text.Trim();
                if (keiyakuCd == "" || !IsSonzai(keiyakuCd))
                {
                    GamenUtil.ShowNyuryokuError(this, "削除する契約を一覧から選んでください。", dgvIchiran);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(keiyakuCd);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, "契約コード " + keiyakuCd + " を削除します。よろしいですか？", true))
                {
                    return;
                }
                DeleteKeiyaku(keiyakuCd);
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
        /// 開いたときの表示（一覧を作り、新規入力の状態にする）
        /// </summary>
        internal void ShokiHyoji()
        {
            ShowIchiran("");
            ClearInput();
        }

        /// <summary>
        /// 一覧を表示する。sentakuCd があればその行を選ぶ
        /// </summary>
        internal void ShowIchiran(string sentakuCd)
        {
            dgvIchiran.DataSource = GetIchiran();
            GamenUtil.SelectIchiranRow(dgvIchiran, colKeiyakuCd.Name, sentakuCd);
        }

        /// <summary>
        /// 入力欄を空にして、新規入力の状態にする
        /// </summary>
        private void ClearInput()
        {
            _isShinki = true;
            txtKeiyakuCd.ReadOnly = false;
            txtKeiyakuCd.Text = "";
            txtSekoshaMei.Text = "";
            txtGenbaMei.Text = "";
            txtGenbaJusho.Text = "";
            txtTel.Text = "";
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
            _isShinki = false;
            txtKeiyakuCd.Text = DbAccess.ToStr(drv["KEIYAKU_CD"]);
            txtKeiyakuCd.ReadOnly = true;
            txtSekoshaMei.Text = DbAccess.ToStr(drv["SEKOSHA_MEI"]);
            txtGenbaMei.Text = DbAccess.ToStr(drv["GENBA_MEI"]);
            txtGenbaJusho.Text = DbAccess.ToStr(drv["GENBA_JUSHO"]);
            txtTel.Text = DbAccess.ToStr(drv["TEL"]);
            txtBiko.Text = DbAccess.ToStr(drv["BIKO"]);
        }

        /// <summary>
        /// 入力チェック。エラーならメッセージを出してその欄にフォーカスを移し、false を返す
        /// </summary>
        private bool InputCheck()
        {
            return GamenUtil.CheckCode(this, txtKeiyakuCd, "契約コード", KETA_KEIYAKU_CD)
                && GamenUtil.CheckMojiretsu(this, txtSekoshaMei, "施工者名", true, KETA_SEKOSHA_MEI)
                && GamenUtil.CheckMojiretsu(this, txtGenbaMei, "現場名", true, KETA_GENBA_MEI)
                && GamenUtil.CheckMojiretsu(this, txtGenbaJusho, "現場住所", false, KETA_GENBA_JUSHO)
                && CheckTel()
                && GamenUtil.CheckMojiretsu(this, txtBiko, "備考", false, KETA_BIKO);
        }

        /// <summary>
        /// 新規のとき、契約コードがまだ登録されていないかのチェック（新規のつもりで既存の契約を置き換えない）
        /// </summary>
        private bool CheckShinkiJufuku()
        {
            string keiyakuCd = txtKeiyakuCd.Text.Trim();
            if (!_isShinki || !IsSonzai(keiyakuCd))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "契約コード " + keiyakuCd + " はすでに登録されています。\n" +
                "その契約を直すときは、一覧から選んでください。", txtKeiyakuCd);
        }

        /// <summary>
        /// 電話のチェック（半角数字とハイフン）
        /// </summary>
        private bool CheckTel()
        {
            if (!GamenUtil.CheckMojiretsu(this, txtTel, "電話", false, KETA_TEL))
            {
                return false;
            }
            string tel = txtTel.Text.Trim();
            if (tel != "" && !System.Text.RegularExpressions.Regex.IsMatch(tel, @"^[0-9\-]+$"))
            {
                return GamenUtil.ShowNyuryokuError(this, "電話は半角数字とハイフンで入力してください。", txtTel);
            }
            return true;
        }

        /// <summary>
        /// 入力欄の値を取り出す
        /// </summary>
        private KeiyakuData GetInputData()
        {
            return new KeiyakuData
            {
                KeiyakuCd = txtKeiyakuCd.Text.Trim(),
                SekoshaMei = txtSekoshaMei.Text.Trim(),
                GenbaMei = txtGenbaMei.Text.Trim(),
                GenbaJusho = txtGenbaJusho.Text.Trim(),
                Tel = txtTel.Text.Trim(),
                Biko = txtBiko.Text.Trim(),
            };
        }

        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

        /// <summary>一覧のデータ（契約コード順）</summary>
        internal static DataTable GetIchiran()
        {
            return DbAccess.Query(
                "SELECT KEIYAKU_CD, SEKOSHA_MEI, GENBA_MEI, GENBA_JUSHO, TEL, BIKO FROM M_KEIYAKU ORDER BY KEIYAKU_CD");
        }

        /// <summary>契約コードが登録済みか</summary>
        internal static bool IsSonzai(string keiyakuCd)
        {
            return DbHojo.Exists("SELECT COUNT(*) FROM M_KEIYAKU WHERE KEIYAKU_CD = @KEIYAKU_CD",
                DbAccess.P("@KEIYAKU_CD", keiyakuCd));
        }

        /// <summary>
        /// 登録する（トランザクション）。
        /// isShinki が true（新規）のときは追加し、契約コードがすでにあれば例外にする（既存の契約を置き換えない）。
        /// false（一覧の契約を直す）のときは、契約コードがあれば更新、なければ追加
        /// </summary>
        internal static void SaveKeiyaku(KeiyakuData data, bool isShinki)
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                bool isSonzai = DbHojo.Exists(cn, tran, "SELECT COUNT(*) FROM M_KEIYAKU WHERE KEIYAKU_CD = @KEIYAKU_CD",
                    DbAccess.P("@KEIYAKU_CD", data.KeiyakuCd));
                if (isShinki && isSonzai)
                {
                    throw new InvalidOperationException("契約コード " + data.KeiyakuCd + " はすでに登録されています。");
                }
                string sql = isSonzai
                    ? "UPDATE M_KEIYAKU SET SEKOSHA_MEI = @SEKOSHA_MEI, GENBA_MEI = @GENBA_MEI, GENBA_JUSHO = @GENBA_JUSHO, " +
                      "TEL = @TEL, BIKO = @BIKO WHERE KEIYAKU_CD = @KEIYAKU_CD"
                    : "INSERT INTO M_KEIYAKU (KEIYAKU_CD, SEKOSHA_MEI, GENBA_MEI, GENBA_JUSHO, TEL, BIKO) " +
                      "VALUES (@KEIYAKU_CD, @SEKOSHA_MEI, @GENBA_MEI, @GENBA_JUSHO, @TEL, @BIKO)";
                DbAccess.Execute(cn, tran, sql,
                    DbAccess.P("@KEIYAKU_CD", data.KeiyakuCd),
                    DbAccess.P("@SEKOSHA_MEI", data.SekoshaMei),
                    DbAccess.P("@GENBA_MEI", data.GenbaMei),
                    DbAccess.P("@GENBA_JUSHO", data.GenbaJusho),
                    DbAccess.P("@TEL", data.Tel),
                    DbAccess.P("@BIKO", data.Biko));
            });
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 出荷予定・出荷実績で使われている契約は削除できない
        /// </summary>
        internal static string? GetSakujoFukaRiyu(string keiyakuCd)
        {
            long jisseki = DbHojo.Count("SELECT COUNT(*) FROM T_JISSEKI WHERE KEIYAKU_CD = @KEIYAKU_CD",
                DbAccess.P("@KEIYAKU_CD", keiyakuCd));
            if (jisseki > 0)
            {
                return "この契約は出荷実績（" + jisseki + " 件）で使われているため、削除できません。";
            }
            long yotei = DbHojo.Count("SELECT COUNT(*) FROM T_YOTEI WHERE KEIYAKU_CD = @KEIYAKU_CD",
                DbAccess.P("@KEIYAKU_CD", keiyakuCd));
            if (yotei > 0)
            {
                return "この契約は出荷予定（" + yotei + " 件）で使われているため、削除できません。";
            }
            return null;
        }

        /// <summary>削除する（削除できるかは GetSakujoFukaRiyu で先に調べること）</summary>
        internal static void DeleteKeiyaku(string keiyakuCd)
        {
            DbAccess.Execute("DELETE FROM M_KEIYAKU WHERE KEIYAKU_CD = @KEIYAKU_CD", DbAccess.P("@KEIYAKU_CD", keiyakuCd));
        }
    }
}
