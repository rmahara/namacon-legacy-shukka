namespace LegacyShukka.Shukka
{
    partial class FrmDokaju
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
            DataGridViewCellStyle dataGridViewCellStyle6 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle7 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle8 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle9 = new DataGridViewCellStyle();
            lblShukkaBi = new Label();
            dtpShukkaBi = new DateTimePicker();
            lblBatchIchiran = new Label();
            dgvBatch = new DataGridView();
            colBatchKeiryoJikoku = new DataGridViewTextBoxColumn();
            colBatchRuikeiBatchNo = new DataGridViewTextBoxColumn();
            colBatchBatchNo = new DataGridViewTextBoxColumn();
            colBatchYoteiBangou = new DataGridViewTextBoxColumn();
            colBatchShukkaNo = new DataGridViewTextBoxColumn();
            colBatchShaBan = new DataGridViewTextBoxColumn();
            colBatchGenbaMei = new DataGridViewTextBoxColumn();
            colBatchHaigoNo = new DataGridViewTextBoxColumn();
            colBatchNeriRyo = new DataGridViewTextBoxColumn();
            lblShukkaNo = new Label();
            cboShukkaNo = new ComboBox();
            lblShukkaJoho = new Label();
            lblRuikeiBatchNo = new Label();
            txtRuikeiBatchNo = new TextBox();
            lblBatchNo = new Label();
            txtBatchNo = new TextBox();
            lblKeiryoJikoku = new Label();
            txtKeiryoJikoku = new TextBox();
            lblNeriRyo = new Label();
            txtNeriRyo = new TextBox();
            lblSetsumei = new Label();
            dgvMeisai = new DataGridView();
            colBinNo = new DataGridViewTextBoxColumn();
            colBinKigo = new DataGridViewTextBoxColumn();
            colZairyoMei = new DataGridViewTextBoxColumn();
            colZairyoKbn = new DataGridViewTextBoxColumn();
            colKeiryoKeta = new DataGridViewTextBoxColumn();
            colSetteiChi = new DataGridViewTextBoxColumn();
            colKeiryoChi = new DataGridViewTextBoxColumn();
            colHyomensuiRitsu = new DataGridViewTextBoxColumn();
            btnShinki = new Button();
            btnToroku = new Button();
            btnSakujo = new Button();
            btnTojiru = new Button();
            ((System.ComponentModel.ISupportInitialize)dgvBatch).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dgvMeisai).BeginInit();
            SuspendLayout();
            //
            // lblShukkaBi
            //
            lblShukkaBi.AutoSize = true;
            lblShukkaBi.Location = new Point(20, 15);
            lblShukkaBi.Name = "lblShukkaBi";
            lblShukkaBi.Size = new Size(41, 12);
            lblShukkaBi.TabIndex = 0;
            lblShukkaBi.Text = "出荷日";
            //
            // dtpShukkaBi
            //
            dtpShukkaBi.Format = DateTimePickerFormat.Short;
            dtpShukkaBi.Location = new Point(70, 12);
            dtpShukkaBi.Name = "dtpShukkaBi";
            dtpShukkaBi.Size = new Size(110, 19);
            dtpShukkaBi.TabIndex = 1;
            dtpShukkaBi.ValueChanged += dtpShukkaBi_ValueChanged;
            //
            // lblBatchIchiran
            //
            lblBatchIchiran.AutoSize = true;
            lblBatchIchiran.Location = new Point(195, 15);
            lblBatchIchiran.Name = "lblBatchIchiran";
            lblBatchIchiran.Size = new Size(365, 12);
            lblBatchIchiran.TabIndex = 2;
            lblBatchIchiran.Text = "その日に製造したバッチを計量時刻順に出します。行を選ぶと右で直せます。";
            //
            // dgvBatch
            //
            dgvBatch.AllowUserToAddRows = false;
            dgvBatch.AllowUserToDeleteRows = false;
            dgvBatch.AllowUserToResizeRows = false;
            dgvBatch.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvBatch.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvBatch.Columns.AddRange(new DataGridViewColumn[] { colBatchKeiryoJikoku, colBatchRuikeiBatchNo, colBatchYoteiBangou, colBatchShukkaNo, colBatchBatchNo, colBatchShaBan, colBatchGenbaMei, colBatchHaigoNo, colBatchNeriRyo });
            dgvBatch.Location = new Point(12, 40);
            dgvBatch.MultiSelect = false;
            dgvBatch.Name = "dgvBatch";
            dgvBatch.ReadOnly = true;
            dgvBatch.RowHeadersVisible = false;
            dgvBatch.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvBatch.Size = new Size(486, 378);
            dgvBatch.TabIndex = 3;
            dgvBatch.CellClick += dgvBatch_CellClick;
            dgvBatch.SelectionChanged += dgvBatch_SelectionChanged;
            //
            // colBatchKeiryoJikoku
            //
            colBatchKeiryoJikoku.DataPropertyName = "KEIRYO_JIKOKU";
            colBatchKeiryoJikoku.HeaderText = "計量時刻";
            colBatchKeiryoJikoku.Name = "colBatchKeiryoJikoku";
            colBatchKeiryoJikoku.ReadOnly = true;
            colBatchKeiryoJikoku.Width = 70;
            //
            // colBatchRuikeiBatchNo
            //
            dataGridViewCellStyle8.Alignment = DataGridViewContentAlignment.MiddleRight;
            colBatchRuikeiBatchNo.DefaultCellStyle = dataGridViewCellStyle8;
            colBatchRuikeiBatchNo.DataPropertyName = "RUIKEI_BATCH_NO";
            colBatchRuikeiBatchNo.HeaderText = "当日累計";
            colBatchRuikeiBatchNo.Name = "colBatchRuikeiBatchNo";
            colBatchRuikeiBatchNo.ReadOnly = true;
            colBatchRuikeiBatchNo.Width = 70;
            //
            // colBatchBatchNo
            //
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleRight;
            colBatchBatchNo.DefaultCellStyle = dataGridViewCellStyle1;
            colBatchBatchNo.DataPropertyName = "BATCH_NO";
            colBatchBatchNo.HeaderText = "バッチ数";
            colBatchBatchNo.Name = "colBatchBatchNo";
            colBatchBatchNo.ReadOnly = true;
            colBatchBatchNo.Width = 70;
            //
            // colBatchYoteiBangou
            //
            colBatchYoteiBangou.DataPropertyName = "YOTEI_BANGOU";
            colBatchYoteiBangou.HeaderText = "出荷No";
            colBatchYoteiBangou.Name = "colBatchYoteiBangou";
            colBatchYoteiBangou.ReadOnly = true;
            colBatchYoteiBangou.Width = 60;
            //
            // colBatchShukkaNo
            //
            dataGridViewCellStyle9.Alignment = DataGridViewContentAlignment.MiddleRight;
            colBatchShukkaNo.DefaultCellStyle = dataGridViewCellStyle9;
            colBatchShukkaNo.DataPropertyName = "DENPYO_NO";
            colBatchShukkaNo.HeaderText = "伝票No";
            colBatchShukkaNo.Name = "colBatchShukkaNo";
            colBatchShukkaNo.ReadOnly = true;
            colBatchShukkaNo.Width = 60;
            //
            // colBatchShaBan
            //
            colBatchShaBan.DataPropertyName = "SHA_BAN";
            colBatchShaBan.HeaderText = "車番";
            colBatchShaBan.Name = "colBatchShaBan";
            colBatchShaBan.ReadOnly = true;
            colBatchShaBan.Width = 47;
            //
            // colBatchGenbaMei
            //
            colBatchGenbaMei.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colBatchGenbaMei.MinimumWidth = 60;
            colBatchGenbaMei.DataPropertyName = "GENBA_MEI";
            colBatchGenbaMei.HeaderText = "現場名";
            colBatchGenbaMei.Name = "colBatchGenbaMei";
            colBatchGenbaMei.ReadOnly = true;
            //
            // colBatchHaigoNo
            //
            colBatchHaigoNo.DataPropertyName = "HAIGO_NO";
            colBatchHaigoNo.HeaderText = "配合";
            colBatchHaigoNo.Name = "colBatchHaigoNo";
            colBatchHaigoNo.ReadOnly = true;
            colBatchHaigoNo.Width = 47;
            //
            // colBatchNeriRyo
            //
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle2.Format = "0.00";
            colBatchNeriRyo.DefaultCellStyle = dataGridViewCellStyle2;
            colBatchNeriRyo.DataPropertyName = "NERI_RYO";
            colBatchNeriRyo.HeaderText = "練量";
            colBatchNeriRyo.Name = "colBatchNeriRyo";
            colBatchNeriRyo.ReadOnly = true;
            colBatchNeriRyo.Width = 47;
            //
            // lblShukkaNo
            //
            lblShukkaNo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblShukkaNo.AutoSize = true;
            lblShukkaNo.Location = new Point(508, 43);
            lblShukkaNo.Name = "lblShukkaNo";
            lblShukkaNo.Size = new Size(65, 12);
            lblShukkaNo.TabIndex = 4;
            lblShukkaNo.Text = "伝票No（*）";
            //
            // cboShukkaNo
            //
            cboShukkaNo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            cboShukkaNo.DropDownStyle = ComboBoxStyle.DropDownList;
            cboShukkaNo.FormattingEnabled = true;
            cboShukkaNo.Location = new Point(586, 40);
            cboShukkaNo.Name = "cboShukkaNo";
            cboShukkaNo.Size = new Size(352, 20);
            cboShukkaNo.TabIndex = 5;
            cboShukkaNo.SelectionChangeCommitted += cboShukkaNo_SelectionChangeCommitted;
            //
            // lblShukkaJoho
            //
            lblShukkaJoho.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblShukkaJoho.AutoSize = true;
            lblShukkaJoho.Location = new Point(586, 67);
            lblShukkaJoho.Name = "lblShukkaJoho";
            lblShukkaJoho.Size = new Size(0, 12);
            lblShukkaJoho.TabIndex = 6;
            //
            // lblRuikeiBatchNo
            //
            lblRuikeiBatchNo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblRuikeiBatchNo.AutoSize = true;
            lblRuikeiBatchNo.Location = new Point(508, 92);
            lblRuikeiBatchNo.Name = "lblRuikeiBatchNo";
            lblRuikeiBatchNo.Size = new Size(125, 12);
            lblRuikeiBatchNo.TabIndex = 7;
            lblRuikeiBatchNo.Text = "当日累計バッチ数（*）";
            //
            // txtRuikeiBatchNo
            //
            txtRuikeiBatchNo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtRuikeiBatchNo.ImeMode = ImeMode.Disable;
            txtRuikeiBatchNo.Location = new Point(642, 89);
            txtRuikeiBatchNo.MaxLength = 3;
            txtRuikeiBatchNo.Name = "txtRuikeiBatchNo";
            txtRuikeiBatchNo.Size = new Size(40, 19);
            txtRuikeiBatchNo.TabIndex = 8;
            txtRuikeiBatchNo.TextAlign = HorizontalAlignment.Right;
            //
            // lblBatchNo
            //
            lblBatchNo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblBatchNo.AutoSize = true;
            lblBatchNo.Location = new Point(698, 92);
            lblBatchNo.Name = "lblBatchNo";
            lblBatchNo.Size = new Size(77, 12);
            lblBatchNo.TabIndex = 9;
            lblBatchNo.Text = "バッチ数（*）";
            //
            // txtBatchNo
            //
            txtBatchNo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtBatchNo.ImeMode = ImeMode.Disable;
            txtBatchNo.Location = new Point(784, 89);
            txtBatchNo.MaxLength = 2;
            txtBatchNo.Name = "txtBatchNo";
            txtBatchNo.Size = new Size(40, 19);
            txtBatchNo.TabIndex = 10;
            txtBatchNo.TextAlign = HorizontalAlignment.Right;
            //
            // lblKeiryoJikoku
            //
            lblKeiryoJikoku.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblKeiryoJikoku.AutoSize = true;
            lblKeiryoJikoku.Location = new Point(508, 119);
            lblKeiryoJikoku.Name = "lblKeiryoJikoku";
            lblKeiryoJikoku.Size = new Size(77, 12);
            lblKeiryoJikoku.TabIndex = 11;
            lblKeiryoJikoku.Text = "計量時刻（*）";
            //
            // txtKeiryoJikoku
            //
            txtKeiryoJikoku.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtKeiryoJikoku.ImeMode = ImeMode.Disable;
            txtKeiryoJikoku.Location = new Point(642, 116);
            txtKeiryoJikoku.MaxLength = 5;
            txtKeiryoJikoku.Name = "txtKeiryoJikoku";
            txtKeiryoJikoku.Size = new Size(50, 19);
            txtKeiryoJikoku.TabIndex = 12;
            //
            // lblNeriRyo
            //
            lblNeriRyo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblNeriRyo.AutoSize = true;
            lblNeriRyo.Location = new Point(698, 119);
            lblNeriRyo.Name = "lblNeriRyo";
            lblNeriRyo.Size = new Size(71, 12);
            lblNeriRyo.TabIndex = 13;
            lblNeriRyo.Text = "練量（*）m³";
            //
            // txtNeriRyo
            //
            txtNeriRyo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtNeriRyo.ImeMode = ImeMode.Disable;
            txtNeriRyo.Location = new Point(784, 116);
            txtNeriRyo.MaxLength = 5;
            txtNeriRyo.Name = "txtNeriRyo";
            txtNeriRyo.Size = new Size(60, 19);
            txtNeriRyo.TabIndex = 14;
            txtNeriRyo.TextAlign = HorizontalAlignment.Right;
            //
            // lblSetsumei
            //
            lblSetsumei.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblSetsumei.AutoSize = true;
            lblSetsumei.Location = new Point(508, 144);
            lblSetsumei.Name = "lblSetsumei";
            lblSetsumei.Size = new Size(269, 12);
            lblSetsumei.TabIndex = 15;
            lblSetsumei.Text = "表面水率は骨材だけ。空欄のビンは登録しません。";
            //
            // dgvMeisai
            //
            dgvMeisai.AllowUserToAddRows = false;
            dgvMeisai.AllowUserToDeleteRows = false;
            dgvMeisai.AllowUserToResizeRows = false;
            dgvMeisai.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            dgvMeisai.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvMeisai.Columns.AddRange(new DataGridViewColumn[] { colBinNo, colBinKigo, colZairyoMei, colZairyoKbn, colKeiryoKeta, colSetteiChi, colKeiryoChi, colHyomensuiRitsu });
            dgvMeisai.EditMode = DataGridViewEditMode.EditOnEnter;
            dgvMeisai.Location = new Point(508, 163);
            dgvMeisai.MultiSelect = false;
            dgvMeisai.Name = "dgvMeisai";
            dgvMeisai.RowHeadersVisible = false;
            dgvMeisai.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvMeisai.Size = new Size(430, 219);
            dgvMeisai.TabIndex = 16;
            //
            // colBinNo
            //
            dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle3.BackColor = SystemColors.Control;
            colBinNo.DefaultCellStyle = dataGridViewCellStyle3;
            colBinNo.HeaderText = "ビン";
            colBinNo.Name = "colBinNo";
            colBinNo.ReadOnly = true;
            colBinNo.SortMode = DataGridViewColumnSortMode.NotSortable;
            colBinNo.Width = 46;
            //
            // colBinKigo
            //
            colBinKigo.DefaultCellStyle = dataGridViewCellStyle4;
            colBinKigo.HeaderText = "記号";
            colBinKigo.Name = "colBinKigo";
            colBinKigo.ReadOnly = true;
            colBinKigo.SortMode = DataGridViewColumnSortMode.NotSortable;
            colBinKigo.Width = 48;
            //
            // colZairyoMei
            //
            dataGridViewCellStyle4.BackColor = SystemColors.Control;
            colZairyoMei.DefaultCellStyle = dataGridViewCellStyle4;
            colZairyoMei.HeaderText = "材料名";
            colZairyoMei.Name = "colZairyoMei";
            colZairyoMei.ReadOnly = true;
            colZairyoMei.SortMode = DataGridViewColumnSortMode.NotSortable;
            colZairyoMei.Width = 110;
            //
            // colZairyoKbn
            //
            colZairyoKbn.HeaderText = "材料区分";
            colZairyoKbn.Name = "colZairyoKbn";
            colZairyoKbn.ReadOnly = true;
            colZairyoKbn.Visible = false;
            //
            // colKeiryoKeta
            //
            colKeiryoKeta.HeaderText = "計量値の小数桁";
            colKeiryoKeta.Name = "colKeiryoKeta";
            colKeiryoKeta.ReadOnly = true;
            colKeiryoKeta.Visible = false;
            //
            // colSetteiChi
            //
            dataGridViewCellStyle5.Alignment = DataGridViewContentAlignment.MiddleRight;
            colSetteiChi.DefaultCellStyle = dataGridViewCellStyle5;
            colSetteiChi.HeaderText = "設定値";
            colSetteiChi.MaxInputLength = 10;
            colSetteiChi.Name = "colSetteiChi";
            colSetteiChi.SortMode = DataGridViewColumnSortMode.NotSortable;
            colSetteiChi.Width = 60;
            //
            // colKeiryoChi
            //
            dataGridViewCellStyle6.Alignment = DataGridViewContentAlignment.MiddleRight;
            colKeiryoChi.DefaultCellStyle = dataGridViewCellStyle6;
            colKeiryoChi.HeaderText = "計量値";
            colKeiryoChi.MaxInputLength = 10;
            colKeiryoChi.Name = "colKeiryoChi";
            colKeiryoChi.SortMode = DataGridViewColumnSortMode.NotSortable;
            colKeiryoChi.Width = 60;
            //
            // colHyomensuiRitsu
            //
            colHyomensuiRitsu.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colHyomensuiRitsu.MinimumWidth = 86;
            dataGridViewCellStyle7.Alignment = DataGridViewContentAlignment.MiddleRight;
            colHyomensuiRitsu.DefaultCellStyle = dataGridViewCellStyle7;
            colHyomensuiRitsu.HeaderText = "表面水率(%)";
            colHyomensuiRitsu.MaxInputLength = 4;
            colHyomensuiRitsu.Name = "colHyomensuiRitsu";
            colHyomensuiRitsu.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // btnShinki
            //
            btnShinki.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnShinki.Location = new Point(603, 390);
            btnShinki.Name = "btnShinki";
            btnShinki.Size = new Size(80, 28);
            btnShinki.TabIndex = 17;
            btnShinki.Text = "新規";
            btnShinki.UseVisualStyleBackColor = true;
            btnShinki.Click += btnShinki_Click;
            //
            // btnToroku
            //
            btnToroku.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnToroku.Location = new Point(688, 390);
            btnToroku.Name = "btnToroku";
            btnToroku.Size = new Size(80, 28);
            btnToroku.TabIndex = 18;
            btnToroku.Text = "登録";
            btnToroku.UseVisualStyleBackColor = true;
            btnToroku.Click += btnToroku_Click;
            //
            // btnSakujo
            //
            btnSakujo.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSakujo.Location = new Point(773, 390);
            btnSakujo.Name = "btnSakujo";
            btnSakujo.Size = new Size(80, 28);
            btnSakujo.TabIndex = 19;
            btnSakujo.Text = "削除";
            btnSakujo.UseVisualStyleBackColor = true;
            btnSakujo.Click += btnSakujo_Click;
            //
            // btnTojiru
            //
            btnTojiru.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnTojiru.Location = new Point(858, 390);
            btnTojiru.Name = "btnTojiru";
            btnTojiru.Size = new Size(80, 28);
            btnTojiru.TabIndex = 20;
            btnTojiru.Text = "閉じる";
            btnTojiru.UseVisualStyleBackColor = true;
            btnTojiru.Click += btnTojiru_Click;
            //
            // FrmDokaju
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(950, 430);
            Controls.Add(btnTojiru);
            Controls.Add(btnSakujo);
            Controls.Add(btnToroku);
            Controls.Add(btnShinki);
            Controls.Add(dgvMeisai);
            Controls.Add(lblSetsumei);
            Controls.Add(txtNeriRyo);
            Controls.Add(lblNeriRyo);
            Controls.Add(txtKeiryoJikoku);
            Controls.Add(lblKeiryoJikoku);
            Controls.Add(txtBatchNo);
            Controls.Add(lblBatchNo);
            Controls.Add(txtRuikeiBatchNo);
            Controls.Add(lblRuikeiBatchNo);
            Controls.Add(lblShukkaJoho);
            Controls.Add(cboShukkaNo);
            Controls.Add(lblShukkaNo);
            Controls.Add(dgvBatch);
            Controls.Add(lblBatchIchiran);
            Controls.Add(dtpShukkaBi);
            Controls.Add(lblShukkaBi);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(660, 420);
            Name = "FrmDokaju";
            StartPosition = FormStartPosition.CenterParent;
            Text = "動荷重（表面水含む）";
            Load += FrmDokaju_Load;
            ((System.ComponentModel.ISupportInitialize)dgvBatch).EndInit();
            ((System.ComponentModel.ISupportInitialize)dgvMeisai).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblShukkaBi;
        private DateTimePicker dtpShukkaBi;
        private Label lblBatchIchiran;
        private DataGridView dgvBatch;
        private DataGridViewTextBoxColumn colBatchKeiryoJikoku;
        private DataGridViewTextBoxColumn colBatchRuikeiBatchNo;
        private DataGridViewTextBoxColumn colBatchBatchNo;
        private DataGridViewTextBoxColumn colBatchYoteiBangou;
        private DataGridViewTextBoxColumn colBatchShukkaNo;
        private DataGridViewTextBoxColumn colBatchShaBan;
        private DataGridViewTextBoxColumn colBatchGenbaMei;
        private DataGridViewTextBoxColumn colBatchHaigoNo;
        private DataGridViewTextBoxColumn colBatchNeriRyo;
        private Label lblShukkaNo;
        private ComboBox cboShukkaNo;
        private Label lblShukkaJoho;
        private Label lblRuikeiBatchNo;
        private TextBox txtRuikeiBatchNo;
        private Label lblBatchNo;
        private TextBox txtBatchNo;
        private Label lblKeiryoJikoku;
        private TextBox txtKeiryoJikoku;
        private Label lblNeriRyo;
        private TextBox txtNeriRyo;
        private Label lblSetsumei;
        private DataGridView dgvMeisai;
        private DataGridViewTextBoxColumn colBinNo;
        private DataGridViewTextBoxColumn colBinKigo;
        private DataGridViewTextBoxColumn colZairyoMei;
        private DataGridViewTextBoxColumn colZairyoKbn;
        private DataGridViewTextBoxColumn colKeiryoKeta;
        private DataGridViewTextBoxColumn colSetteiChi;
        private DataGridViewTextBoxColumn colKeiryoChi;
        private DataGridViewTextBoxColumn colHyomensuiRitsu;
        private Button btnShinki;
        private Button btnToroku;
        private Button btnSakujo;
        private Button btnTojiru;
    }
}
