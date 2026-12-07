namespace LegacyShukka
{
    partial class FrmMenu
    {
        /// <summary>
        /// 必要なデザイナー変数です。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 使用中のリソースをすべてクリーンアップします。
        /// </summary>
        /// <param name="disposing">マネージド リソースを破棄する場合は true を指定し、その他の場合は false を指定します。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows フォーム デザイナーで生成されたコード

        /// <summary>
        /// デザイナー サポートに必要なメソッドです。このメソッドの内容を
        /// コード エディターで変更しないでください。
        /// </summary>
        private void InitializeComponent()
        {
            lblTitle = new Label();
            grpMaster = new GroupBox();
            btnKeiyaku = new Button();
            btnHaigo = new Button();
            btnHaigoTanni = new Button();
            btnBin = new Button();
            grpShukka = new GroupBox();
            btnYotei = new Button();
            btnJisseki = new Button();
            btnDokaju = new Button();
            grpChohyo = new GroupBox();
            btnTanniryo = new Button();
            btnShuryo = new Button();
            grpMaster.SuspendLayout();
            grpShukka.SuspendLayout();
            grpChohyo.SuspendLayout();
            SuspendLayout();
            //
            // lblTitle
            //
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("MS UI Gothic", 14.25F, FontStyle.Bold, GraphicsUnit.Point, 128);
            lblTitle.Location = new Point(12, 12);
            lblTitle.Name = "lblTitle";
            lblTitle.Size = new Size(144, 19);
            lblTitle.TabIndex = 0;
            lblTitle.Text = "生コン出荷管理";
            //
            // grpMaster
            //
            grpMaster.Controls.Add(btnKeiyaku);
            grpMaster.Controls.Add(btnHaigo);
            grpMaster.Controls.Add(btnHaigoTanni);
            grpMaster.Controls.Add(btnBin);
            grpMaster.Location = new Point(12, 48);
            grpMaster.Name = "grpMaster";
            grpMaster.Size = new Size(210, 200);
            grpMaster.TabIndex = 1;
            grpMaster.TabStop = false;
            grpMaster.Text = "マスタ";
            //
            // btnKeiyaku
            //
            btnKeiyaku.Location = new Point(20, 25);
            btnKeiyaku.Name = "btnKeiyaku";
            btnKeiyaku.Size = new Size(170, 30);
            btnKeiyaku.TabIndex = 0;
            btnKeiyaku.Text = "契約マスタ（現場情報）";
            btnKeiyaku.UseVisualStyleBackColor = true;
            btnKeiyaku.Click += btnKeiyaku_Click;
            //
            // btnHaigo
            //
            btnHaigo.Location = new Point(20, 65);
            btnHaigo.Name = "btnHaigo";
            btnHaigo.Size = new Size(170, 30);
            btnHaigo.TabIndex = 1;
            btnHaigo.Text = "配合情報";
            btnHaigo.UseVisualStyleBackColor = true;
            btnHaigo.Click += btnHaigo_Click;
            //
            // btnHaigoTanni
            //
            btnHaigoTanni.Location = new Point(20, 105);
            btnHaigoTanni.Name = "btnHaigoTanni";
            btnHaigoTanni.Size = new Size(170, 30);
            btnHaigoTanni.TabIndex = 2;
            btnHaigoTanni.Text = "配合表単位量マスタ";
            btnHaigoTanni.UseVisualStyleBackColor = true;
            btnHaigoTanni.Click += btnHaigoTanni_Click;
            //
            // btnBin
            //
            btnBin.Location = new Point(20, 145);
            btnBin.Name = "btnBin";
            btnBin.Size = new Size(170, 30);
            btnBin.TabIndex = 3;
            btnBin.Text = "計量ビンマスタ";
            btnBin.UseVisualStyleBackColor = true;
            btnBin.Click += btnBin_Click;
            //
            // grpShukka
            //
            grpShukka.Controls.Add(btnYotei);
            grpShukka.Controls.Add(btnJisseki);
            grpShukka.Controls.Add(btnDokaju);
            grpShukka.Location = new Point(234, 48);
            grpShukka.Name = "grpShukka";
            grpShukka.Size = new Size(210, 200);
            grpShukka.TabIndex = 2;
            grpShukka.TabStop = false;
            grpShukka.Text = "出荷";
            //
            // btnYotei
            //
            btnYotei.Location = new Point(20, 25);
            btnYotei.Name = "btnYotei";
            btnYotei.Size = new Size(170, 30);
            btnYotei.TabIndex = 0;
            btnYotei.Text = "出荷予定";
            btnYotei.UseVisualStyleBackColor = true;
            btnYotei.Click += btnYotei_Click;
            //
            // btnJisseki
            //
            btnJisseki.Location = new Point(20, 65);
            btnJisseki.Name = "btnJisseki";
            btnJisseki.Size = new Size(170, 30);
            btnJisseki.TabIndex = 1;
            btnJisseki.Text = "出荷実績";
            btnJisseki.UseVisualStyleBackColor = true;
            btnJisseki.Click += btnJisseki_Click;
            //
            // btnDokaju
            //
            btnDokaju.Location = new Point(20, 105);
            btnDokaju.Name = "btnDokaju";
            btnDokaju.Size = new Size(170, 30);
            btnDokaju.TabIndex = 2;
            btnDokaju.Text = "動荷重（表面水含む）";
            btnDokaju.UseVisualStyleBackColor = true;
            btnDokaju.Click += btnDokaju_Click;
            //
            // grpChohyo
            //
            grpChohyo.Controls.Add(btnTanniryo);
            grpChohyo.Location = new Point(456, 48);
            grpChohyo.Name = "grpChohyo";
            grpChohyo.Size = new Size(210, 200);
            grpChohyo.TabIndex = 3;
            grpChohyo.TabStop = false;
            grpChohyo.Text = "帳票";
            //
            // btnTanniryo
            //
            btnTanniryo.Location = new Point(20, 25);
            btnTanniryo.Name = "btnTanniryo";
            btnTanniryo.Size = new Size(170, 30);
            btnTanniryo.TabIndex = 0;
            btnTanniryo.Text = "単位量計量印字記録";
            btnTanniryo.UseVisualStyleBackColor = true;
            btnTanniryo.Click += btnTanniryo_Click;
            //
            // btnShuryo
            //
            btnShuryo.Location = new Point(566, 262);
            btnShuryo.Name = "btnShuryo";
            btnShuryo.Size = new Size(100, 30);
            btnShuryo.TabIndex = 4;
            btnShuryo.Text = "終了";
            btnShuryo.UseVisualStyleBackColor = true;
            btnShuryo.Click += btnShuryo_Click;
            //
            // FrmMenu
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(680, 306);
            Controls.Add(lblTitle);
            Controls.Add(grpMaster);
            Controls.Add(grpShukka);
            Controls.Add(grpChohyo);
            Controls.Add(btnShuryo);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "FrmMenu";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "生コン出荷管理 メニュー";
            grpMaster.ResumeLayout(false);
            grpShukka.ResumeLayout(false);
            grpChohyo.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblTitle;
        private GroupBox grpMaster;
        private Button btnKeiyaku;
        private Button btnHaigo;
        private Button btnHaigoTanni;
        private Button btnBin;
        private GroupBox grpShukka;
        private Button btnYotei;
        private Button btnJisseki;
        private Button btnDokaju;
        private GroupBox grpChohyo;
        private Button btnTanniryo;
        private Button btnShuryo;
    }
}
