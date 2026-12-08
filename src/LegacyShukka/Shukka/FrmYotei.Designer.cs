namespace LegacyShukka.Shukka
{
    partial class FrmYotei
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
            lblShukkaNo = new Label();
            txtShukkaNo = new TextBox();
            lblShukkaNoSetsumei = new Label();
            lblShukkaBi = new Label();
            txtShukkaBi = new TextBox();
            lblKeiyaku = new Label();
            txtKeiyakuCd = new TextBox();
            cboKeiyaku = new ComboBox();
            lblHaigo = new Label();
            txtHaigoNo = new TextBox();
            cboHaigo = new ComboBox();
            lblYoteiSuryo = new Label();
            txtYoteiSuryo = new TextBox();
            lblKaishiJikoku = new Label();
            txtKaishiJikoku = new TextBox();
            lblBiko = new Label();
            txtBiko = new TextBox();
            btnShinki = new Button();
            btnToroku = new Button();
            btnSakujo = new Button();
            btnTojiru = new Button();
            lblHyojiBi = new Label();
            cboHyojiBi = new ComboBox();
            dgvIchiran = new DataGridView();
            colShukkaNo = new DataGridViewTextBoxColumn();
            colShukkaBi = new DataGridViewTextBoxColumn();
            colKaishiJikoku = new DataGridViewTextBoxColumn();
            colKeiyakuCd = new DataGridViewTextBoxColumn();
            colGenbaMei = new DataGridViewTextBoxColumn();
            colHaigoNo = new DataGridViewTextBoxColumn();
            colYobikata = new DataGridViewTextBoxColumn();
            colYoteiSuryo = new DataGridViewTextBoxColumn();
            colBiko = new DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).BeginInit();
            SuspendLayout();
            //
            // lblShukkaNo
            //
            lblShukkaNo.AutoSize = true;
            lblShukkaNo.Location = new Point(20, 18);
            lblShukkaNo.Name = "lblShukkaNo";
            lblShukkaNo.Size = new Size(53, 12);
            lblShukkaNo.TabIndex = 0;
            lblShukkaNo.Text = "出荷No";
            //
            // txtShukkaNo
            //
            txtShukkaNo.Location = new Point(120, 15);
            txtShukkaNo.Name = "txtShukkaNo";
            txtShukkaNo.ReadOnly = true;
            txtShukkaNo.Size = new Size(60, 19);
            txtShukkaNo.TabIndex = 1;
            txtShukkaNo.TabStop = false;
            txtShukkaNo.TextAlign = HorizontalAlignment.Right;
            //
            // lblShukkaNoSetsumei
            //
            lblShukkaNoSetsumei.AutoSize = true;
            lblShukkaNoSetsumei.Location = new Point(190, 18);
            lblShukkaNoSetsumei.Name = "lblShukkaNoSetsumei";
            lblShukkaNoSetsumei.Size = new Size(389, 12);
            lblShukkaNoSetsumei.TabIndex = 2;
            lblShukkaNoSetsumei.Text = "（出荷No-枝番。新規のときは出荷日・契約・配合から登録時に自動で振ります）";
            //
            // lblShukkaBi
            //
            lblShukkaBi.AutoSize = true;
            lblShukkaBi.Location = new Point(20, 45);
            lblShukkaBi.Name = "lblShukkaBi";
            lblShukkaBi.Size = new Size(65, 12);
            lblShukkaBi.TabIndex = 3;
            lblShukkaBi.Text = "出荷日（*）";
            //
            // txtShukkaBi
            //
            txtShukkaBi.ImeMode = ImeMode.Disable;
            txtShukkaBi.Location = new Point(120, 42);
            txtShukkaBi.MaxLength = 10;
            txtShukkaBi.Name = "txtShukkaBi";
            txtShukkaBi.Size = new Size(80, 19);
            txtShukkaBi.TabIndex = 4;
            //
            // lblKeiyaku
            //
            lblKeiyaku.AutoSize = true;
            lblKeiyaku.Location = new Point(20, 72);
            lblKeiyaku.Name = "lblKeiyaku";
            lblKeiyaku.Size = new Size(77, 12);
            lblKeiyaku.TabIndex = 5;
            lblKeiyaku.Text = "契約コード（*）";
            //
            // txtKeiyakuCd
            //
            txtKeiyakuCd.ImeMode = ImeMode.Disable;
            txtKeiyakuCd.Location = new Point(120, 69);
            txtKeiyakuCd.MaxLength = 10;
            txtKeiyakuCd.Name = "txtKeiyakuCd";
            txtKeiyakuCd.Size = new Size(70, 19);
            txtKeiyakuCd.TabIndex = 6;
            //
            // cboKeiyaku
            //
            cboKeiyaku.DropDownStyle = ComboBoxStyle.DropDownList;
            cboKeiyaku.FormattingEnabled = true;
            cboKeiyaku.Location = new Point(196, 69);
            cboKeiyaku.Name = "cboKeiyaku";
            cboKeiyaku.Size = new Size(320, 20);
            cboKeiyaku.TabIndex = 7;
            //
            // lblHaigo
            //
            lblHaigo.AutoSize = true;
            lblHaigo.Location = new Point(20, 99);
            lblHaigo.Name = "lblHaigo";
            lblHaigo.Size = new Size(77, 12);
            lblHaigo.TabIndex = 8;
            lblHaigo.Text = "配合番号（*）";
            //
            // txtHaigoNo
            //
            txtHaigoNo.ImeMode = ImeMode.Disable;
            txtHaigoNo.Location = new Point(120, 96);
            txtHaigoNo.MaxLength = 10;
            txtHaigoNo.Name = "txtHaigoNo";
            txtHaigoNo.Size = new Size(70, 19);
            txtHaigoNo.TabIndex = 9;
            //
            // cboHaigo
            //
            cboHaigo.DropDownStyle = ComboBoxStyle.DropDownList;
            cboHaigo.FormattingEnabled = true;
            cboHaigo.Location = new Point(196, 96);
            cboHaigo.Name = "cboHaigo";
            cboHaigo.Size = new Size(320, 20);
            cboHaigo.TabIndex = 10;
            //
            // lblYoteiSuryo
            //
            lblYoteiSuryo.AutoSize = true;
            lblYoteiSuryo.Location = new Point(20, 126);
            lblYoteiSuryo.Name = "lblYoteiSuryo";
            lblYoteiSuryo.Size = new Size(95, 12);
            lblYoteiSuryo.TabIndex = 11;
            lblYoteiSuryo.Text = "予定数量（*）m³";
            //
            // txtYoteiSuryo
            //
            txtYoteiSuryo.ImeMode = ImeMode.Disable;
            txtYoteiSuryo.Location = new Point(120, 123);
            txtYoteiSuryo.MaxLength = 6;
            txtYoteiSuryo.Name = "txtYoteiSuryo";
            txtYoteiSuryo.Size = new Size(70, 19);
            txtYoteiSuryo.TabIndex = 12;
            txtYoteiSuryo.TextAlign = HorizontalAlignment.Right;
            //
            // lblKaishiJikoku
            //
            lblKaishiJikoku.AutoSize = true;
            lblKaishiJikoku.Location = new Point(20, 153);
            lblKaishiJikoku.Name = "lblKaishiJikoku";
            lblKaishiJikoku.Size = new Size(77, 12);
            lblKaishiJikoku.TabIndex = 13;
            lblKaishiJikoku.Text = "開始時刻（*）";
            //
            // txtKaishiJikoku
            //
            txtKaishiJikoku.ImeMode = ImeMode.Disable;
            txtKaishiJikoku.Location = new Point(120, 150);
            txtKaishiJikoku.MaxLength = 5;
            txtKaishiJikoku.Name = "txtKaishiJikoku";
            txtKaishiJikoku.Size = new Size(50, 19);
            txtKaishiJikoku.TabIndex = 14;
            //
            // lblBiko
            //
            lblBiko.AutoSize = true;
            lblBiko.Location = new Point(20, 180);
            lblBiko.Name = "lblBiko";
            lblBiko.Size = new Size(29, 12);
            lblBiko.TabIndex = 15;
            lblBiko.Text = "備考";
            //
            // txtBiko
            //
            txtBiko.ImeMode = ImeMode.Hiragana;
            txtBiko.Location = new Point(120, 177);
            txtBiko.MaxLength = 200;
            txtBiko.Name = "txtBiko";
            txtBiko.Size = new Size(450, 19);
            txtBiko.TabIndex = 16;
            //
            // btnShinki
            //
            btnShinki.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnShinki.Location = new Point(438, 210);
            btnShinki.Name = "btnShinki";
            btnShinki.Size = new Size(80, 28);
            btnShinki.TabIndex = 17;
            btnShinki.Text = "新規";
            btnShinki.UseVisualStyleBackColor = true;
            btnShinki.Click += btnShinki_Click;
            //
            // btnToroku
            //
            btnToroku.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnToroku.Location = new Point(528, 210);
            btnToroku.Name = "btnToroku";
            btnToroku.Size = new Size(80, 28);
            btnToroku.TabIndex = 18;
            btnToroku.Text = "登録";
            btnToroku.UseVisualStyleBackColor = true;
            btnToroku.Click += btnToroku_Click;
            //
            // btnSakujo
            //
            btnSakujo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSakujo.Location = new Point(618, 210);
            btnSakujo.Name = "btnSakujo";
            btnSakujo.Size = new Size(80, 28);
            btnSakujo.TabIndex = 19;
            btnSakujo.Text = "削除";
            btnSakujo.UseVisualStyleBackColor = true;
            btnSakujo.Click += btnSakujo_Click;
            //
            // btnTojiru
            //
            btnTojiru.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTojiru.Location = new Point(708, 210);
            btnTojiru.Name = "btnTojiru";
            btnTojiru.Size = new Size(80, 28);
            btnTojiru.TabIndex = 20;
            btnTojiru.Text = "閉じる";
            btnTojiru.UseVisualStyleBackColor = true;
            btnTojiru.Click += btnTojiru_Click;
            //
            // lblHyojiBi
            //
            lblHyojiBi.AutoSize = true;
            lblHyojiBi.Location = new Point(20, 218);
            lblHyojiBi.Name = "lblHyojiBi";
            lblHyojiBi.Size = new Size(89, 12);
            lblHyojiBi.TabIndex = 22;
            lblHyojiBi.Text = "表示する出荷日";
            //
            // cboHyojiBi
            //
            cboHyojiBi.DropDownStyle = ComboBoxStyle.DropDownList;
            cboHyojiBi.FormattingEnabled = true;
            cboHyojiBi.Location = new Point(120, 214);
            cboHyojiBi.Name = "cboHyojiBi";
            cboHyojiBi.Size = new Size(110, 20);
            cboHyojiBi.TabIndex = 23;
            cboHyojiBi.SelectionChangeCommitted += cboHyojiBi_SelectionChangeCommitted;
            //
            // dgvIchiran
            //
            dgvIchiran.AllowUserToAddRows = false;
            dgvIchiran.AllowUserToDeleteRows = false;
            dgvIchiran.AllowUserToResizeRows = false;
            dgvIchiran.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvIchiran.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvIchiran.Columns.AddRange(new DataGridViewColumn[] { colShukkaBi, colShukkaNo, colKaishiJikoku, colKeiyakuCd, colGenbaMei, colHaigoNo, colYobikata, colYoteiSuryo, colBiko });
            dgvIchiran.Location = new Point(12, 250);
            dgvIchiran.MultiSelect = false;
            dgvIchiran.Name = "dgvIchiran";
            dgvIchiran.ReadOnly = true;
            dgvIchiran.RowHeadersVisible = false;
            dgvIchiran.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvIchiran.Size = new Size(776, 338);
            dgvIchiran.TabIndex = 21;
            dgvIchiran.CellClick += dgvIchiran_CellClick;
            dgvIchiran.SelectionChanged += dgvIchiran_SelectionChanged;
            //
            // colShukkaNo
            //
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleRight;
            colShukkaNo.DefaultCellStyle = dataGridViewCellStyle1;
            colShukkaNo.DataPropertyName = "YOTEI_BANGOU";
            colShukkaNo.HeaderText = "出荷No";
            colShukkaNo.Name = "colShukkaNo";
            colShukkaNo.ReadOnly = true;
            colShukkaNo.Width = 70;
            //
            // colShukkaBi
            //
            colShukkaBi.DataPropertyName = "SHUKKA_BI";
            colShukkaBi.HeaderText = "出荷日";
            colShukkaBi.Name = "colShukkaBi";
            colShukkaBi.ReadOnly = true;
            colShukkaBi.Width = 80;
            //
            // colKaishiJikoku
            //
            colKaishiJikoku.DataPropertyName = "KAISHI_JIKOKU";
            colKaishiJikoku.HeaderText = "開始時刻";
            colKaishiJikoku.Name = "colKaishiJikoku";
            colKaishiJikoku.ReadOnly = true;
            colKaishiJikoku.Width = 70;
            //
            // colKeiyakuCd
            //
            colKeiyakuCd.DataPropertyName = "KEIYAKU_CD";
            colKeiyakuCd.HeaderText = "契約コード";
            colKeiyakuCd.Name = "colKeiyakuCd";
            colKeiyakuCd.ReadOnly = true;
            colKeiyakuCd.Width = 75;
            //
            // colGenbaMei
            //
            colGenbaMei.DataPropertyName = "GENBA_MEI";
            colGenbaMei.HeaderText = "現場名";
            colGenbaMei.Name = "colGenbaMei";
            colGenbaMei.ReadOnly = true;
            colGenbaMei.Width = 120;
            //
            // colHaigoNo
            //
            colHaigoNo.DataPropertyName = "HAIGO_NO";
            colHaigoNo.HeaderText = "配合番号";
            colHaigoNo.Name = "colHaigoNo";
            colHaigoNo.ReadOnly = true;
            colHaigoNo.Width = 70;
            //
            // colYobikata
            //
            colYobikata.DataPropertyName = "YOBIKATA";
            colYobikata.HeaderText = "呼び方";
            colYobikata.Name = "colYobikata";
            colYobikata.ReadOnly = true;
            colYobikata.Width = 110;
            //
            // colYoteiSuryo
            //
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle2.Format = "0.00";
            colYoteiSuryo.DefaultCellStyle = dataGridViewCellStyle2;
            colYoteiSuryo.DataPropertyName = "YOTEI_SURYO";
            colYoteiSuryo.HeaderText = "予定数量";
            colYoteiSuryo.Name = "colYoteiSuryo";
            colYoteiSuryo.ReadOnly = true;
            colYoteiSuryo.Width = 70;
            //
            // colBiko
            //
            colBiko.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colBiko.MinimumWidth = 50;
            colBiko.DataPropertyName = "BIKO";
            colBiko.HeaderText = "備考";
            colBiko.Name = "colBiko";
            colBiko.ReadOnly = true;
            //
            // FrmYotei
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 600);
            Controls.Add(cboHyojiBi);
            Controls.Add(lblHyojiBi);
            Controls.Add(dgvIchiran);
            Controls.Add(btnTojiru);
            Controls.Add(btnSakujo);
            Controls.Add(btnToroku);
            Controls.Add(btnShinki);
            Controls.Add(txtBiko);
            Controls.Add(lblBiko);
            Controls.Add(txtKaishiJikoku);
            Controls.Add(lblKaishiJikoku);
            Controls.Add(txtYoteiSuryo);
            Controls.Add(lblYoteiSuryo);
            Controls.Add(cboHaigo);
            Controls.Add(txtHaigoNo);
            Controls.Add(lblHaigo);
            Controls.Add(cboKeiyaku);
            Controls.Add(txtKeiyakuCd);
            Controls.Add(lblKeiyaku);
            Controls.Add(txtShukkaBi);
            Controls.Add(lblShukkaBi);
            Controls.Add(lblShukkaNoSetsumei);
            Controls.Add(txtShukkaNo);
            Controls.Add(lblShukkaNo);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(640, 420);
            Name = "FrmYotei";
            StartPosition = FormStartPosition.CenterParent;
            Text = "出荷予定";
            Load += FrmYotei_Load;
            Shown += FrmYotei_Shown;
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblShukkaNo;
        private TextBox txtShukkaNo;
        private Label lblShukkaNoSetsumei;
        private Label lblShukkaBi;
        private TextBox txtShukkaBi;
        private Label lblKeiyaku;
        private TextBox txtKeiyakuCd;
        private ComboBox cboKeiyaku;
        private Label lblHaigo;
        private TextBox txtHaigoNo;
        private ComboBox cboHaigo;
        private Label lblYoteiSuryo;
        private TextBox txtYoteiSuryo;
        private Label lblKaishiJikoku;
        private TextBox txtKaishiJikoku;
        private Label lblBiko;
        private TextBox txtBiko;
        private Button btnShinki;
        private Button btnToroku;
        private Button btnSakujo;
        private Button btnTojiru;
        private Label lblHyojiBi;
        private ComboBox cboHyojiBi;
        private DataGridView dgvIchiran;
        private DataGridViewTextBoxColumn colShukkaNo;
        private DataGridViewTextBoxColumn colShukkaBi;
        private DataGridViewTextBoxColumn colKaishiJikoku;
        private DataGridViewTextBoxColumn colKeiyakuCd;
        private DataGridViewTextBoxColumn colGenbaMei;
        private DataGridViewTextBoxColumn colHaigoNo;
        private DataGridViewTextBoxColumn colYobikata;
        private DataGridViewTextBoxColumn colYoteiSuryo;
        private DataGridViewTextBoxColumn colBiko;
    }
}
