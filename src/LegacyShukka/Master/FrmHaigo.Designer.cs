namespace LegacyShukka.Master
{
    partial class FrmHaigo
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
            lblHaigoNo = new Label();
            txtHaigoNo = new TextBox();
            lblYobikata = new Label();
            txtYobikata = new TextBox();
            lblYobiKyodo = new Label();
            txtYobiKyodo = new TextBox();
            lblSlump = new Label();
            txtSlump = new TextBox();
            lblSaidaiSunpo = new Label();
            txtSaidaiSunpo = new TextBox();
            lblCementShurui = new Label();
            txtCementShurui = new TextBox();
            lblYosekiWarimashi = new Label();
            txtYosekiWarimashi = new TextBox();
            lblSaikotsuzaiRitsu = new Label();
            txtSaikotsuzaiRitsu = new TextBox();
            lblBiko = new Label();
            txtBiko = new TextBox();
            btnShinki = new Button();
            btnToroku = new Button();
            btnSakujo = new Button();
            btnTojiru = new Button();
            dgvIchiran = new DataGridView();
            colHaigoNo = new DataGridViewTextBoxColumn();
            colYobikata = new DataGridViewTextBoxColumn();
            colYobiKyodo = new DataGridViewTextBoxColumn();
            colSlump = new DataGridViewTextBoxColumn();
            colSaidaiSunpo = new DataGridViewTextBoxColumn();
            colCementShurui = new DataGridViewTextBoxColumn();
            colYosekiWarimashi = new DataGridViewTextBoxColumn();
            colBiko = new DataGridViewTextBoxColumn();
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).BeginInit();
            SuspendLayout();
            //
            // lblHaigoNo
            //
            lblHaigoNo.AutoSize = true;
            lblHaigoNo.Location = new Point(20, 18);
            lblHaigoNo.Name = "lblHaigoNo";
            lblHaigoNo.Size = new Size(77, 12);
            lblHaigoNo.TabIndex = 0;
            lblHaigoNo.Text = "配合番号（*）";
            //
            // txtHaigoNo
            //
            txtHaigoNo.ImeMode = ImeMode.Disable;
            txtHaigoNo.Location = new Point(150, 15);
            txtHaigoNo.MaxLength = 10;
            txtHaigoNo.Name = "txtHaigoNo";
            txtHaigoNo.Size = new Size(100, 19);
            txtHaigoNo.TabIndex = 1;
            //
            // lblYobikata
            //
            lblYobikata.AutoSize = true;
            lblYobikata.Location = new Point(20, 45);
            lblYobikata.Name = "lblYobikata";
            lblYobikata.Size = new Size(65, 12);
            lblYobikata.TabIndex = 2;
            lblYobikata.Text = "呼び方（*）";
            //
            // txtYobikata
            //
            txtYobikata.ImeMode = ImeMode.Hiragana;
            txtYobikata.Location = new Point(150, 42);
            txtYobikata.MaxLength = 30;
            txtYobikata.Name = "txtYobikata";
            txtYobikata.Size = new Size(200, 19);
            txtYobikata.TabIndex = 3;
            //
            // lblYobiKyodo
            //
            lblYobiKyodo.AutoSize = true;
            lblYobiKyodo.Location = new Point(20, 72);
            lblYobiKyodo.Name = "lblYobiKyodo";
            lblYobiKyodo.Size = new Size(107, 12);
            lblYobiKyodo.TabIndex = 4;
            lblYobiKyodo.Text = "呼び強度（N/mm²）";
            //
            // txtYobiKyodo
            //
            txtYobiKyodo.ImeMode = ImeMode.Disable;
            txtYobiKyodo.Location = new Point(150, 69);
            txtYobiKyodo.MaxLength = 3;
            txtYobiKyodo.Name = "txtYobiKyodo";
            txtYobiKyodo.Size = new Size(50, 19);
            txtYobiKyodo.TabIndex = 5;
            txtYobiKyodo.TextAlign = HorizontalAlignment.Right;
            //
            // lblSlump
            //
            lblSlump.AutoSize = true;
            lblSlump.Location = new Point(20, 99);
            lblSlump.Name = "lblSlump";
            lblSlump.Size = new Size(83, 12);
            lblSlump.TabIndex = 6;
            lblSlump.Text = "スランプ（cm）";
            //
            // txtSlump
            //
            txtSlump.ImeMode = ImeMode.Disable;
            txtSlump.Location = new Point(150, 96);
            txtSlump.MaxLength = 3;
            txtSlump.Name = "txtSlump";
            txtSlump.Size = new Size(50, 19);
            txtSlump.TabIndex = 7;
            txtSlump.TextAlign = HorizontalAlignment.Right;
            //
            // lblSaidaiSunpo
            //
            lblSaidaiSunpo.AutoSize = true;
            lblSaidaiSunpo.Location = new Point(20, 126);
            lblSaidaiSunpo.Name = "lblSaidaiSunpo";
            lblSaidaiSunpo.Size = new Size(125, 12);
            lblSaidaiSunpo.TabIndex = 8;
            lblSaidaiSunpo.Text = "粗骨材の最大寸法（mm）";
            //
            // txtSaidaiSunpo
            //
            txtSaidaiSunpo.ImeMode = ImeMode.Disable;
            txtSaidaiSunpo.Location = new Point(150, 123);
            txtSaidaiSunpo.MaxLength = 3;
            txtSaidaiSunpo.Name = "txtSaidaiSunpo";
            txtSaidaiSunpo.Size = new Size(50, 19);
            txtSaidaiSunpo.TabIndex = 9;
            txtSaidaiSunpo.TextAlign = HorizontalAlignment.Right;
            //
            // lblCementShurui
            //
            lblCementShurui.AutoSize = true;
            lblCementShurui.Location = new Point(20, 153);
            lblCementShurui.Name = "lblCementShurui";
            lblCementShurui.Size = new Size(89, 12);
            lblCementShurui.TabIndex = 10;
            lblCementShurui.Text = "セメントの種類";
            //
            // txtCementShurui
            //
            txtCementShurui.ImeMode = ImeMode.Hiragana;
            txtCementShurui.Location = new Point(150, 150);
            txtCementShurui.MaxLength = 30;
            txtCementShurui.Name = "txtCementShurui";
            txtCementShurui.Size = new Size(200, 19);
            txtCementShurui.TabIndex = 11;
            //
            // lblYosekiWarimashi
            //
            lblYosekiWarimashi.AutoSize = true;
            lblYosekiWarimashi.Location = new Point(20, 180);
            lblYosekiWarimashi.Name = "lblYosekiWarimashi";
            lblYosekiWarimashi.Size = new Size(77, 12);
            lblYosekiWarimashi.TabIndex = 12;
            lblYosekiWarimashi.Text = "容積割増（*）";
            //
            // txtYosekiWarimashi
            //
            txtYosekiWarimashi.ImeMode = ImeMode.Disable;
            txtYosekiWarimashi.Location = new Point(150, 177);
            txtYosekiWarimashi.MaxLength = 5;
            txtYosekiWarimashi.Name = "txtYosekiWarimashi";
            txtYosekiWarimashi.Size = new Size(60, 19);
            txtYosekiWarimashi.TabIndex = 13;
            txtYosekiWarimashi.TextAlign = HorizontalAlignment.Right;
            //
            // lblSaikotsuzaiRitsu
            //
            lblSaikotsuzaiRitsu.AutoSize = true;
            lblSaikotsuzaiRitsu.Location = new Point(240, 180);
            lblSaikotsuzaiRitsu.Name = "lblSaikotsuzaiRitsu";
            lblSaikotsuzaiRitsu.Size = new Size(77, 12);
            lblSaikotsuzaiRitsu.TabIndex = 14;
            lblSaikotsuzaiRitsu.Text = "細骨材率（%）";
            //
            // txtSaikotsuzaiRitsu
            //
            txtSaikotsuzaiRitsu.ImeMode = ImeMode.Disable;
            txtSaikotsuzaiRitsu.Location = new Point(330, 177);
            txtSaikotsuzaiRitsu.MaxLength = 5;
            txtSaikotsuzaiRitsu.Name = "txtSaikotsuzaiRitsu";
            txtSaikotsuzaiRitsu.Size = new Size(50, 19);
            txtSaikotsuzaiRitsu.TabIndex = 15;
            txtSaikotsuzaiRitsu.TextAlign = HorizontalAlignment.Right;
            //
            // lblBiko
            //
            lblBiko.AutoSize = true;
            lblBiko.Location = new Point(20, 207);
            lblBiko.Name = "lblBiko";
            lblBiko.Size = new Size(29, 12);
            lblBiko.TabIndex = 16;
            lblBiko.Text = "備考";
            //
            // txtBiko
            //
            txtBiko.ImeMode = ImeMode.Hiragana;
            txtBiko.Location = new Point(150, 204);
            txtBiko.MaxLength = 200;
            txtBiko.Name = "txtBiko";
            txtBiko.Size = new Size(450, 19);
            txtBiko.TabIndex = 17;
            //
            // btnShinki
            //
            btnShinki.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnShinki.Location = new Point(438, 238);
            btnShinki.Name = "btnShinki";
            btnShinki.Size = new Size(80, 28);
            btnShinki.TabIndex = 18;
            btnShinki.Text = "新規";
            btnShinki.UseVisualStyleBackColor = true;
            btnShinki.Click += btnShinki_Click;
            //
            // btnToroku
            //
            btnToroku.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnToroku.Location = new Point(528, 238);
            btnToroku.Name = "btnToroku";
            btnToroku.Size = new Size(80, 28);
            btnToroku.TabIndex = 19;
            btnToroku.Text = "登録";
            btnToroku.UseVisualStyleBackColor = true;
            btnToroku.Click += btnToroku_Click;
            //
            // btnSakujo
            //
            btnSakujo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSakujo.Location = new Point(618, 238);
            btnSakujo.Name = "btnSakujo";
            btnSakujo.Size = new Size(80, 28);
            btnSakujo.TabIndex = 20;
            btnSakujo.Text = "削除";
            btnSakujo.UseVisualStyleBackColor = true;
            btnSakujo.Click += btnSakujo_Click;
            //
            // btnTojiru
            //
            btnTojiru.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTojiru.Location = new Point(708, 238);
            btnTojiru.Name = "btnTojiru";
            btnTojiru.Size = new Size(80, 28);
            btnTojiru.TabIndex = 21;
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
            dgvIchiran.Columns.AddRange(new DataGridViewColumn[] { colHaigoNo, colYobikata, colYobiKyodo, colSlump, colSaidaiSunpo, colCementShurui, colYosekiWarimashi, colBiko });
            dgvIchiran.Location = new Point(12, 278);
            dgvIchiran.MultiSelect = false;
            dgvIchiran.Name = "dgvIchiran";
            dgvIchiran.ReadOnly = true;
            dgvIchiran.RowHeadersVisible = false;
            dgvIchiran.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvIchiran.Size = new Size(776, 310);
            dgvIchiran.TabIndex = 22;
            dgvIchiran.CellClick += dgvIchiran_CellClick;
            dgvIchiran.SelectionChanged += dgvIchiran_SelectionChanged;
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
            colYobikata.Width = 120;
            //
            // colYobiKyodo
            //
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleRight;
            colYobiKyodo.DefaultCellStyle = dataGridViewCellStyle1;
            colYobiKyodo.DataPropertyName = "YOBI_KYODO";
            colYobiKyodo.HeaderText = "呼び強度";
            colYobiKyodo.Name = "colYobiKyodo";
            colYobiKyodo.ReadOnly = true;
            colYobiKyodo.Width = 70;
            //
            // colSlump
            //
            dataGridViewCellStyle2.Alignment = DataGridViewContentAlignment.MiddleRight;
            colSlump.DefaultCellStyle = dataGridViewCellStyle2;
            colSlump.DataPropertyName = "SLUMP";
            colSlump.HeaderText = "スランプ";
            colSlump.Name = "colSlump";
            colSlump.ReadOnly = true;
            colSlump.Width = 60;
            //
            // colSaidaiSunpo
            //
            dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleRight;
            colSaidaiSunpo.DefaultCellStyle = dataGridViewCellStyle3;
            colSaidaiSunpo.DataPropertyName = "SAIDAI_SUNPO";
            colSaidaiSunpo.HeaderText = "最大寸法";
            colSaidaiSunpo.Name = "colSaidaiSunpo";
            colSaidaiSunpo.ReadOnly = true;
            colSaidaiSunpo.Width = 70;
            //
            // colCementShurui
            //
            colCementShurui.DataPropertyName = "CEMENT_SHURUI";
            colCementShurui.HeaderText = "セメントの種類";
            colCementShurui.Name = "colCementShurui";
            colCementShurui.ReadOnly = true;
            colCementShurui.Width = 150;
            //
            // colYosekiWarimashi
            //
            dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle4.Format = "0.000";
            colYosekiWarimashi.DefaultCellStyle = dataGridViewCellStyle4;
            colYosekiWarimashi.DataPropertyName = "YOSEKI_WARIMASHI";
            colYosekiWarimashi.HeaderText = "容積割増";
            colYosekiWarimashi.Name = "colYosekiWarimashi";
            colYosekiWarimashi.ReadOnly = true;
            colYosekiWarimashi.Width = 70;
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
            // FrmHaigo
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
            Controls.Add(txtSaikotsuzaiRitsu);
            Controls.Add(lblSaikotsuzaiRitsu);
            Controls.Add(txtYosekiWarimashi);
            Controls.Add(lblYosekiWarimashi);
            Controls.Add(txtCementShurui);
            Controls.Add(lblCementShurui);
            Controls.Add(txtSaidaiSunpo);
            Controls.Add(lblSaidaiSunpo);
            Controls.Add(txtSlump);
            Controls.Add(lblSlump);
            Controls.Add(txtYobiKyodo);
            Controls.Add(lblYobiKyodo);
            Controls.Add(txtYobikata);
            Controls.Add(lblYobikata);
            Controls.Add(txtHaigoNo);
            Controls.Add(lblHaigoNo);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(640, 420);
            Name = "FrmHaigo";
            StartPosition = FormStartPosition.CenterParent;
            Text = "配合情報";
            Load += FrmHaigo_Load;
            Shown += FrmHaigo_Shown;
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblHaigoNo;
        private TextBox txtHaigoNo;
        private Label lblYobikata;
        private TextBox txtYobikata;
        private Label lblYobiKyodo;
        private TextBox txtYobiKyodo;
        private Label lblSlump;
        private TextBox txtSlump;
        private Label lblSaidaiSunpo;
        private TextBox txtSaidaiSunpo;
        private Label lblCementShurui;
        private TextBox txtCementShurui;
        private Label lblYosekiWarimashi;
        private TextBox txtYosekiWarimashi;
        private Label lblSaikotsuzaiRitsu;
        private TextBox txtSaikotsuzaiRitsu;
        private Label lblBiko;
        private TextBox txtBiko;
        private Button btnShinki;
        private Button btnToroku;
        private Button btnSakujo;
        private Button btnTojiru;
        private DataGridView dgvIchiran;
        private DataGridViewTextBoxColumn colHaigoNo;
        private DataGridViewTextBoxColumn colYobikata;
        private DataGridViewTextBoxColumn colYobiKyodo;
        private DataGridViewTextBoxColumn colSlump;
        private DataGridViewTextBoxColumn colSaidaiSunpo;
        private DataGridViewTextBoxColumn colCementShurui;
        private DataGridViewTextBoxColumn colYosekiWarimashi;
        private DataGridViewTextBoxColumn colBiko;
    }
}
