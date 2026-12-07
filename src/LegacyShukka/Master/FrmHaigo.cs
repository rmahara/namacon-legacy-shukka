using System.Data;
using LegacyShukka.Common;

namespace LegacyShukka.Master
{
    /// <summary>
    /// 配合情報
    /// </summary>
    public partial class FrmHaigo : Form
    {
        // 入力欄の桁数
        private const int KETA_HAIGO_NO = 10;
        private const int KETA_YOBIKATA = 30;
        private const int KETA_SEISU_3 = 3;
        private const int KETA_CEMENT_SHURUI = 30;
        private const int KETA_BIKO = 200;

        // 容積割増の桁（整数1桁、小数3桁。例: 1.018）
        private const int KETA_WARIMASHI_SEISU = 1;
        private const int KETA_WARIMASHI_SHOSU = 3;

        // 細骨材率（%）の桁と範囲（整数3桁、小数1桁。0〜100）
        private const int KETA_SAIKOTSUZAI_SEISU = 3;
        private const int KETA_SAIKOTSUZAI_SHOSU = 1;
        private const decimal SAIKOTSUZAI_RITSU_MAX = 100m;

        /// <summary>新規の配合を入力しているときは true（一覧の配合を表示しているときは false）</summary>
        private bool _isShinki;

        /// <summary>
        /// 配合の1件分の値
        /// </summary>
        internal sealed class HaigoData
        {
            public string HaigoNo { get; set; } = "";
            public string Yobikata { get; set; } = "";
            public int? YobiKyodo { get; set; }
            public int? Slump { get; set; }
            public int? SaidaiSunpo { get; set; }
            public string CementShurui { get; set; } = "";
            public decimal YosekiWarimashi { get; set; }
            public string Biko { get; set; } = "";
            /// <summary>細骨材率（%）。空欄は null</summary>
            public decimal? SaikotsuzaiRitsu { get; set; }
        }

        public FrmHaigo()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            dgvIchiran.AutoGenerateColumns = false;
        }

        // ============================================================
        // イベント
        // ============================================================

        private void FrmHaigo_Load(object? sender, EventArgs e)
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

        private void FrmHaigo_Shown(object? sender, EventArgs e)
        {
            // 開いた直後は一覧を選んでいない状態にする（新規入力の状態）
            dgvIchiran.ClearSelection();
            txtHaigoNo.Focus();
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
            txtHaigoNo.Focus();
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
                // 新規か更新かは画面の状態で決める（存在チェックだけで決めると、既存の配合を上書きする）
                string msg = _isShinki
                    ? "配合番号 " + data.HaigoNo + " を追加します。よろしいですか？"
                    : "配合番号 " + data.HaigoNo + " を更新します。よろしいですか？";
                if (!GamenUtil.Confirm(this, msg))
                {
                    return;
                }
                SaveHaigo(data, _isShinki);
                // 登録した配合を表示している状態（更新）にする
                _isShinki = false;
                txtHaigoNo.ReadOnly = true;
                ShowIchiran(data.HaigoNo);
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
                string haigoNo = txtHaigoNo.Text.Trim();
                if (haigoNo == "" || !IsSonzai(haigoNo))
                {
                    GamenUtil.ShowNyuryokuError(this, "削除する配合を一覧から選んでください。", dgvIchiran);
                    return;
                }
                string? riyu = GetSakujoFukaRiyu(haigoNo);
                if (riyu != null)
                {
                    GamenUtil.ShowNyuryokuError(this, riyu, null);
                    return;
                }
                if (!GamenUtil.Confirm(this, GetSakujoKakuninMsg(haigoNo), true))
                {
                    return;
                }
                DeleteHaigo(haigoNo);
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
        /// 一覧を表示する。sentakuNo があればその行を選ぶ
        /// </summary>
        internal void ShowIchiran(string sentakuNo)
        {
            dgvIchiran.DataSource = GetIchiran();
            GamenUtil.SelectIchiranRow(dgvIchiran, colHaigoNo.Name, sentakuNo);
        }

        /// <summary>
        /// 入力欄を空にして、新規入力の状態にする
        /// </summary>
        private void ClearInput()
        {
            _isShinki = true;
            txtHaigoNo.ReadOnly = false;
            txtHaigoNo.Text = "";
            txtYobikata.Text = "";
            txtYobiKyodo.Text = "";
            txtSlump.Text = "";
            txtSaidaiSunpo.Text = "";
            txtCementShurui.Text = "";
            txtYosekiWarimashi.Text = "";
            txtSaikotsuzaiRitsu.Text = "";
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
            txtHaigoNo.Text = DbAccess.ToStr(drv["HAIGO_NO"]);
            txtHaigoNo.ReadOnly = true;
            txtYobikata.Text = DbAccess.ToStr(drv["YOBIKATA"]);
            txtYobiKyodo.Text = DbAccess.ToStr(drv["YOBI_KYODO"]);
            txtSlump.Text = DbAccess.ToStr(drv["SLUMP"]);
            txtSaidaiSunpo.Text = DbAccess.ToStr(drv["SAIDAI_SUNPO"]);
            txtCementShurui.Text = DbAccess.ToStr(drv["CEMENT_SHURUI"]);
            txtYosekiWarimashi.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["YOSEKI_WARIMASHI"]), KETA_WARIMASHI_SHOSU);
            txtSaikotsuzaiRitsu.Text = NyuryokuCheck.FormatSuchi(DbAccess.ToDecimal(drv["SAIKOTSUZAI_RITSU"]), KETA_SAIKOTSUZAI_SHOSU);
            txtBiko.Text = DbAccess.ToStr(drv["BIKO"]);
        }

        /// <summary>
        /// 入力チェック。エラーならメッセージを出してその欄にフォーカスを移し、false を返す
        /// </summary>
        private bool InputCheck()
        {
            return GamenUtil.CheckCode(this, txtHaigoNo, "配合番号", KETA_HAIGO_NO)
                && GamenUtil.CheckMojiretsu(this, txtYobikata, "呼び方", true, KETA_YOBIKATA)
                && GamenUtil.CheckSuchi(this, txtYobiKyodo, "呼び強度", false, KETA_SEISU_3, 0)
                && GamenUtil.CheckSuchi(this, txtSlump, "スランプ", false, KETA_SEISU_3, 0)
                && GamenUtil.CheckSuchi(this, txtSaidaiSunpo, "粗骨材の最大寸法", false, KETA_SEISU_3, 0)
                && GamenUtil.CheckMojiretsu(this, txtCementShurui, "セメントの種類", false, KETA_CEMENT_SHURUI)
                && CheckYosekiWarimashi()
                && CheckSaikotsuzaiRitsu()
                && GamenUtil.CheckMojiretsu(this, txtBiko, "備考", false, KETA_BIKO);
        }

        /// <summary>
        /// 新規のとき、配合番号がまだ登録されていないかのチェック（新規のつもりで既存の配合を置き換えない）
        /// </summary>
        private bool CheckShinkiJufuku()
        {
            string haigoNo = txtHaigoNo.Text.Trim();
            if (!_isShinki || !IsSonzai(haigoNo))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "配合番号 " + haigoNo + " はすでに登録されています。\n" +
                "その配合を直すときは、一覧から選んでください。", txtHaigoNo);
        }

        /// <summary>
        /// 容積割増のチェック。単位量の計算で割る数に使うので 0 は不可
        /// </summary>
        private bool CheckYosekiWarimashi()
        {
            if (!GamenUtil.CheckSuchi(this, txtYosekiWarimashi, "容積割増", true, KETA_WARIMASHI_SEISU, KETA_WARIMASHI_SHOSU))
            {
                return false;
            }
            if (NyuryokuCheck.ToDecimal(txtYosekiWarimashi.Text) <= 0)
            {
                return GamenUtil.ShowNyuryokuError(this, "容積割増は 0 より大きい値を入力してください。", txtYosekiWarimashi);
            }
            return true;
        }

        /// <summary>
        /// 細骨材率のチェック（空欄可。0〜100 の小数1桁まで）
        /// </summary>
        private bool CheckSaikotsuzaiRitsu()
        {
            if (IsSaikotsuzaiRitsuOk(txtSaikotsuzaiRitsu.Text))
            {
                return true;
            }
            return GamenUtil.ShowNyuryokuError(this,
                "細骨材率は 0〜100 の数値（小数1桁まで）を入力してください。空欄でもかまいません。", txtSaikotsuzaiRitsu);
        }

        /// <summary>
        /// 細骨材率の入力が正しいか（空欄、または 0〜100 の小数1桁までの数値なら true）
        /// </summary>
        internal static bool IsSaikotsuzaiRitsuOk(string text)
        {
            if (!NyuryokuCheck.IsHissu(text))
            {
                return true;
            }
            if (!NyuryokuCheck.IsSuchi(text, KETA_SAIKOTSUZAI_SEISU, KETA_SAIKOTSUZAI_SHOSU))
            {
                return false;
            }
            decimal ritsu = NyuryokuCheck.ToDecimal(text);
            return ritsu >= 0m && ritsu <= SAIKOTSUZAI_RITSU_MAX;
        }

        /// <summary>
        /// 入力欄の値を取り出す
        /// </summary>
        private HaigoData GetInputData()
        {
            return new HaigoData
            {
                HaigoNo = txtHaigoNo.Text.Trim(),
                Yobikata = txtYobikata.Text.Trim(),
                YobiKyodo = NyuryokuCheck.ToIntOrNull(txtYobiKyodo.Text),
                Slump = NyuryokuCheck.ToIntOrNull(txtSlump.Text),
                SaidaiSunpo = NyuryokuCheck.ToIntOrNull(txtSaidaiSunpo.Text),
                CementShurui = txtCementShurui.Text.Trim(),
                YosekiWarimashi = NyuryokuCheck.ToDecimal(txtYosekiWarimashi.Text),
                SaikotsuzaiRitsu = NyuryokuCheck.ToDecimalOrNull(txtSaikotsuzaiRitsu.Text),
                Biko = txtBiko.Text.Trim(),
            };
        }

        /// <summary>
        /// 削除の確認メッセージ。配合表単位量もいっしょに消えることを知らせる
        /// </summary>
        private static string GetSakujoKakuninMsg(string haigoNo)
        {
            long tanni = DbHojo.Count("SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE HAIGO_NO = @HAIGO_NO",
                DbAccess.P("@HAIGO_NO", haigoNo));
            string msg = "配合番号 " + haigoNo + " を削除します。";
            if (tanni > 0)
            {
                msg += "\nこの配合の配合表単位量（" + tanni + " 件）もいっしょに削除します。";
            }
            return msg + "\nよろしいですか？";
        }

        // ============================================================
        // DB の処理（テストから呼ぶので internal static にしている）
        // ============================================================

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
        /// 登録する（トランザクション）。
        /// isShinki が true（新規）のときは追加し、配合番号がすでにあれば例外にする（既存の配合を置き換えない）。
        /// false（一覧の配合を直す）のときは、配合番号があれば更新、なければ追加
        /// </summary>
        internal static void SaveHaigo(HaigoData data, bool isShinki)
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
            });
        }

        /// <summary>
        /// 削除できない理由を返す。削除できるときは null。
        /// 出荷予定・出荷実績で使われている配合は削除できない
        /// </summary>
        internal static string? GetSakujoFukaRiyu(string haigoNo)
        {
            long jisseki = DbHojo.Count("SELECT COUNT(*) FROM T_JISSEKI WHERE HAIGO_NO = @HAIGO_NO",
                DbAccess.P("@HAIGO_NO", haigoNo));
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
