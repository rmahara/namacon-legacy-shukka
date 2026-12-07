namespace LegacyShukka.Master
{
    partial class FrmBin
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
            DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle4 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle5 = new DataGridViewCellStyle();
            lblBinNo = new Label();
            txtBinNo = new TextBox();
            lblBinNoHani = new Label();
            lblZairyoKbn = new Label();
            cboZairyoKbn = new ComboBox();
            lblZairyoMei = new Label();
            txtZairyoMei = new TextBox();
            lblKeiryoKeta = new Label();
            txtKeiryoKeta = new TextBox();
            lblTanniKeta = new Label();
            txtTanniKeta = new TextBox();
            lblShiyoFlg = new Label();
            chkShiyoFlg = new CheckBox();
            lblBinKigo = new Label();
            txtBinKigo = new TextBox();
            lblHiritsu = new Label();
            txtHiritsu = new TextBox();
            btnShinki = new Button();
            btnToroku = new Button();
            btnSakujo = new Button();
            btnTojiru = new Button();
            dgvIchiran = new DataGridView();
            colBinNo = new DataGridViewTextBoxColumn();
            colBinKigo = new DataGridViewTextBoxColumn();
            colZairyoKbnMei = new DataGridViewTextBoxColumn();
            colZairyoMei = new DataGridViewTextBoxColumn();
            colHiritsu = new DataGridViewTextBoxColumn();
            colKeiryoKeta = new DataGridViewTextBoxColumn();
            colTanniKeta = new DataGridViewTextBoxColumn();
            colShiyoMei = new DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).BeginInit();
            SuspendLayout();
            //
            // lblBinNo
            //
            lblBinNo.AutoSize = true;
            lblBinNo.Location = new Point(20, 18);
            lblBinNo.Name = "lblBinNo";
            lblBinNo.Size = new Size(77, 12);
            lblBinNo.TabIndex = 0;
            lblBinNo.Text = "ビン番号（*）";
            //
            // txtBinNo
            //
            txtBinNo.ImeMode = ImeMode.Disable;
            txtBinNo.Location = new Point(140, 15);
            txtBinNo.MaxLength = 2;
            txtBinNo.Name = "txtBinNo";
            txtBinNo.Size = new Size(40, 19);
            txtBinNo.TabIndex = 1;
            txtBinNo.TextAlign = HorizontalAlignment.Right;
            //
            // lblBinNoHani
            //
            lblBinNoHani.AutoSize = true;
            lblBinNoHani.Location = new Point(190, 18);
            lblBinNoHani.Name = "lblBinNoHani";
            lblBinNoHani.Size = new Size(47, 12);
            lblBinNoHani.TabIndex = 2;
            lblBinNoHani.Text = "（1～13）";
            //
            // lblZairyoKbn
            //
            lblZairyoKbn.AutoSize = true;
            lblZairyoKbn.Location = new Point(20, 45);
            lblZairyoKbn.Name = "lblZairyoKbn";
            lblZairyoKbn.Size = new Size(77, 12);
            lblZairyoKbn.TabIndex = 3;
            lblZairyoKbn.Text = "材料区分（*）";
            //
            // cboZairyoKbn
            //
            cboZairyoKbn.DropDownStyle = ComboBoxStyle.DropDownList;
            cboZairyoKbn.FormattingEnabled = true;
            cboZairyoKbn.Location = new Point(140, 42);
            cboZairyoKbn.Name = "cboZairyoKbn";
            cboZairyoKbn.Size = new Size(120, 20);
            cboZairyoKbn.TabIndex = 4;
            //
            // lblZairyoMei
            //
            lblZairyoMei.AutoSize = true;
            lblZairyoMei.Location = new Point(20, 72);
            lblZairyoMei.Name = "lblZairyoMei";
            lblZairyoMei.Size = new Size(65, 12);
            lblZairyoMei.TabIndex = 5;
            lblZairyoMei.Text = "材料名（*）";
            //
            // txtZairyoMei
            //
            txtZairyoMei.ImeMode = ImeMode.Hiragana;
            txtZairyoMei.Location = new Point(140, 69);
            txtZairyoMei.MaxLength = 20;
            txtZairyoMei.Name = "txtZairyoMei";
            txtZairyoMei.Size = new Size(160, 19);
            txtZairyoMei.TabIndex = 6;
            //
            // lblKeiryoKeta
            //
            lblKeiryoKeta.AutoSize = true;
            lblKeiryoKeta.Location = new Point(20, 99);
            lblKeiryoKeta.Name = "lblKeiryoKeta";
            lblKeiryoKeta.Size = new Size(113, 12);
            lblKeiryoKeta.TabIndex = 7;
            lblKeiryoKeta.Text = "計量値の小数桁（*）";
            //
            // txtKeiryoKeta
            //
            txtKeiryoKeta.ImeMode = ImeMode.Disable;
            txtKeiryoKeta.Location = new Point(140, 96);
            txtKeiryoKeta.MaxLength = 1;
            txtKeiryoKeta.Name = "txtKeiryoKeta";
            txtKeiryoKeta.Size = new Size(30, 19);
            txtKeiryoKeta.TabIndex = 8;
            txtKeiryoKeta.TextAlign = HorizontalAlignment.Right;
            //
            // lblTanniKeta
            //
            lblTanniKeta.AutoSize = true;
            lblTanniKeta.Location = new Point(20, 126);
            lblTanniKeta.Name = "lblTanniKeta";
            lblTanniKeta.Size = new Size(113, 12);
            lblTanniKeta.TabIndex = 9;
            lblTanniKeta.Text = "単位量の小数桁（*）";
            //
            // txtTanniKeta
            //
            txtTanniKeta.ImeMode = ImeMode.Disable;
            txtTanniKeta.Location = new Point(140, 123);
            txtTanniKeta.MaxLength = 1;
            txtTanniKeta.Name = "txtTanniKeta";
            txtTanniKeta.Size = new Size(30, 19);
            txtTanniKeta.TabIndex = 10;
            txtTanniKeta.TextAlign = HorizontalAlignment.Right;
            //
            // lblShiyoFlg
            //
            lblShiyoFlg.AutoSize = true;
            lblShiyoFlg.Location = new Point(20, 152);
            lblShiyoFlg.Name = "lblShiyoFlg";
            lblShiyoFlg.Size = new Size(29, 12);
            lblShiyoFlg.TabIndex = 11;
            lblShiyoFlg.Text = "使用";
            //
            // chkShiyoFlg
            //
            chkShiyoFlg.AutoSize = true;
            chkShiyoFlg.Location = new Point(140, 151);
            chkShiyoFlg.Name = "chkShiyoFlg";
            chkShiyoFlg.Size = new Size(72, 16);
            chkShiyoFlg.TabIndex = 12;
            chkShiyoFlg.Text = "使用する";
            chkShiyoFlg.UseVisualStyleBackColor = true;
            //
            // lblBinKigo
            //
            lblBinKigo.AutoSize = true;
            lblBinKigo.Location = new Point(310, 18);
            lblBinKigo.Name = "lblBinKigo";
            lblBinKigo.Size = new Size(77, 12);
            lblBinKigo.TabIndex = 13;
            lblBinKigo.Text = "ビン記号（*）";
            //
            // txtBinKigo
            //
            txtBinKigo.ImeMode = ImeMode.Disable;
            txtBinKigo.Location = new Point(410, 15);
            txtBinKigo.MaxLength = 5;
            txtBinKigo.Name = "txtBinKigo";
            txtBinKigo.Size = new Size(60, 19);
            txtBinKigo.TabIndex = 14;
            //
            // lblHiritsu
            //
            lblHiritsu.AutoSize = true;
            lblHiritsu.Location = new Point(310, 45);
            lblHiritsu.Name = "lblHiritsu";
            lblHiritsu.Size = new Size(53, 12);
            lblHiritsu.TabIndex = 17;
            lblHiritsu.Text = "比率（%）";
            //
            // txtHiritsu
            //
            txtHiritsu.ImeMode = ImeMode.Disable;
            txtHiritsu.Location = new Point(410, 42);
            txtHiritsu.MaxLength = 5;
            txtHiritsu.Name = "txtHiritsu";
            txtHiritsu.Size = new Size(50, 19);
            txtHiritsu.TabIndex = 18;
            txtHiritsu.TextAlign = HorizontalAlignment.Right;
            //
            // btnShinki
            //
            btnShinki.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnShinki.Location = new Point(438, 185);
            btnShinki.Name = "btnShinki";
            btnShinki.Size = new Size(80, 28);
            btnShinki.TabIndex = 19;
            btnShinki.Text = "新規";
            btnShinki.UseVisualStyleBackColor = true;
            btnShinki.Click += btnShinki_Click;
            //
            // btnToroku
            //
            btnToroku.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnToroku.Location = new Point(528, 185);
            btnToroku.Name = "btnToroku";
            btnToroku.Size = new Size(80, 28);
            btnToroku.TabIndex = 20;
            btnToroku.Text = "登録";
            btnToroku.UseVisualStyleBackColor = true;
            btnToroku.Click += btnToroku_Click;
            //
            // btnSakujo
            //
            btnSakujo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSakujo.Location = new Point(618, 185);
            btnSakujo.Name = "btnSakujo";
            btnSakujo.Size = new Size(80, 28);
            btnSakujo.TabIndex = 21;
            btnSakujo.Text = "削除";
            btnSakujo.UseVisualStyleBackColor = true;
            btnSakujo.Click += btnSakujo_Click;
            //
            // btnTojiru
            //
            btnTojiru.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTojiru.Location = new Point(708, 185);
            btnTojiru.Name = "btnTojiru";
            btnTojiru.Size = new Size(80, 28);
            btnTojiru.TabIndex = 22;
            btnTojiru.Text = "閉じる";
            btnTojiru.UseVisualStyleBackColor = true;
            btnTojiru.Click += btnTojiru_Click;
            //
            // dgvIchiran
            //
            dgvIchiran.AllowUserToAddRows = false;
            dgvIchiran.AllowUserToDeleteRows = false;
            dgvIchiran.AllowUserToResizeRows = false;
            dgvIchiran.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvIchiran.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvIchiran.Columns.AddRange(new DataGridViewColumn[] { colBinNo, colBinKigo, colZairyoKbnMei, colZairyoMei, colHiritsu, colKeiryoKeta, colTanniKeta, colShiyoMei });
            dgvIchiran.Location = new Point(12, 225);
            dgvIchiran.MultiSelect = false;
            dgvIchiran.Name = "dgvIchiran";
            dgvIchiran.ReadOnly = true;
            dgvIchiran.RowHeadersVisible = false;
            dgvIchiran.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvIchiran.Size = new Size(776, 363);
            dgvIchiran.TabIndex = 23;
            dgvIchiran.CellClick += dgvIchiran_CellClick;
            dgvIchiran.SelectionChanged += dgvIchiran_SelectionChanged;
            //
            // colBinNo
            //
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleRight;
            colBinNo.DefaultCellStyle = dataGridViewCellStyle1;
            colBinNo.DataPropertyName = "BIN_NO";
            colBinNo.HeaderText = "ビン番号";
            colBinNo.Name = "colBinNo";
            colBinNo.ReadOnly = true;
            colBinNo.Width = 70;
            //
            // colBinKigo
            //
            colBinKigo.DataPropertyName = "BIN_KIGO";
            colBinKigo.HeaderText = "ビン記号";
            colBinKigo.Name = "colBinKigo";
            colBinKigo.ReadOnly = true;
            colBinKigo.Width = 72;
            //
            // colZairyoKbnMei
            //
            colZairyoKbnMei.DataPropertyName = "ZAIRYO_KBN_MEI";
            colZairyoKbnMei.HeaderText = "材料区分";
            colZairyoKbnMei.Name = "colZairyoKbnMei";
            colZairyoKbnMei.ReadOnly = true;
            colZairyoKbnMei.Width = 80;
            //
            // colZairyoMei
            //
            colZairyoMei.DataPropertyName = "ZAIRYO_MEI";
            colZairyoMei.HeaderText = "材料名";
            colZairyoMei.Name = "colZairyoMei";
            colZairyoMei.ReadOnly = true;
            colZairyoMei.Width = 150;
            //
            // colHiritsu
            //
            dataGridViewCellStyle5.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle5.Format = "0.0";
            colHiritsu.DefaultCellStyle = dataGridViewCellStyle5;
            colHiritsu.DataPropertyName = "HIRITSU";
            colHiritsu.HeaderText = "比率";
            colHiritsu.Name = "colHiritsu";
            colHiritsu.ReadOnly = true;
            colHiritsu.Width = 50;
            //
            // colKeiryoKeta
            //
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleRight;
            colKeiryoKeta.DefaultCellStyle = dataGridViewCellStyle2;
            colKeiryoKeta.DataPropertyName = "KEIRYO_KETA";
            colKeiryoKeta.HeaderText = "計量値の小数桁";
            colKeiryoKeta.Name = "colKeiryoKeta";
            colKeiryoKeta.ReadOnly = true;
            colKeiryoKeta.Width = 110;
            //
            // colTanniKeta
            //
            dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleRight;
            colTanniKeta.DefaultCellStyle = dataGridViewCellStyle3;
            colTanniKeta.DataPropertyName = "TANNI_KETA";
            colTanniKeta.HeaderText = "単位量の小数桁";
            colTanniKeta.Name = "colTanniKeta";
            colTanniKeta.ReadOnly = true;
            colTanniKeta.Width = 110;
            //
            // colShiyoMei
            //
            colShiyoMei.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colShiyoMei.MinimumWidth = 50;
            dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleCenter;
            colShiyoMei.DefaultCellStyle = dataGridViewCellStyle4;
            colShiyoMei.DataPropertyName = "SHIYO_MEI";
            colShiyoMei.HeaderText = "使用";
            colShiyoMei.Name = "colShiyoMei";
            colShiyoMei.ReadOnly = true;
            //
            // FrmBin
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 600);
            Controls.Add(dgvIchiran);
            Controls.Add(btnTojiru);
            Controls.Add(btnSakujo);
            Controls.Add(btnToroku);
            Controls.Add(btnShinki);
            Controls.Add(txtHiritsu);
            Controls.Add(lblHiritsu);
            Controls.Add(txtBinKigo);
            Controls.Add(lblBinKigo);
            Controls.Add(chkShiyoFlg);
            Controls.Add(lblShiyoFlg);
            Controls.Add(txtTanniKeta);
            Controls.Add(lblTanniKeta);
            Controls.Add(txtKeiryoKeta);
            Controls.Add(lblKeiryoKeta);
            Controls.Add(txtZairyoMei);
            Controls.Add(lblZairyoMei);
            Controls.Add(cboZairyoKbn);
            Controls.Add(lblZairyoKbn);
            Controls.Add(lblBinNoHani);
            Controls.Add(txtBinNo);
            Controls.Add(lblBinNo);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(640, 400);
            Name = "FrmBin";
            StartPosition = FormStartPosition.CenterParent;
            Text = "計量ビンマスタ";
            Load += FrmBin_Load;
            Shown += FrmBin_Shown;
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblBinNo;
        private TextBox txtBinNo;
        private Label lblBinNoHani;
        private Label lblZairyoKbn;
        private ComboBox cboZairyoKbn;
        private Label lblZairyoMei;
        private TextBox txtZairyoMei;
        private Label lblKeiryoKeta;
        private TextBox txtKeiryoKeta;
        private Label lblTanniKeta;
        private TextBox txtTanniKeta;
        private Label lblShiyoFlg;
        private CheckBox chkShiyoFlg;
        private Label lblBinKigo;
        private TextBox txtBinKigo;
        private Label lblHiritsu;
        private TextBox txtHiritsu;
        private Button btnShinki;
        private Button btnToroku;
        private Button btnSakujo;
        private Button btnTojiru;
        private DataGridView dgvIchiran;
        private DataGridViewTextBoxColumn colBinNo;
        private DataGridViewTextBoxColumn colBinKigo;
        private DataGridViewTextBoxColumn colZairyoKbnMei;
        private DataGridViewTextBoxColumn colZairyoMei;
        private DataGridViewTextBoxColumn colHiritsu;
        private DataGridViewTextBoxColumn colKeiryoKeta;
        private DataGridViewTextBoxColumn colTanniKeta;
        private DataGridViewTextBoxColumn colShiyoMei;
    }
}
