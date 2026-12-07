using System.Data;
using System.Globalization;
using LegacyShukka.Common;

namespace LegacyShukka.Report
{
    /// <summary>
    /// 単位量計量印字記録 出力条件
    /// </summary>
    public partial class FrmTanniryoJoken : Form
    {
        /// <summary>合否判定基準の入力欄（添字 0 が材料区分 1 セメント … 5 が区分 6 混和剤）</summary>
        private readonly TextBox[] _txtKijun;

        /// <summary>合否判定基準の項目名（エラーメッセージに使う）</summary>
        private static readonly string[] KIJUN_MEI = { "セメント", "混和材", "水", "細骨材", "粗骨材", "混和剤" };

        public FrmTanniryoJoken()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            _txtKijun = new[] { txtKijun1, txtKijun2, txtKijun3, txtKijun4, txtKijun5, txtKijun6 };
        }

        // ============================================================
        // 画面の初期表示
        // ============================================================

        private void FrmTanniryoJoken_Load(object? sender, EventArgs e)
        {
            foreach (string msg in ShokiHyoji())
            {
                MessageBox.Show(msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 初期表示（出荷日、合否判定基準、差の桁）。失敗したときのメッセージを返す（問題なければ空）。
        /// 出荷日の初期表示に失敗しても、合否判定基準と差の桁は表示する
        /// </summary>
        internal IReadOnlyList<string> ShokiHyoji()
        {
            var errors = new List<string>();
            try
            {
                SetShokiShukkaBi();
            }
            catch (Exception ex)
            {
                errors.Add("出荷日の初期表示に失敗しました。\n" + ex.Message);
            }
            try
            {
                HyojiSettei();
            }
            catch (Exception ex)
            {
                errors.Add("合否判定基準と差の桁の表示に失敗しました。\n" + ex.Message);
            }
            return errors;
        }

        /// <summary>
        /// 出荷日の初期値: 出荷実績の最小日〜最大日（実績がなければ今日〜今日）。
        /// DateTimePicker の MinDate〜MaxDate に収める（年を打ち間違えた実績があっても例外にしない）
        /// </summary>
        private void SetShokiShukkaBi()
        {
            DataTable dt = DbAccess.Query("SELECT MIN(SHUKKA_BI) AS BI_MIN, MAX(SHUKKA_BI) AS BI_MAX FROM T_JISSEKI");
            DateTime kyo = DateTime.Today;
            DateTime biMin = kyo;
            DateTime biMax = kyo;
            if (dt.Rows.Count > 0)
            {
                biMin = GamenUtil.ToHizuke(dt.Rows[0]["BI_MIN"]) ?? kyo;
                biMax = GamenUtil.ToHizuke(dt.Rows[0]["BI_MAX"]) ?? kyo;
            }
            dtpShukkaBiFrom.Value = GamenUtil.GetHaniNaiHizuke(dtpShukkaBiFrom, biMin);
            dtpShukkaBiTo.Value = GamenUtil.GetHaniNaiHizuke(dtpShukkaBiTo, biMax);
        }

        /// <summary>M_SETTEI の合否判定基準と差の桁を表示する</summary>
        private void HyojiSettei()
        {
            for (int i = 0; i < _txtKijun.Length; i++)
            {
                decimal kijun = Settei.GetHanteiKijun(i + Settei.ZAIRYO_KBN_MIN);
                _txtKijun[i].Text = kijun.ToString("0.############", CultureInfo.InvariantCulture);
            }
            txtGosaKeta.Text = Settei.GosaInjiKeta.ToString(CultureInfo.InvariantCulture);
        }

        // ============================================================
        // ボタン
        // ============================================================

        private void btnPreview_Click(object? sender, EventArgs e)
        {
            if (!CheckNyuryoku(out decimal[] kijun, out int gosaKeta))
            {
                return;
            }

            try
            {
                HozonSettei(kijun, gosaKeta);
                IReadOnlyList<string> shukkaNoList = TanniryoCalc.GetShukkaNoList(
                    dtpShukkaBiFrom.Value.Date, dtpShukkaBiTo.Value.Date, txtShukkaNoFrom.Text, txtShukkaNoTo.Text);
                if (shukkaNoList.Count == 0)
                {
                    MessageBox.Show("条件に合う出荷実績がありません。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using var frm = new FrmTanniryoPreview(shukkaNoList, chkKijunInji.Checked);
                frm.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("プレビューの準備に失敗しました。\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClose_Click(object? sender, EventArgs e)
        {
            Close();
        }

        // ============================================================
        // 入力チェックと保存
        // ============================================================

        /// <summary>
        /// 入力をチェックする。エラーはメッセージを出して、その入力欄にフォーカスを移す
        /// </summary>
        /// <param name="kijun">合否判定基準（添字 0 が材料区分 1）</param>
        /// <param name="gosaKeta">差の小数桁</param>
        /// <returns>問題なければ true</returns>
        private bool CheckNyuryoku(out decimal[] kijun, out int gosaKeta)
        {
            kijun = new decimal[_txtKijun.Length];
            gosaKeta = 0;

            string? msg = TanniryoJokenCheck.CheckShukkaBi(dtpShukkaBiFrom.Value, dtpShukkaBiTo.Value);
            if (msg != null)
            {
                return ShowError(msg, dtpShukkaBiFrom);
            }
            msg = TanniryoJokenCheck.CheckShukkaNo(txtShukkaNoFrom.Text, txtShukkaNoTo.Text);
            if (msg != null)
            {
                return ShowError(msg, txtShukkaNoFrom);
            }
            for (int i = 0; i < _txtKijun.Length; i++)
            {
                if (!TanniryoJokenCheck.TryParseKijun(_txtKijun[i].Text, out kijun[i]))
                {
                    return ShowError("合否判定基準（" + KIJUN_MEI[i] + "）は 0 以上の数値を入力してください。", _txtKijun[i]);
                }
            }
            if (!TanniryoJokenCheck.TryParseGosaKeta(txtGosaKeta.Text, out gosaKeta))
            {
                string hani = TanniryoJokenCheck.GOSA_KETA_MIN + "～" + TanniryoJokenCheck.GOSA_KETA_MAX;
                return ShowError("差の小数桁は " + hani + " の整数を入力してください。", txtGosaKeta);
            }
            return true;
        }

        /// <summary>エラーメッセージを出してフォーカスを移す。常に false を返す</summary>
        private bool ShowError(string msg, Control ctl)
        {
            MessageBox.Show(msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ctl.Focus();
            return false;
        }

        /// <summary>合否判定基準と差の桁を M_SETTEI に保存する</summary>
        private static void HozonSettei(decimal[] kijun, int gosaKeta)
        {
            for (int i = 0; i < kijun.Length; i++)
            {
                Settei.SetHanteiKijun(i + Settei.ZAIRYO_KBN_MIN, kijun[i]);
            }
            Settei.SetValue(Settei.KEY_GOSA_INJI_KETA, gosaKeta.ToString(CultureInfo.InvariantCulture));
        }
    }
}
