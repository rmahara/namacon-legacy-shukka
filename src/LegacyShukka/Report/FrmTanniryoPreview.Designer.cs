namespace LegacyShukka.Report
{
    partial class FrmTanniryoPreview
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
            ppcPreview = new PrintPreviewControl();
            pnlTool = new Panel();
            lblBairitsu = new Label();
            cmbBairitsu = new ComboBox();
            btnMae = new Button();
            lblPage = new Label();
            btnTsugi = new Button();
            btnInsatsu = new Button();
            btnClose = new Button();
            pnlTool.SuspendLayout();
            SuspendLayout();
            //
            // ppcPreview
            //
            ppcPreview.AutoZoom = true;
            ppcPreview.Dock = DockStyle.Fill;
            ppcPreview.Location = new Point(0, 40);
            ppcPreview.Name = "ppcPreview";
            ppcPreview.Size = new Size(1000, 660);
            ppcPreview.TabIndex = 1;
            ppcPreview.UseAntiAlias = true;
            ppcPreview.StartPageChanged += ppcPreview_StartPageChanged;
            //
            // pnlTool
            //
            pnlTool.Controls.Add(lblBairitsu);
            pnlTool.Controls.Add(cmbBairitsu);
            pnlTool.Controls.Add(btnMae);
            pnlTool.Controls.Add(lblPage);
            pnlTool.Controls.Add(btnTsugi);
            pnlTool.Controls.Add(btnInsatsu);
            pnlTool.Controls.Add(btnClose);
            pnlTool.Dock = DockStyle.Top;
            pnlTool.Location = new Point(0, 0);
            pnlTool.Name = "pnlTool";
            pnlTool.Size = new Size(1000, 40);
            pnlTool.TabIndex = 0;
            //
            // lblBairitsu
            //
            lblBairitsu.AutoSize = true;
            lblBairitsu.Location = new Point(12, 14);
            lblBairitsu.Name = "lblBairitsu";
            lblBairitsu.Size = new Size(41, 12);
            lblBairitsu.TabIndex = 0;
            lblBairitsu.Text = "拡大率";
            //
            // cmbBairitsu
            //
            cmbBairitsu.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBairitsu.FormattingEnabled = true;
            cmbBairitsu.Location = new Point(60, 10);
            cmbBairitsu.Name = "cmbBairitsu";
            cmbBairitsu.Size = new Size(100, 20);
            cmbBairitsu.TabIndex = 1;
            cmbBairitsu.SelectedIndexChanged += cmbBairitsu_SelectedIndexChanged;
            //
            // btnMae
            //
            btnMae.Location = new Point(180, 6);
            btnMae.Name = "btnMae";
            btnMae.Size = new Size(80, 28);
            btnMae.TabIndex = 2;
            btnMae.Text = "前ページ";
            btnMae.UseVisualStyleBackColor = true;
            btnMae.Click += btnMae_Click;
            //
            // lblPage
            //
            lblPage.Location = new Point(264, 6);
            lblPage.Name = "lblPage";
            lblPage.Size = new Size(70, 28);
            lblPage.TabIndex = 3;
            lblPage.Text = "0 / 0";
            lblPage.TextAlign = ContentAlignment.MiddleCenter;
            //
            // btnTsugi
            //
            btnTsugi.Location = new Point(338, 6);
            btnTsugi.Name = "btnTsugi";
            btnTsugi.Size = new Size(80, 28);
            btnTsugi.TabIndex = 4;
            btnTsugi.Text = "次ページ";
            btnTsugi.UseVisualStyleBackColor = true;
            btnTsugi.Click += btnTsugi_Click;
            //
            // btnInsatsu
            //
            btnInsatsu.Location = new Point(450, 6);
            btnInsatsu.Name = "btnInsatsu";
            btnInsatsu.Size = new Size(80, 28);
            btnInsatsu.TabIndex = 5;
            btnInsatsu.Text = "印刷";
            btnInsatsu.UseVisualStyleBackColor = true;
            btnInsatsu.Click += btnInsatsu_Click;
            //
            // btnClose
            //
            btnClose.Location = new Point(536, 6);
            btnClose.Name = "btnClose";
            btnClose.Size = new Size(80, 28);
            btnClose.TabIndex = 6;
            btnClose.Text = "閉じる";
            btnClose.UseVisualStyleBackColor = true;
            btnClose.Click += btnClose_Click;
            //
            // FrmTanniryoPreview
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = btnClose;
            ClientSize = new Size(1000, 700);
            Controls.Add(ppcPreview);
            Controls.Add(pnlTool);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(660, 300);
            Name = "FrmTanniryoPreview";
            StartPosition = FormStartPosition.CenterParent;
            Text = "単位量計量印字記録 プレビュー";
            WindowState = FormWindowState.Maximized;
            FormClosed += FrmTanniryoPreview_FormClosed;
            Load += FrmTanniryoPreview_Load;
            pnlTool.ResumeLayout(false);
            pnlTool.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private PrintPreviewControl ppcPreview;
        private Panel pnlTool;
        private Label lblBairitsu;
        private ComboBox cmbBairitsu;
        private Button btnMae;
        private Label lblPage;
        private Button btnTsugi;
        private Button btnInsatsu;
        private Button btnClose;
    }
}
