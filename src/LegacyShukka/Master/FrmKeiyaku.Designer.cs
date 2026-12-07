namespace LegacyShukka.Master
{
    partial class FrmKeiyaku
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
            lblKeiyakuCd = new Label();
            txtKeiyakuCd = new TextBox();
            lblSekoshaMei = new Label();
            txtSekoshaMei = new TextBox();
            lblGenbaMei = new Label();
            txtGenbaMei = new TextBox();
            lblGenbaJusho = new Label();
            txtGenbaJusho = new TextBox();
            lblTel = new Label();
            txtTel = new TextBox();
            lblBiko = new Label();
            txtBiko = new TextBox();
            btnShinki = new Button();
            btnToroku = new Button();
            btnSakujo = new Button();
            btnTojiru = new Button();
            dgvIchiran = new DataGridView();
            colKeiyakuCd = new DataGridViewTextBoxColumn();
            colSekoshaMei = new DataGridViewTextBoxColumn();
            colGenbaMei = new DataGridViewTextBoxColumn();
            colGenbaJusho = new DataGridViewTextBoxColumn();
            colTel = new DataGridViewTextBoxColumn();
            colBiko = new DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).BeginInit();
            SuspendLayout();
            //
            // lblKeiyakuCd
            //
            lblKeiyakuCd.AutoSize = true;
            lblKeiyakuCd.Location = new Point(20, 18);
            lblKeiyakuCd.Name = "lblKeiyakuCd";
            lblKeiyakuCd.Size = new Size(77, 12);
            lblKeiyakuCd.TabIndex = 0;
            lblKeiyakuCd.Text = "契約コード（*）";
            //
            // txtKeiyakuCd
            //
            txtKeiyakuCd.ImeMode = ImeMode.Disable;
            txtKeiyakuCd.Location = new Point(120, 15);
            txtKeiyakuCd.MaxLength = 10;
            txtKeiyakuCd.Name = "txtKeiyakuCd";
            txtKeiyakuCd.Size = new Size(100, 19);
            txtKeiyakuCd.TabIndex = 1;
            //
            // lblSekoshaMei
            //
            lblSekoshaMei.AutoSize = true;
            lblSekoshaMei.Location = new Point(20, 45);
            lblSekoshaMei.Name = "lblSekoshaMei";
            lblSekoshaMei.Size = new Size(77, 12);
            lblSekoshaMei.TabIndex = 2;
            lblSekoshaMei.Text = "施工者名（*）";
            //
            // txtSekoshaMei
            //
            txtSekoshaMei.ImeMode = ImeMode.Hiragana;
            txtSekoshaMei.Location = new Point(120, 42);
            txtSekoshaMei.MaxLength = 50;
            txtSekoshaMei.Name = "txtSekoshaMei";
            txtSekoshaMei.Size = new Size(320, 19);
            txtSekoshaMei.TabIndex = 3;
            //
            // lblGenbaMei
            //
            lblGenbaMei.AutoSize = true;
            lblGenbaMei.Location = new Point(20, 72);
            lblGenbaMei.Name = "lblGenbaMei";
            lblGenbaMei.Size = new Size(65, 12);
            lblGenbaMei.TabIndex = 4;
            lblGenbaMei.Text = "現場名（*）";
            //
            // txtGenbaMei
            //
            txtGenbaMei.ImeMode = ImeMode.Hiragana;
            txtGenbaMei.Location = new Point(120, 69);
            txtGenbaMei.MaxLength = 50;
            txtGenbaMei.Name = "txtGenbaMei";
            txtGenbaMei.Size = new Size(320, 19);
            txtGenbaMei.TabIndex = 5;
            //
            // lblGenbaJusho
            //
            lblGenbaJusho.AutoSize = true;
            lblGenbaJusho.Location = new Point(20, 99);
            lblGenbaJusho.Name = "lblGenbaJusho";
            lblGenbaJusho.Size = new Size(53, 12);
            lblGenbaJusho.TabIndex = 6;
            lblGenbaJusho.Text = "現場住所";
            //
            // txtGenbaJusho
            //
            txtGenbaJusho.ImeMode = ImeMode.Hiragana;
            txtGenbaJusho.Location = new Point(120, 96);
            txtGenbaJusho.MaxLength = 100;
            txtGenbaJusho.Name = "txtGenbaJusho";
            txtGenbaJusho.Size = new Size(480, 19);
            txtGenbaJusho.TabIndex = 7;
            //
            // lblTel
            //
            lblTel.AutoSize = true;
            lblTel.Location = new Point(20, 126);
            lblTel.Name = "lblTel";
            lblTel.Size = new Size(29, 12);
            lblTel.TabIndex = 8;
            lblTel.Text = "電話";
            //
            // txtTel
            //
            txtTel.ImeMode = ImeMode.Disable;
            txtTel.Location = new Point(120, 123);
            txtTel.MaxLength = 20;
            txtTel.Name = "txtTel";
            txtTel.Size = new Size(150, 19);
            txtTel.TabIndex = 9;
            //
            // lblBiko
            //
            lblBiko.AutoSize = true;
            lblBiko.Location = new Point(20, 153);
            lblBiko.Name = "lblBiko";
            lblBiko.Size = new Size(29, 12);
            lblBiko.TabIndex = 10;
            lblBiko.Text = "備考";
            //
            // txtBiko
            //
            txtBiko.ImeMode = ImeMode.Hiragana;
            txtBiko.Location = new Point(120, 150);
            txtBiko.MaxLength = 200;
            txtBiko.Name = "txtBiko";
            txtBiko.Size = new Size(480, 19);
            txtBiko.TabIndex = 11;
            //
            // btnShinki
            //
            btnShinki.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnShinki.Location = new Point(438, 185);
            btnShinki.Name = "btnShinki";
            btnShinki.Size = new Size(80, 28);
            btnShinki.TabIndex = 12;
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
            btnToroku.TabIndex = 13;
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
            btnSakujo.TabIndex = 14;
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
            btnTojiru.TabIndex = 15;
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
            dgvIchiran.Columns.AddRange(new DataGridViewColumn[] { colKeiyakuCd, colSekoshaMei, colGenbaMei, colGenbaJusho, colTel, colBiko });
            dgvIchiran.Location = new Point(12, 225);
            dgvIchiran.MultiSelect = false;
            dgvIchiran.Name = "dgvIchiran";
            dgvIchiran.ReadOnly = true;
            dgvIchiran.RowHeadersVisible = false;
            dgvIchiran.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvIchiran.Size = new Size(776, 363);
            dgvIchiran.TabIndex = 16;
            dgvIchiran.CellClick += dgvIchiran_CellClick;
            dgvIchiran.SelectionChanged += dgvIchiran_SelectionChanged;
            //
            // colKeiyakuCd
            //
            colKeiyakuCd.DataPropertyName = "KEIYAKU_CD";
            colKeiyakuCd.HeaderText = "契約コード";
            colKeiyakuCd.Name = "colKeiyakuCd";
            colKeiyakuCd.ReadOnly = true;
            colKeiyakuCd.Width = 75;
            //
            // colSekoshaMei
            //
            colSekoshaMei.DataPropertyName = "SEKOSHA_MEI";
            colSekoshaMei.HeaderText = "施工者名";
            colSekoshaMei.Name = "colSekoshaMei";
            colSekoshaMei.ReadOnly = true;
            colSekoshaMei.Width = 130;
            //
            // colGenbaMei
            //
            colGenbaMei.DataPropertyName = "GENBA_MEI";
            colGenbaMei.HeaderText = "現場名";
            colGenbaMei.Name = "colGenbaMei";
            colGenbaMei.ReadOnly = true;
            colGenbaMei.Width = 120;
            //
            // colGenbaJusho
            //
            colGenbaJusho.DataPropertyName = "GENBA_JUSHO";
            colGenbaJusho.HeaderText = "現場住所";
            colGenbaJusho.Name = "colGenbaJusho";
            colGenbaJusho.ReadOnly = true;
            colGenbaJusho.Width = 160;
            //
            // colTel
            //
            colTel.DataPropertyName = "TEL";
            colTel.HeaderText = "電話";
            colTel.Name = "colTel";
            colTel.ReadOnly = true;
            colTel.Width = 90;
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
            // FrmKeiyaku
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 600);
            Controls.Add(dgvIchiran);
            Controls.Add(btnTojiru);
            Controls.Add(btnSakujo);
            Controls.Add(btnToroku);
            Controls.Add(btnShinki);
            Controls.Add(txtBiko);
            Controls.Add(lblBiko);
            Controls.Add(txtTel);
            Controls.Add(lblTel);
            Controls.Add(txtGenbaJusho);
            Controls.Add(lblGenbaJusho);
            Controls.Add(txtGenbaMei);
            Controls.Add(lblGenbaMei);
            Controls.Add(txtSekoshaMei);
            Controls.Add(lblSekoshaMei);
            Controls.Add(txtKeiyakuCd);
            Controls.Add(lblKeiyakuCd);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(640, 400);
            Name = "FrmKeiyaku";
            StartPosition = FormStartPosition.CenterParent;
            Text = "契約マスタ（現場情報）";
            Load += FrmKeiyaku_Load;
            Shown += FrmKeiyaku_Shown;
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblKeiyakuCd;
        private TextBox txtKeiyakuCd;
        private Label lblSekoshaMei;
        private TextBox txtSekoshaMei;
        private Label lblGenbaMei;
        private TextBox txtGenbaMei;
        private Label lblGenbaJusho;
        private TextBox txtGenbaJusho;
        private Label lblTel;
        private TextBox txtTel;
        private Label lblBiko;
        private TextBox txtBiko;
        private Button btnShinki;
        private Button btnToroku;
        private Button btnSakujo;
        private Button btnTojiru;
        private DataGridView dgvIchiran;
        private DataGridViewTextBoxColumn colKeiyakuCd;
        private DataGridViewTextBoxColumn colSekoshaMei;
        private DataGridViewTextBoxColumn colGenbaMei;
        private DataGridViewTextBoxColumn colGenbaJusho;
        private DataGridViewTextBoxColumn colTel;
        private DataGridViewTextBoxColumn colBiko;
    }
}
