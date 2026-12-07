namespace LegacyShukka.Report
{
    partial class FrmNonyushoPreview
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
            btnInsatsu = new Button();
            btnPdf = new Button();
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
            ppcPreview.Size = new Size(900, 600);
            ppcPreview.TabIndex = 1;
            ppcPreview.UseAntiAlias = true;
            //
            // pnlTool
            //
            pnlTool.Controls.Add(lblBairitsu);
            pnlTool.Controls.Add(cmbBairitsu);
            pnlTool.Controls.Add(btnInsatsu);
            pnlTool.Controls.Add(btnPdf);
            pnlTool.Controls.Add(btnClose);
            pnlTool.Dock = DockStyle.Top;
            pnlTool.Location = new Point(0, 0);
            pnlTool.Name = "pnlTool";
            pnlTool.Size = new Size(900, 40);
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
            // btnInsatsu
            //
            btnInsatsu.Location = new Point(180, 6);
            btnInsatsu.Name = "btnInsatsu";
            btnInsatsu.Size = new Size(80, 28);
            btnInsatsu.TabIndex = 2;
            btnInsatsu.Text = "印刷";
            btnInsatsu.UseVisualStyleBackColor = true;
            btnInsatsu.Click += btnInsatsu_Click;
            //
            // btnPdf
            //
            btnPdf.Location = new Point(266, 6);
            btnPdf.Name = "btnPdf";
            btnPdf.Size = new Size(80, 28);
            btnPdf.TabIndex = 3;
            btnPdf.Text = "PDF出力";
            btnPdf.UseVisualStyleBackColor = true;
            btnPdf.Click += btnPdf_Click;
            //
            // btnClose
            //
            btnClose.Location = new Point(352, 6);
            btnClose.Name = "btnClose";
            btnClose.Size = new Size(80, 28);
            btnClose.TabIndex = 4;
            btnClose.Text = "閉じる";
            btnClose.UseVisualStyleBackColor = true;
            btnClose.Click += btnClose_Click;
            //
            // FrmNonyushoPreview
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            CancelButton = btnClose;
            ClientSize = new Size(900, 640);
            Controls.Add(ppcPreview);
            Controls.Add(pnlTool);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(460, 300);
            Name = "FrmNonyushoPreview";
            StartPosition = FormStartPosition.CenterParent;
            Text = "レディーミクストコンクリート納入書 プレビュー";
            WindowState = FormWindowState.Maximized;
            FormClosed += FrmNonyushoPreview_FormClosed;
            Load += FrmNonyushoPreview_Load;
            pnlTool.ResumeLayout(false);
            pnlTool.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private PrintPreviewControl ppcPreview;
        private Panel pnlTool;
        private Label lblBairitsu;
        private ComboBox cmbBairitsu;
        private Button btnInsatsu;
        private Button btnPdf;
        private Button btnClose;
    }
}
