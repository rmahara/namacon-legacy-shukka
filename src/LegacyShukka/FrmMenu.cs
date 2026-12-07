using LegacyShukka.Common;
using LegacyShukka.Master;
using LegacyShukka.Report;
using LegacyShukka.Shukka;

namespace LegacyShukka
{
    /// <summary>
    /// メニュー
    /// </summary>
    public partial class FrmMenu : Form
    {
        public FrmMenu()
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
        }

        // ---- マスタ ----

        private void btnKeiyaku_Click(object? sender, EventArgs e)
        {
            OpenForm<FrmKeiyaku>();
        }

        private void btnHaigo_Click(object? sender, EventArgs e)
        {
            OpenForm<FrmHaigo>();
        }

        private void btnHaigoTanni_Click(object? sender, EventArgs e)
        {
            OpenForm<FrmHaigoTanni>();
        }

        private void btnBin_Click(object? sender, EventArgs e)
        {
            OpenForm<FrmBin>();
        }

        // ---- 出荷 ----

        private void btnYotei_Click(object? sender, EventArgs e)
        {
            OpenForm<FrmYotei>();
        }

        private void btnJisseki_Click(object? sender, EventArgs e)
        {
            OpenForm<FrmJisseki>();
        }

        private void btnDokaju_Click(object? sender, EventArgs e)
        {
            OpenForm<FrmDokaju>();
        }

        // ---- 帳票 ----

        private void btnTanniryo_Click(object? sender, EventArgs e)
        {
            OpenForm<FrmTanniryoJoken>();
        }

        private void btnShuryo_Click(object? sender, EventArgs e)
        {
            Close();
        }

        /// <summary>
        /// 画面をモーダルで開く
        /// </summary>
        private void OpenForm<T>() where T : Form, new()
        {
            try
            {
                using var frm = new T();
                frm.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("画面を開けませんでした。\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
