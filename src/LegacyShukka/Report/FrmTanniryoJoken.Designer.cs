namespace LegacyShukka.Report
{
    partial class FrmTanniryoJoken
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
            lblShukkaBi = new Label();
            dtpShukkaBiFrom = new DateTimePicker();
            lblKara1 = new Label();
            dtpShukkaBiTo = new DateTimePicker();
            lblShukkaNo = new Label();
            txtShukkaNoFrom = new TextBox();
            lblKara2 = new Label();
            txtShukkaNoTo = new TextBox();
            lblShukkaNoSetsumei = new Label();
            chkKijunInji = new CheckBox();
            grpKijun = new GroupBox();
            lblKijun1 = new Label();
            txtKijun1 = new TextBox();
            lblPct1 = new Label();
            lblKijun2 = new Label();
            txtKijun2 = new TextBox();
            lblPct2 = new Label();
            lblKijun3 = new Label();
            txtKijun3 = new TextBox();
            lblPct3 = new Label();
            lblKijun4 = new Label();
            txtKijun4 = new TextBox();
            lblPct4 = new Label();
            lblKijun5 = new Label();
            txtKijun5 = new TextBox();
            lblPct5 = new Label();
            lblKijun6 = new Label();
            txtKijun6 = new TextBox();
            lblPct6 = new Label();
            lblGosaKeta = new Label();
            txtGosaKeta = new TextBox();
            lblGosaKetaHani = new Label();
            lblKijunSetsumei = new Label();
            btnPreview = new Button();
            btnClose = new Button();
            grpKijun.SuspendLayout();
            SuspendLayout();
            //
            // lblShukkaBi
            //
            lblShukkaBi.AutoSize = true;
            lblShukkaBi.Location = new Point(20, 24);
            lblShukkaBi.Name = "lblShukkaBi";
            lblShukkaBi.Size = new Size(41, 12);
            lblShukkaBi.TabIndex = 0;
            lblShukkaBi.Text = "出荷日";
            //
            // dtpShukkaBiFrom
            //
            dtpShukkaBiFrom.Format = DateTimePickerFormat.Short;
            dtpShukkaBiFrom.Location = new Point(100, 20);
            dtpShukkaBiFrom.Name = "dtpShukkaBiFrom";
            dtpShukkaBiFrom.Size = new Size(120, 19);
            dtpShukkaBiFrom.TabIndex = 1;
            //
            // lblKara1
            //
            lblKara1.AutoSize = true;
            lblKara1.Location = new Point(228, 24);
            lblKara1.Name = "lblKara1";
            lblKara1.Size = new Size(17, 12);
            lblKara1.TabIndex = 2;
            lblKara1.Text = "～";
            //
            // dtpShukkaBiTo
            //
            dtpShukkaBiTo.Format = DateTimePickerFormat.Short;
            dtpShukkaBiTo.Location = new Point(252, 20);
            dtpShukkaBiTo.Name = "dtpShukkaBiTo";
            dtpShukkaBiTo.Size = new Size(120, 19);
            dtpShukkaBiTo.TabIndex = 3;
            //
            // lblShukkaNo
            //
            lblShukkaNo.AutoSize = true;
            lblShukkaNo.Location = new Point(20, 56);
            lblShukkaNo.Name = "lblShukkaNo";
            lblShukkaNo.Size = new Size(41, 12);
            lblShukkaNo.TabIndex = 4;
            lblShukkaNo.Text = "出荷No";
            //
            // txtShukkaNoFrom
            //
            txtShukkaNoFrom.Location = new Point(100, 52);
            txtShukkaNoFrom.MaxLength = 9;
            txtShukkaNoFrom.Name = "txtShukkaNoFrom";
            txtShukkaNoFrom.Size = new Size(120, 19);
            txtShukkaNoFrom.TabIndex = 5;
            //
            // lblKara2
            //
            lblKara2.AutoSize = true;
            lblKara2.Location = new Point(228, 56);
            lblKara2.Name = "lblKara2";
            lblKara2.Size = new Size(17, 12);
            lblKara2.TabIndex = 6;
            lblKara2.Text = "～";
            //
            // txtShukkaNoTo
            //
            txtShukkaNoTo.Location = new Point(252, 52);
            txtShukkaNoTo.MaxLength = 9;
            txtShukkaNoTo.Name = "txtShukkaNoTo";
            txtShukkaNoTo.Size = new Size(120, 19);
            txtShukkaNoTo.TabIndex = 7;
            //
            // lblShukkaNoSetsumei
            //
            lblShukkaNoSetsumei.AutoSize = true;
            lblShukkaNoSetsumei.ForeColor = SystemColors.GrayText;
            lblShukkaNoSetsumei.Location = new Point(100, 76);
            lblShukkaNoSetsumei.Name = "lblShukkaNoSetsumei";
            lblShukkaNoSetsumei.Size = new Size(329, 12);
            lblShukkaNoSetsumei.TabIndex = 8;
            lblShukkaNoSetsumei.Text = "001、001-01、001-01-02 の形（空欄のときは条件にしません）";
            //
            // chkKijunInji
            //
            chkKijunInji.AutoSize = true;
            chkKijunInji.Checked = true;
            chkKijunInji.CheckState = CheckState.Checked;
            chkKijunInji.Location = new Point(22, 102);
            chkKijunInji.Name = "chkKijunInji";
            chkKijunInji.Size = new Size(150, 16);
            chkKijunInji.TabIndex = 9;
            chkKijunInji.Text = "合否判定基準を印字する";
            chkKijunInji.UseVisualStyleBackColor = true;
            //
            // grpKijun
            //
            grpKijun.Controls.Add(lblKijun1);
            grpKijun.Controls.Add(txtKijun1);
            grpKijun.Controls.Add(lblPct1);
            grpKijun.Controls.Add(lblKijun2);
            grpKijun.Controls.Add(txtKijun2);
            grpKijun.Controls.Add(lblPct2);
            grpKijun.Controls.Add(lblKijun3);
            grpKijun.Controls.Add(txtKijun3);
            grpKijun.Controls.Add(lblPct3);
            grpKijun.Controls.Add(lblKijun4);
            grpKijun.Controls.Add(txtKijun4);
            grpKijun.Controls.Add(lblPct4);
            grpKijun.Controls.Add(lblKijun5);
            grpKijun.Controls.Add(txtKijun5);
            grpKijun.Controls.Add(lblPct5);
            grpKijun.Controls.Add(lblKijun6);
            grpKijun.Controls.Add(txtKijun6);
            grpKijun.Controls.Add(lblPct6);
            grpKijun.Controls.Add(lblGosaKeta);
            grpKijun.Controls.Add(txtGosaKeta);
            grpKijun.Controls.Add(lblGosaKetaHani);
            grpKijun.Controls.Add(lblKijunSetsumei);
            grpKijun.Location = new Point(20, 130);
            grpKijun.Name = "grpKijun";
            grpKijun.Size = new Size(420, 170);
            grpKijun.TabIndex = 10;
            grpKijun.TabStop = false;
            grpKijun.Text = "合否判定基準（±%）";
            //
            // lblKijun1
            //
            lblKijun1.AutoSize = true;
            lblKijun1.Location = new Point(16, 28);
            lblKijun1.Name = "lblKijun1";
            lblKijun1.Size = new Size(47, 12);
            lblKijun1.TabIndex = 0;
            lblKijun1.Text = "セメント";
            //
            // txtKijun1
            //
            txtKijun1.Location = new Point(90, 24);
            txtKijun1.MaxLength = 6;
            txtKijun1.Name = "txtKijun1";
            txtKijun1.Size = new Size(60, 19);
            txtKijun1.TabIndex = 1;
            txtKijun1.TextAlign = HorizontalAlignment.Right;
            //
            // lblPct1
            //
            lblPct1.AutoSize = true;
            lblPct1.Location = new Point(154, 28);
            lblPct1.Name = "lblPct1";
            lblPct1.Size = new Size(11, 12);
            lblPct1.TabIndex = 2;
            lblPct1.Text = "%";
            //
            // lblKijun2
            //
            lblKijun2.AutoSize = true;
            lblKijun2.Location = new Point(16, 58);
            lblKijun2.Name = "lblKijun2";
            lblKijun2.Size = new Size(41, 12);
            lblKijun2.TabIndex = 3;
            lblKijun2.Text = "混和材";
            //
            // txtKijun2
            //
            txtKijun2.Location = new Point(90, 54);
            txtKijun2.MaxLength = 6;
            txtKijun2.Name = "txtKijun2";
            txtKijun2.Size = new Size(60, 19);
            txtKijun2.TabIndex = 4;
            txtKijun2.TextAlign = HorizontalAlignment.Right;
            //
            // lblPct2
            //
            lblPct2.AutoSize = true;
            lblPct2.Location = new Point(154, 58);
            lblPct2.Name = "lblPct2";
            lblPct2.Size = new Size(11, 12);
            lblPct2.TabIndex = 5;
            lblPct2.Text = "%";
            //
            // lblKijun3
            //
            lblKijun3.AutoSize = true;
            lblKijun3.Location = new Point(16, 88);
            lblKijun3.Name = "lblKijun3";
            lblKijun3.Size = new Size(17, 12);
            lblKijun3.TabIndex = 6;
            lblKijun3.Text = "水";
            //
            // txtKijun3
            //
            txtKijun3.Location = new Point(90, 84);
            txtKijun3.MaxLength = 6;
            txtKijun3.Name = "txtKijun3";
            txtKijun3.Size = new Size(60, 19);
            txtKijun3.TabIndex = 7;
            txtKijun3.TextAlign = HorizontalAlignment.Right;
            //
            // lblPct3
            //
            lblPct3.AutoSize = true;
            lblPct3.Location = new Point(154, 88);
            lblPct3.Name = "lblPct3";
            lblPct3.Size = new Size(11, 12);
            lblPct3.TabIndex = 8;
            lblPct3.Text = "%";
            //
            // lblKijun4
            //
            lblKijun4.AutoSize = true;
            lblKijun4.Location = new Point(216, 28);
            lblKijun4.Name = "lblKijun4";
            lblKijun4.Size = new Size(41, 12);
            lblKijun4.TabIndex = 9;
            lblKijun4.Text = "細骨材";
            //
            // txtKijun4
            //
            txtKijun4.Location = new Point(290, 24);
            txtKijun4.MaxLength = 6;
            txtKijun4.Name = "txtKijun4";
            txtKijun4.Size = new Size(60, 19);
            txtKijun4.TabIndex = 10;
            txtKijun4.TextAlign = HorizontalAlignment.Right;
            //
            // lblPct4
            //
            lblPct4.AutoSize = true;
            lblPct4.Location = new Point(354, 28);
            lblPct4.Name = "lblPct4";
            lblPct4.Size = new Size(11, 12);
            lblPct4.TabIndex = 11;
            lblPct4.Text = "%";
            //
            // lblKijun5
            //
            lblKijun5.AutoSize = true;
            lblKijun5.Location = new Point(216, 58);
            lblKijun5.Name = "lblKijun5";
            lblKijun5.Size = new Size(41, 12);
            lblKijun5.TabIndex = 12;
            lblKijun5.Text = "粗骨材";
            //
            // txtKijun5
            //
            txtKijun5.Location = new Point(290, 54);
            txtKijun5.MaxLength = 6;
            txtKijun5.Name = "txtKijun5";
            txtKijun5.Size = new Size(60, 19);
            txtKijun5.TabIndex = 13;
            txtKijun5.TextAlign = HorizontalAlignment.Right;
            //
            // lblPct5
            //
            lblPct5.AutoSize = true;
            lblPct5.Location = new Point(354, 58);
            lblPct5.Name = "lblPct5";
            lblPct5.Size = new Size(11, 12);
            lblPct5.TabIndex = 14;
            lblPct5.Text = "%";
            //
            // lblKijun6
            //
            lblKijun6.AutoSize = true;
            lblKijun6.Location = new Point(216, 88);
            lblKijun6.Name = "lblKijun6";
            lblKijun6.Size = new Size(41, 12);
            lblKijun6.TabIndex = 15;
            lblKijun6.Text = "混和剤";
            //
            // txtKijun6
            //
            txtKijun6.Location = new Point(290, 84);
            txtKijun6.MaxLength = 6;
            txtKijun6.Name = "txtKijun6";
            txtKijun6.Size = new Size(60, 19);
            txtKijun6.TabIndex = 16;
            txtKijun6.TextAlign = HorizontalAlignment.Right;
            //
            // lblPct6
            //
            lblPct6.AutoSize = true;
            lblPct6.Location = new Point(354, 88);
            lblPct6.Name = "lblPct6";
            lblPct6.Size = new Size(11, 12);
            lblPct6.TabIndex = 17;
            lblPct6.Text = "%";
            //
            // lblGosaKeta
            //
            lblGosaKeta.AutoSize = true;
            lblGosaKeta.Location = new Point(16, 120);
            lblGosaKeta.Name = "lblGosaKeta";
            lblGosaKeta.Size = new Size(65, 12);
            lblGosaKeta.TabIndex = 18;
            lblGosaKeta.Text = "差の小数桁";
            //
            // txtGosaKeta
            //
            txtGosaKeta.Location = new Point(90, 116);
            txtGosaKeta.MaxLength = 1;
            txtGosaKeta.Name = "txtGosaKeta";
            txtGosaKeta.Size = new Size(30, 19);
            txtGosaKeta.TabIndex = 19;
            txtGosaKeta.TextAlign = HorizontalAlignment.Right;
            //
            // lblGosaKetaHani
            //
            lblGosaKetaHani.AutoSize = true;
            lblGosaKetaHani.Location = new Point(126, 120);
            lblGosaKetaHani.Name = "lblGosaKetaHani";
            lblGosaKetaHani.Size = new Size(53, 12);
            lblGosaKetaHani.TabIndex = 20;
            lblGosaKetaHani.Text = "（0～2）";
            //
            // lblKijunSetsumei
            //
            lblKijunSetsumei.AutoSize = true;
            lblKijunSetsumei.ForeColor = SystemColors.GrayText;
            lblKijunSetsumei.Location = new Point(16, 146);
            lblKijunSetsumei.Name = "lblKijunSetsumei";
            lblKijunSetsumei.Size = new Size(281, 12);
            lblKijunSetsumei.TabIndex = 21;
            lblKijunSetsumei.Text = "「プレビュー」を押したときに設定として保存します";
            //
            // btnPreview
            //
            btnPreview.Location = new Point(250, 316);
            btnPreview.Name = "btnPreview";
            btnPreview.Size = new Size(90, 28);
            btnPreview.TabIndex = 11;
            btnPreview.Text = "プレビュー";
            btnPreview.UseVisualStyleBackColor = true;
            btnPreview.Click += btnPreview_Click;
            //
            // btnClose
            //
            btnClose.Location = new Point(350, 316);
            btnClose.Name = "btnClose";
            btnClose.Size = new Size(90, 28);
            btnClose.TabIndex = 12;
            btnClose.Text = "閉じる";
            btnClose.UseVisualStyleBackColor = true;
            btnClose.Click += btnClose_Click;
            //
            // FrmTanniryoJoken
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = btnClose;
            ClientSize = new Size(460, 360);
            Controls.Add(lblShukkaBi);
            Controls.Add(dtpShukkaBiFrom);
            Controls.Add(lblKara1);
            Controls.Add(dtpShukkaBiTo);
            Controls.Add(lblShukkaNo);
            Controls.Add(txtShukkaNoFrom);
            Controls.Add(lblKara2);
            Controls.Add(txtShukkaNoTo);
            Controls.Add(lblShukkaNoSetsumei);
            Controls.Add(chkKijunInji);
            Controls.Add(grpKijun);
            Controls.Add(btnPreview);
            Controls.Add(btnClose);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "FrmTanniryoJoken";
            StartPosition = FormStartPosition.CenterParent;
            Text = "単位量計量印字記録 出力条件";
            Load += FrmTanniryoJoken_Load;
            grpKijun.ResumeLayout(false);
            grpKijun.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblShukkaBi;
        private DateTimePicker dtpShukkaBiFrom;
        private Label lblKara1;
        private DateTimePicker dtpShukkaBiTo;
        private Label lblShukkaNo;
        private TextBox txtShukkaNoFrom;
        private Label lblKara2;
        private TextBox txtShukkaNoTo;
        private Label lblShukkaNoSetsumei;
        private CheckBox chkKijunInji;
        private GroupBox grpKijun;
        private Label lblKijun1;
        private TextBox txtKijun1;
        private Label lblPct1;
        private Label lblKijun2;
        private TextBox txtKijun2;
        private Label lblPct2;
        private Label lblKijun3;
        private TextBox txtKijun3;
        private Label lblPct3;
        private Label lblKijun4;
        private TextBox txtKijun4;
        private Label lblPct4;
        private Label lblKijun5;
        private TextBox txtKijun5;
        private Label lblPct5;
        private Label lblKijun6;
        private TextBox txtKijun6;
        private Label lblPct6;
        private Label lblGosaKeta;
        private TextBox txtGosaKeta;
        private Label lblGosaKetaHani;
        private Label lblKijunSetsumei;
        private Button btnPreview;
        private Button btnClose;
    }
}
