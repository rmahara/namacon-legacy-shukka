namespace LegacyShukka.Shukka
{
    partial class FrmJisseki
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
            lblHyojiBi = new Label();
            dtpShukkaBi = new DateTimePicker();
            lblIchiranSetsumei = new Label();
            dgvIchiran = new DataGridView();
            colHatsuJikoku = new DataGridViewTextBoxColumn();
            colYoteiBangou = new DataGridViewTextBoxColumn();
            colShukkaNo = new DataGridViewTextBoxColumn();
            colShaBan = new DataGridViewTextBoxColumn();
            colSekoshaMei = new DataGridViewTextBoxColumn();
            colGenbaMei = new DataGridViewTextBoxColumn();
            colHaigoNo = new DataGridViewTextBoxColumn();
            colSeizoRyo = new DataGridViewTextBoxColumn();
            colTojitsuRuikeiDaisu = new DataGridViewTextBoxColumn();
            lblShukkaNo = new Label();
            txtShukkaNo = new TextBox();
            lblShukkaBi = new Label();
            txtShukkaBi = new TextBox();
            lblShaBan = new Label();
            txtShaBan = new TextBox();
            lblSeizoRyo = new Label();
            txtSeizoRyo = new TextBox();
            lblTojitsuRuikeiDaisu = new Label();
            txtTojitsuRuikeiDaisu = new TextBox();
            lblHatsuJikoku = new Label();
            txtHatsuJikoku = new TextBox();
            lblShukkaNoEdaban = new Label();
            cboShukkaNoEdaban = new ComboBox();
            lblYoteiSetsumei = new Label();
            lblKeiyaku = new Label();
            txtKeiyakuCd = new TextBox();
            cboKeiyaku = new ComboBox();
            lblHaigo = new Label();
            txtHaigoNo = new TextBox();
            cboHaigo = new ComboBox();
            btnShinki = new Button();
            btnToroku = new Button();
            btnSakujo = new Button();
            btnTojiru = new Button();
            btnNonyusho = new Button();
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).BeginInit();
            SuspendLayout();
            //
            // lblHyojiBi
            //
            lblHyojiBi.AutoSize = true;
            lblHyojiBi.Location = new Point(20, 15);
            lblHyojiBi.Name = "lblHyojiBi";
            lblHyojiBi.Size = new Size(41, 12);
            lblHyojiBi.TabIndex = 0;
            lblHyojiBi.Text = "出荷日";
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
            // lblIchiranSetsumei
            //
            lblIchiranSetsumei.AutoSize = true;
            lblIchiranSetsumei.Location = new Point(195, 15);
            lblIchiranSetsumei.Name = "lblIchiranSetsumei";
            lblIchiranSetsumei.Size = new Size(353, 12);
            lblIchiranSetsumei.TabIndex = 2;
            lblIchiranSetsumei.Text = "その日の伝票を発時刻順に出します。行を選ぶと下の入力欄で直せます。";
            //
            // dgvIchiran
            //
            dgvIchiran.AllowUserToAddRows = false;
            dgvIchiran.AllowUserToDeleteRows = false;
            dgvIchiran.AllowUserToResizeRows = false;
            dgvIchiran.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvIchiran.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvIchiran.Columns.AddRange(new DataGridViewColumn[] { colHatsuJikoku, colYoteiBangou, colShukkaNo, colShaBan, colSekoshaMei, colGenbaMei, colHaigoNo, colSeizoRyo, colTojitsuRuikeiDaisu });
            dgvIchiran.Location = new Point(12, 40);
            dgvIchiran.MultiSelect = false;
            dgvIchiran.Name = "dgvIchiran";
            dgvIchiran.ReadOnly = true;
            dgvIchiran.RowHeadersVisible = false;
            dgvIchiran.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvIchiran.Size = new Size(776, 172);
            dgvIchiran.TabIndex = 3;
            dgvIchiran.CellClick += dgvIchiran_CellClick;
            dgvIchiran.SelectionChanged += dgvIchiran_SelectionChanged;
            //
            // colHatsuJikoku
            //
            colHatsuJikoku.DataPropertyName = "HATSU_JIKOKU";
            colHatsuJikoku.HeaderText = "発時刻";
            colHatsuJikoku.Name = "colHatsuJikoku";
            colHatsuJikoku.ReadOnly = true;
            colHatsuJikoku.Width = 60;
            //
            // colYoteiBangou
            //
            colYoteiBangou.DataPropertyName = "YOTEI_BANGOU";
            colYoteiBangou.HeaderText = "出荷No";
            colYoteiBangou.Name = "colYoteiBangou";
            colYoteiBangou.ReadOnly = true;
            colYoteiBangou.Width = 60;
            //
            // colShukkaNo
            //
            dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleRight;
            colShukkaNo.DefaultCellStyle = dataGridViewCellStyle3;
            colShukkaNo.DataPropertyName = "DENPYO_NO";
            colShukkaNo.HeaderText = "伝票No";
            colShukkaNo.Name = "colShukkaNo";
            colShukkaNo.ReadOnly = true;
            colShukkaNo.Width = 60;
            //
            // colShaBan
            //
            colShaBan.DataPropertyName = "SHA_BAN";
            colShaBan.HeaderText = "車番";
            colShaBan.Name = "colShaBan";
            colShaBan.ReadOnly = true;
            colShaBan.Width = 50;
            //
            // colSekoshaMei
            //
            colSekoshaMei.DataPropertyName = "SEKOSHA_MEI";
            colSekoshaMei.HeaderText = "施工者名";
            colSekoshaMei.Name = "colSekoshaMei";
            colSekoshaMei.ReadOnly = true;
            colSekoshaMei.Width = 110;
            //
            // colGenbaMei
            //
            colGenbaMei.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colGenbaMei.MinimumWidth = 60;
            colGenbaMei.DataPropertyName = "GENBA_MEI";
            colGenbaMei.HeaderText = "現場名";
            colGenbaMei.Name = "colGenbaMei";
            colGenbaMei.ReadOnly = true;
            //
            // colHaigoNo
            //
            colHaigoNo.DataPropertyName = "HAIGO_NO";
            colHaigoNo.HeaderText = "配合番号";
            colHaigoNo.Name = "colHaigoNo";
            colHaigoNo.ReadOnly = true;
            colHaigoNo.Width = 70;
            //
            // colSeizoRyo
            //
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle1.Format = "0.00";
            colSeizoRyo.DefaultCellStyle = dataGridViewCellStyle1;
            colSeizoRyo.DataPropertyName = "SEIZO_RYO";
            colSeizoRyo.HeaderText = "製造量";
            colSeizoRyo.Name = "colSeizoRyo";
            colSeizoRyo.ReadOnly = true;
            colSeizoRyo.Width = 60;
            //
            // colTojitsuRuikeiDaisu
            //
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleRight;
            colTojitsuRuikeiDaisu.DefaultCellStyle = dataGridViewCellStyle2;
            colTojitsuRuikeiDaisu.DataPropertyName = "TOJITSU_RUIKEI_DAISU";
            colTojitsuRuikeiDaisu.HeaderText = "当日伝票累計台数";
            colTojitsuRuikeiDaisu.Name = "colTojitsuRuikeiDaisu";
            colTojitsuRuikeiDaisu.ReadOnly = true;
            colTojitsuRuikeiDaisu.Width = 120;
            //
            // lblShukkaNo
            //
            lblShukkaNo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblShukkaNo.AutoSize = true;
            lblShukkaNo.Location = new Point(20, 225);
            lblShukkaNo.Name = "lblShukkaNo";
            lblShukkaNo.Size = new Size(65, 12);
            lblShukkaNo.TabIndex = 4;
            lblShukkaNo.Text = "伝票No";
            //
            // txtShukkaNo
            //
            txtShukkaNo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtShukkaNo.ImeMode = ImeMode.Disable;
            txtShukkaNo.Location = new Point(125, 222);
            txtShukkaNo.MaxLength = 10;
            txtShukkaNo.Name = "txtShukkaNo";
            txtShukkaNo.Size = new Size(100, 19);
            txtShukkaNo.TabIndex = 5;
            //
            // lblShukkaBi
            //
            lblShukkaBi.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblShukkaBi.AutoSize = true;
            lblShukkaBi.Location = new Point(20, 252);
            lblShukkaBi.Name = "lblShukkaBi";
            lblShukkaBi.Size = new Size(65, 12);
            lblShukkaBi.TabIndex = 6;
            lblShukkaBi.Text = "出荷日";
            //
            // txtShukkaBi
            //
            txtShukkaBi.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtShukkaBi.ImeMode = ImeMode.Disable;
            txtShukkaBi.Location = new Point(125, 249);
            txtShukkaBi.MaxLength = 10;
            txtShukkaBi.Name = "txtShukkaBi";
            txtShukkaBi.Size = new Size(80, 19);
            txtShukkaBi.TabIndex = 7;
            //
            // lblShaBan
            //
            lblShaBan.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblShaBan.AutoSize = true;
            lblShaBan.Location = new Point(20, 279);
            lblShaBan.Name = "lblShaBan";
            lblShaBan.Size = new Size(53, 12);
            lblShaBan.TabIndex = 8;
            lblShaBan.Text = "車番（*）";
            //
            // txtShaBan
            //
            txtShaBan.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtShaBan.ImeMode = ImeMode.Disable;
            txtShaBan.Location = new Point(125, 276);
            txtShaBan.MaxLength = 10;
            txtShaBan.Name = "txtShaBan";
            txtShaBan.Size = new Size(80, 19);
            txtShaBan.TabIndex = 9;
            //
            // lblSeizoRyo
            //
            lblSeizoRyo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblSeizoRyo.AutoSize = true;
            lblSeizoRyo.Location = new Point(20, 306);
            lblSeizoRyo.Name = "lblSeizoRyo";
            lblSeizoRyo.Size = new Size(83, 12);
            lblSeizoRyo.TabIndex = 10;
            lblSeizoRyo.Text = "製造量（*）m³";
            //
            // txtSeizoRyo
            //
            txtSeizoRyo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtSeizoRyo.ImeMode = ImeMode.Disable;
            txtSeizoRyo.Location = new Point(125, 303);
            txtSeizoRyo.MaxLength = 5;
            txtSeizoRyo.Name = "txtSeizoRyo";
            txtSeizoRyo.Size = new Size(60, 19);
            txtSeizoRyo.TabIndex = 11;
            txtSeizoRyo.TextAlign = HorizontalAlignment.Right;
            //
            // lblTojitsuRuikeiDaisu
            //
            lblTojitsuRuikeiDaisu.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblTojitsuRuikeiDaisu.AutoSize = true;
            lblTojitsuRuikeiDaisu.Location = new Point(20, 333);
            lblTojitsuRuikeiDaisu.Name = "lblTojitsuRuikeiDaisu";
            lblTojitsuRuikeiDaisu.Size = new Size(101, 12);
            lblTojitsuRuikeiDaisu.TabIndex = 12;
            lblTojitsuRuikeiDaisu.Text = "当日伝票累計台数";
            //
            // txtTojitsuRuikeiDaisu
            //
            txtTojitsuRuikeiDaisu.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtTojitsuRuikeiDaisu.ImeMode = ImeMode.Disable;
            txtTojitsuRuikeiDaisu.Location = new Point(125, 330);
            txtTojitsuRuikeiDaisu.MaxLength = 4;
            txtTojitsuRuikeiDaisu.Name = "txtTojitsuRuikeiDaisu";
            txtTojitsuRuikeiDaisu.Size = new Size(50, 19);
            txtTojitsuRuikeiDaisu.TabIndex = 13;
            txtTojitsuRuikeiDaisu.TextAlign = HorizontalAlignment.Right;
            //
            // lblHatsuJikoku
            //
            lblHatsuJikoku.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblHatsuJikoku.AutoSize = true;
            lblHatsuJikoku.Location = new Point(20, 360);
            lblHatsuJikoku.Name = "lblHatsuJikoku";
            lblHatsuJikoku.Size = new Size(65, 12);
            lblHatsuJikoku.TabIndex = 14;
            lblHatsuJikoku.Text = "発時刻（*）";
            //
            // txtHatsuJikoku
            //
            txtHatsuJikoku.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtHatsuJikoku.ImeMode = ImeMode.Disable;
            txtHatsuJikoku.Location = new Point(125, 357);
            txtHatsuJikoku.MaxLength = 5;
            txtHatsuJikoku.Name = "txtHatsuJikoku";
            txtHatsuJikoku.Size = new Size(50, 19);
            txtHatsuJikoku.TabIndex = 15;
            //
            // lblShukkaNoEdaban
            //
            lblShukkaNoEdaban.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblShukkaNoEdaban.AutoSize = true;
            lblShukkaNoEdaban.Location = new Point(245, 225);
            lblShukkaNoEdaban.Name = "lblShukkaNoEdaban";
            lblShukkaNoEdaban.Size = new Size(53, 12);
            lblShukkaNoEdaban.TabIndex = 16;
            lblShukkaNoEdaban.Text = "予定（*）";
            //
            // cboShukkaNoEdaban
            //
            cboShukkaNoEdaban.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            cboShukkaNoEdaban.DropDownStyle = ComboBoxStyle.DropDownList;
            cboShukkaNoEdaban.FormattingEnabled = true;
            cboShukkaNoEdaban.Location = new Point(335, 222);
            cboShukkaNoEdaban.Name = "cboShukkaNoEdaban";
            cboShukkaNoEdaban.Size = new Size(260, 20);
            cboShukkaNoEdaban.TabIndex = 17;
            cboShukkaNoEdaban.SelectionChangeCommitted += cboShukkaNoEdaban_SelectionChangeCommitted;
            //
            // lblYoteiSetsumei
            //
            lblYoteiSetsumei.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblYoteiSetsumei.AutoSize = true;
            lblYoteiSetsumei.Location = new Point(335, 252);
            lblYoteiSetsumei.Name = "lblYoteiSetsumei";
            lblYoteiSetsumei.Size = new Size(209, 12);
            lblYoteiSetsumei.TabIndex = 18;
            lblYoteiSetsumei.Text = "（出荷日の予定から選び、契約・配合も予定のもの）";
            //
            // lblKeiyaku
            //
            lblKeiyaku.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblKeiyaku.AutoSize = true;
            lblKeiyaku.Location = new Point(245, 279);
            lblKeiyaku.Name = "lblKeiyaku";
            lblKeiyaku.Size = new Size(77, 12);
            lblKeiyaku.TabIndex = 19;
            lblKeiyaku.Text = "契約コード";
            //
            // txtKeiyakuCd
            //
            txtKeiyakuCd.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtKeiyakuCd.ImeMode = ImeMode.Disable;
            txtKeiyakuCd.Location = new Point(335, 276);
            txtKeiyakuCd.MaxLength = 10;
            txtKeiyakuCd.Name = "txtKeiyakuCd";
            txtKeiyakuCd.Size = new Size(70, 19);
            txtKeiyakuCd.TabIndex = 20;
            //
            // cboKeiyaku
            //
            cboKeiyaku.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            cboKeiyaku.DropDownStyle = ComboBoxStyle.DropDownList;
            cboKeiyaku.FormattingEnabled = true;
            cboKeiyaku.Location = new Point(411, 276);
            cboKeiyaku.Name = "cboKeiyaku";
            cboKeiyaku.Size = new Size(204, 20);
            cboKeiyaku.TabIndex = 21;
            //
            // lblHaigo
            //
            lblHaigo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblHaigo.AutoSize = true;
            lblHaigo.Location = new Point(245, 306);
            lblHaigo.Name = "lblHaigo";
            lblHaigo.Size = new Size(77, 12);
            lblHaigo.TabIndex = 22;
            lblHaigo.Text = "配合番号";
            //
            // txtHaigoNo
            //
            txtHaigoNo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtHaigoNo.ImeMode = ImeMode.Disable;
            txtHaigoNo.Location = new Point(335, 303);
            txtHaigoNo.MaxLength = 10;
            txtHaigoNo.Name = "txtHaigoNo";
            txtHaigoNo.Size = new Size(70, 19);
            txtHaigoNo.TabIndex = 23;
            //
            // cboHaigo
            //
            cboHaigo.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            cboHaigo.DropDownStyle = ComboBoxStyle.DropDownList;
            cboHaigo.FormattingEnabled = true;
            cboHaigo.Location = new Point(411, 303);
            cboHaigo.Name = "cboHaigo";
            cboHaigo.Size = new Size(204, 20);
            cboHaigo.TabIndex = 24;
            //
            // btnShinki
            //
            btnShinki.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnShinki.Location = new Point(438, 390);
            btnShinki.Name = "btnShinki";
            btnShinki.Size = new Size(80, 28);
            btnShinki.TabIndex = 25;
            btnShinki.Text = "新規";
            btnShinki.UseVisualStyleBackColor = true;
            btnShinki.Click += btnShinki_Click;
            //
            // btnToroku
            //
            btnToroku.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnToroku.Location = new Point(528, 390);
            btnToroku.Name = "btnToroku";
            btnToroku.Size = new Size(80, 28);
            btnToroku.TabIndex = 26;
            btnToroku.Text = "登録";
            btnToroku.UseVisualStyleBackColor = true;
            btnToroku.Click += btnToroku_Click;
            //
            // btnSakujo
            //
            btnSakujo.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSakujo.Location = new Point(618, 390);
            btnSakujo.Name = "btnSakujo";
            btnSakujo.Size = new Size(80, 28);
            btnSakujo.TabIndex = 27;
            btnSakujo.Text = "削除";
            btnSakujo.UseVisualStyleBackColor = true;
            btnSakujo.Click += btnSakujo_Click;
            //
            // btnTojiru
            //
            btnTojiru.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnTojiru.Location = new Point(708, 390);
            btnTojiru.Name = "btnTojiru";
            btnTojiru.Size = new Size(80, 28);
            btnTojiru.TabIndex = 28;
            btnTojiru.Text = "閉じる";
            btnTojiru.UseVisualStyleBackColor = true;
            btnTojiru.Click += btnTojiru_Click;
            //
            // btnNonyusho
            //
            btnNonyusho.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnNonyusho.Location = new Point(338, 390);
            btnNonyusho.Name = "btnNonyusho";
            btnNonyusho.Size = new Size(80, 28);
            btnNonyusho.TabIndex = 29;
            btnNonyusho.Text = "納入書";
            btnNonyusho.UseVisualStyleBackColor = true;
            btnNonyusho.Click += btnNonyusho_Click;
            //
            // FrmJisseki
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 430);
            Controls.Add(btnNonyusho);
            Controls.Add(btnTojiru);
            Controls.Add(btnSakujo);
            Controls.Add(btnToroku);
            Controls.Add(btnShinki);
            Controls.Add(cboHaigo);
            Controls.Add(txtHaigoNo);
            Controls.Add(lblHaigo);
            Controls.Add(cboKeiyaku);
            Controls.Add(txtKeiyakuCd);
            Controls.Add(lblKeiyaku);
            Controls.Add(lblYoteiSetsumei);
            Controls.Add(cboShukkaNoEdaban);
            Controls.Add(lblShukkaNoEdaban);
            Controls.Add(txtHatsuJikoku);
            Controls.Add(lblHatsuJikoku);
            Controls.Add(txtTojitsuRuikeiDaisu);
            Controls.Add(lblTojitsuRuikeiDaisu);
            Controls.Add(txtSeizoRyo);
            Controls.Add(lblSeizoRyo);
            Controls.Add(txtShaBan);
            Controls.Add(lblShaBan);
            Controls.Add(txtShukkaBi);
            Controls.Add(lblShukkaBi);
            Controls.Add(txtShukkaNo);
            Controls.Add(lblShukkaNo);
            Controls.Add(dgvIchiran);
            Controls.Add(lblIchiranSetsumei);
            Controls.Add(dtpShukkaBi);
            Controls.Add(lblHyojiBi);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(640, 420);
            Name = "FrmJisseki";
            StartPosition = FormStartPosition.CenterParent;
            Text = "出荷実績";
            Load += FrmJisseki_Load;
            Shown += FrmJisseki_Shown;
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblHyojiBi;
        private DateTimePicker dtpShukkaBi;
        private Label lblIchiranSetsumei;
        private DataGridView dgvIchiran;
        private DataGridViewTextBoxColumn colHatsuJikoku;
        private DataGridViewTextBoxColumn colYoteiBangou;
        private DataGridViewTextBoxColumn colShukkaNo;
        private DataGridViewTextBoxColumn colShaBan;
        private DataGridViewTextBoxColumn colSekoshaMei;
        private DataGridViewTextBoxColumn colGenbaMei;
        private DataGridViewTextBoxColumn colHaigoNo;
        private DataGridViewTextBoxColumn colSeizoRyo;
        private DataGridViewTextBoxColumn colTojitsuRuikeiDaisu;
        private Label lblShukkaNo;
        private TextBox txtShukkaNo;
        private Label lblShukkaBi;
        private TextBox txtShukkaBi;
        private Label lblShaBan;
        private TextBox txtShaBan;
        private Label lblSeizoRyo;
        private TextBox txtSeizoRyo;
        private Label lblTojitsuRuikeiDaisu;
        private TextBox txtTojitsuRuikeiDaisu;
        private Label lblHatsuJikoku;
        private TextBox txtHatsuJikoku;
        private Label lblShukkaNoEdaban;
        private ComboBox cboShukkaNoEdaban;
        private Label lblYoteiSetsumei;
        private Label lblKeiyaku;
        private TextBox txtKeiyakuCd;
        private ComboBox cboKeiyaku;
        private Label lblHaigo;
        private TextBox txtHaigoNo;
        private ComboBox cboHaigo;
        private Button btnShinki;
        private Button btnToroku;
        private Button btnSakujo;
        private Button btnTojiru;
        private Button btnNonyusho;
    }
}
