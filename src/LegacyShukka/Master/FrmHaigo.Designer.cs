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
            DataGridViewCellStyle dataGridViewCellStyle5 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle6 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle7 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle8 = new DataGridViewCellStyle();
            DataGridViewCellStyle dataGridViewCellStyle9 = new DataGridViewCellStyle();
            lblHaigoNo = new Label();
            txtHaigoNo = new TextBox();
            lblYosekiWarimashi = new Label();
            txtYosekiWarimashi = new TextBox();
            lblYobikata = new Label();
            txtYobikata = new TextBox();
            lblYobiKyodo = new Label();
            txtYobiKyodo = new TextBox();
            lblSlump = new Label();
            txtSlump = new TextBox();
            lblSaidaiSunpo = new Label();
            txtSaidaiSunpo = new TextBox();
            lblSaikotsuzaiRitsu = new Label();
            txtSaikotsuzaiRitsu = new TextBox();
            lblCementShurui = new Label();
            txtCementShurui = new TextBox();
            lblBiko = new Label();
            txtBiko = new TextBox();
            dgvTanni = new DataGridView();
            colBinNo = new DataGridViewTextBoxColumn();
            colBinKigo = new DataGridViewTextBoxColumn();
            colZairyoMei = new DataGridViewTextBoxColumn();
            colHiritsu = new DataGridViewTextBoxColumn();
            colHaigoRyo = new DataGridViewTextBoxColumn();
            colHaigoRetsuMei = new DataGridViewTextBoxColumn();
            colTanniRyo = new DataGridViewTextBoxColumn();
            colZairyoKbn = new DataGridViewTextBoxColumn();
            colKeiryoKeta = new DataGridViewTextBoxColumn();
            colKongoHiritsu = new DataGridViewTextBoxColumn();
            btnHanei = new Button();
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
            ((System.ComponentModel.ISupportInitialize)dgvTanni).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).BeginInit();
            SuspendLayout();
            //
            // lblHaigoNo
            //
            lblHaigoNo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblHaigoNo.AutoSize = true;
            lblHaigoNo.Location = new Point(300, 18);
            lblHaigoNo.Name = "lblHaigoNo";
            lblHaigoNo.Size = new Size(77, 12);
            lblHaigoNo.TabIndex = 0;
            lblHaigoNo.Text = "配合番号（*）";
            //
            // txtHaigoNo
            //
            txtHaigoNo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtHaigoNo.ImeMode = ImeMode.Disable;
            txtHaigoNo.Location = new Point(430, 15);
            txtHaigoNo.MaxLength = 10;
            txtHaigoNo.Name = "txtHaigoNo";
            txtHaigoNo.Size = new Size(100, 19);
            txtHaigoNo.TabIndex = 1;
            //
            // lblYosekiWarimashi
            //
            lblYosekiWarimashi.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblYosekiWarimashi.AutoSize = true;
            lblYosekiWarimashi.Location = new Point(550, 18);
            lblYosekiWarimashi.Name = "lblYosekiWarimashi";
            lblYosekiWarimashi.Size = new Size(77, 12);
            lblYosekiWarimashi.TabIndex = 2;
            lblYosekiWarimashi.Text = "容積割増（*）";
            //
            // txtYosekiWarimashi
            //
            txtYosekiWarimashi.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtYosekiWarimashi.ImeMode = ImeMode.Disable;
            txtYosekiWarimashi.Location = new Point(640, 15);
            txtYosekiWarimashi.MaxLength = 5;
            txtYosekiWarimashi.Name = "txtYosekiWarimashi";
            txtYosekiWarimashi.Size = new Size(60, 19);
            txtYosekiWarimashi.TabIndex = 3;
            txtYosekiWarimashi.TextAlign = HorizontalAlignment.Right;
            //
            // lblYobikata
            //
            lblYobikata.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblYobikata.AutoSize = true;
            lblYobikata.Location = new Point(300, 45);
            lblYobikata.Name = "lblYobikata";
            lblYobikata.Size = new Size(65, 12);
            lblYobikata.TabIndex = 4;
            lblYobikata.Text = "呼び方（*）";
            //
            // txtYobikata
            //
            txtYobikata.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtYobikata.ImeMode = ImeMode.Hiragana;
            txtYobikata.Location = new Point(430, 42);
            txtYobikata.MaxLength = 30;
            txtYobikata.Name = "txtYobikata";
            txtYobikata.Size = new Size(200, 19);
            txtYobikata.TabIndex = 5;
            //
            // lblYobiKyodo
            //
            lblYobiKyodo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblYobiKyodo.AutoSize = true;
            lblYobiKyodo.Location = new Point(300, 72);
            lblYobiKyodo.Name = "lblYobiKyodo";
            lblYobiKyodo.Size = new Size(107, 12);
            lblYobiKyodo.TabIndex = 6;
            lblYobiKyodo.Text = "呼び強度（N/mm²）";
            //
            // txtYobiKyodo
            //
            txtYobiKyodo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtYobiKyodo.ImeMode = ImeMode.Disable;
            txtYobiKyodo.Location = new Point(430, 69);
            txtYobiKyodo.MaxLength = 3;
            txtYobiKyodo.Name = "txtYobiKyodo";
            txtYobiKyodo.Size = new Size(50, 19);
            txtYobiKyodo.TabIndex = 7;
            txtYobiKyodo.TextAlign = HorizontalAlignment.Right;
            //
            // lblSlump
            //
            lblSlump.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblSlump.AutoSize = true;
            lblSlump.Location = new Point(550, 72);
            lblSlump.Name = "lblSlump";
            lblSlump.Size = new Size(83, 12);
            lblSlump.TabIndex = 8;
            lblSlump.Text = "スランプ（cm）";
            //
            // txtSlump
            //
            txtSlump.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtSlump.ImeMode = ImeMode.Disable;
            txtSlump.Location = new Point(640, 69);
            txtSlump.MaxLength = 3;
            txtSlump.Name = "txtSlump";
            txtSlump.Size = new Size(50, 19);
            txtSlump.TabIndex = 9;
            txtSlump.TextAlign = HorizontalAlignment.Right;
            //
            // lblSaidaiSunpo
            //
            lblSaidaiSunpo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblSaidaiSunpo.AutoSize = true;
            lblSaidaiSunpo.Location = new Point(300, 99);
            lblSaidaiSunpo.Name = "lblSaidaiSunpo";
            lblSaidaiSunpo.Size = new Size(125, 12);
            lblSaidaiSunpo.TabIndex = 10;
            lblSaidaiSunpo.Text = "粗骨材の最大寸法（mm）";
            //
            // txtSaidaiSunpo
            //
            txtSaidaiSunpo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtSaidaiSunpo.ImeMode = ImeMode.Disable;
            txtSaidaiSunpo.Location = new Point(430, 96);
            txtSaidaiSunpo.MaxLength = 3;
            txtSaidaiSunpo.Name = "txtSaidaiSunpo";
            txtSaidaiSunpo.Size = new Size(50, 19);
            txtSaidaiSunpo.TabIndex = 11;
            txtSaidaiSunpo.TextAlign = HorizontalAlignment.Right;
            //
            // lblSaikotsuzaiRitsu
            //
            lblSaikotsuzaiRitsu.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblSaikotsuzaiRitsu.AutoSize = true;
            lblSaikotsuzaiRitsu.Location = new Point(550, 99);
            lblSaikotsuzaiRitsu.Name = "lblSaikotsuzaiRitsu";
            lblSaikotsuzaiRitsu.Size = new Size(77, 12);
            lblSaikotsuzaiRitsu.TabIndex = 12;
            lblSaikotsuzaiRitsu.Text = "細骨材率（%）";
            //
            // txtSaikotsuzaiRitsu
            //
            txtSaikotsuzaiRitsu.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtSaikotsuzaiRitsu.ImeMode = ImeMode.Disable;
            txtSaikotsuzaiRitsu.Location = new Point(640, 96);
            txtSaikotsuzaiRitsu.MaxLength = 5;
            txtSaikotsuzaiRitsu.Name = "txtSaikotsuzaiRitsu";
            txtSaikotsuzaiRitsu.Size = new Size(50, 19);
            txtSaikotsuzaiRitsu.TabIndex = 13;
            txtSaikotsuzaiRitsu.TextAlign = HorizontalAlignment.Right;
            //
            // lblCementShurui
            //
            lblCementShurui.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblCementShurui.AutoSize = true;
            lblCementShurui.Location = new Point(300, 126);
            lblCementShurui.Name = "lblCementShurui";
            lblCementShurui.Size = new Size(89, 12);
            lblCementShurui.TabIndex = 14;
            lblCementShurui.Text = "セメントの種類";
            //
            // txtCementShurui
            //
            txtCementShurui.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtCementShurui.ImeMode = ImeMode.Hiragana;
            txtCementShurui.Location = new Point(430, 123);
            txtCementShurui.MaxLength = 30;
            txtCementShurui.Name = "txtCementShurui";
            txtCementShurui.Size = new Size(200, 19);
            txtCementShurui.TabIndex = 15;
            //
            // lblBiko
            //
            lblBiko.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblBiko.AutoSize = true;
            lblBiko.Location = new Point(300, 153);
            lblBiko.Name = "lblBiko";
            lblBiko.Size = new Size(29, 12);
            lblBiko.TabIndex = 16;
            lblBiko.Text = "備考";
            //
            // txtBiko
            //
            txtBiko.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtBiko.ImeMode = ImeMode.Hiragana;
            txtBiko.Location = new Point(430, 150);
            txtBiko.MaxLength = 200;
            txtBiko.Name = "txtBiko";
            txtBiko.Size = new Size(358, 19);
            txtBiko.TabIndex = 17;
            //
            // dgvTanni
            //
            dgvTanni.AllowUserToAddRows = false;
            dgvTanni.AllowUserToDeleteRows = false;
            dgvTanni.AllowUserToResizeRows = false;
            dgvTanni.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            dgvTanni.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvTanni.Columns.AddRange(new DataGridViewColumn[] { colBinNo, colBinKigo, colZairyoMei, colHiritsu, colHaigoRyo, colHaigoRetsuMei, colTanniRyo, colZairyoKbn, colKeiryoKeta, colKongoHiritsu });
            dgvTanni.EditMode = DataGridViewEditMode.EditOnEnter;
            dgvTanni.Location = new Point(300, 180);
            dgvTanni.MultiSelect = false;
            dgvTanni.Name = "dgvTanni";
            dgvTanni.RowHeadersVisible = false;
            dgvTanni.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvTanni.Size = new Size(488, 368);
            dgvTanni.TabIndex = 18;
            //
            // colBinNo
            //
            dataGridViewCellStyle1.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle1.BackColor = SystemColors.Control;
            colBinNo.DefaultCellStyle = dataGridViewCellStyle1;
            colBinNo.HeaderText = "ビン番号";
            colBinNo.Name = "colBinNo";
            colBinNo.ReadOnly = true;
            colBinNo.SortMode = DataGridViewColumnSortMode.NotSortable;
            colBinNo.Width = 72;
            //
            // colBinKigo
            //
            dataGridViewCellStyle2.BackColor = SystemColors.Control;
            colBinKigo.DefaultCellStyle = dataGridViewCellStyle2;
            colBinKigo.HeaderText = "記号";
            colBinKigo.Name = "colBinKigo";
            colBinKigo.ReadOnly = true;
            colBinKigo.SortMode = DataGridViewColumnSortMode.NotSortable;
            colBinKigo.Width = 48;
            //
            // colZairyoMei
            //
            colZairyoMei.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colZairyoMei.MinimumWidth = 70;
            colZairyoMei.DefaultCellStyle = dataGridViewCellStyle2;
            colZairyoMei.HeaderText = "材料名";
            colZairyoMei.Name = "colZairyoMei";
            colZairyoMei.ReadOnly = true;
            colZairyoMei.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // colHiritsu
            //
            dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle4.BackColor = SystemColors.Control;
            colHiritsu.DefaultCellStyle = dataGridViewCellStyle4;
            colHiritsu.HeaderText = "比率";
            colHiritsu.Name = "colHiritsu";
            colHiritsu.ReadOnly = true;
            colHiritsu.SortMode = DataGridViewColumnSortMode.NotSortable;
            colHiritsu.Width = 50;
            //
            // colHaigoRyo
            //
            dataGridViewCellStyle5.Alignment = DataGridViewContentAlignment.MiddleRight;
            colHaigoRyo.DefaultCellStyle = dataGridViewCellStyle5;
            colHaigoRyo.HeaderText = "単位量";
            colHaigoRyo.MaxInputLength = 10;
            colHaigoRyo.Name = "colHaigoRyo";
            colHaigoRyo.SortMode = DataGridViewColumnSortMode.NotSortable;
            colHaigoRyo.Width = 60;
            //
            // colHaigoRetsuMei
            //
            dataGridViewCellStyle3.BackColor = SystemColors.Control;
            colHaigoRetsuMei.DefaultCellStyle = dataGridViewCellStyle3;
            colHaigoRetsuMei.HeaderText = "配合表の列";
            colHaigoRetsuMei.Name = "colHaigoRetsuMei";
            colHaigoRetsuMei.ReadOnly = true;
            colHaigoRetsuMei.SortMode = DataGridViewColumnSortMode.NotSortable;
            colHaigoRetsuMei.Width = 80;
            //
            // colTanniRyo
            //
            dataGridViewCellStyle6.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle6.BackColor = SystemColors.Control;
            colTanniRyo.DefaultCellStyle = dataGridViewCellStyle6;
            colTanniRyo.HeaderText = "配合表単位量";
            colTanniRyo.Name = "colTanniRyo";
            colTanniRyo.ReadOnly = true;
            colTanniRyo.SortMode = DataGridViewColumnSortMode.NotSortable;
            colTanniRyo.Width = 96;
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
            // colKongoHiritsu
            //
            colKongoHiritsu.HeaderText = "反映に使った比率";
            colKongoHiritsu.Name = "colKongoHiritsu";
            colKongoHiritsu.ReadOnly = true;
            colKongoHiritsu.Visible = false;
            //
            // btnHanei
            //
            btnHanei.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnHanei.Location = new Point(300, 560);
            btnHanei.Name = "btnHanei";
            btnHanei.Size = new Size(130, 28);
            btnHanei.TabIndex = 19;
            btnHanei.Text = "配合表単位量に反映";
            btnHanei.UseVisualStyleBackColor = true;
            btnHanei.Click += btnHanei_Click;
            //
            // btnShinki
            //
            btnShinki.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnShinki.Location = new Point(438, 560);
            btnShinki.Name = "btnShinki";
            btnShinki.Size = new Size(80, 28);
            btnShinki.TabIndex = 20;
            btnShinki.Text = "新規";
            btnShinki.UseVisualStyleBackColor = true;
            btnShinki.Click += btnShinki_Click;
            //
            // btnToroku
            //
            btnToroku.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnToroku.Location = new Point(528, 560);
            btnToroku.Name = "btnToroku";
            btnToroku.Size = new Size(80, 28);
            btnToroku.TabIndex = 21;
            btnToroku.Text = "登録";
            btnToroku.UseVisualStyleBackColor = true;
            btnToroku.Click += btnToroku_Click;
            //
            // btnSakujo
            //
            btnSakujo.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSakujo.Location = new Point(618, 560);
            btnSakujo.Name = "btnSakujo";
            btnSakujo.Size = new Size(80, 28);
            btnSakujo.TabIndex = 22;
            btnSakujo.Text = "削除";
            btnSakujo.UseVisualStyleBackColor = true;
            btnSakujo.Click += btnSakujo_Click;
            //
            // btnTojiru
            //
            btnTojiru.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnTojiru.Location = new Point(708, 560);
            btnTojiru.Name = "btnTojiru";
            btnTojiru.Size = new Size(80, 28);
            btnTojiru.TabIndex = 23;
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
            dgvIchiran.Location = new Point(12, 15);
            dgvIchiran.MultiSelect = false;
            dgvIchiran.Name = "dgvIchiran";
            dgvIchiran.ReadOnly = true;
            dgvIchiran.RowHeadersVisible = false;
            dgvIchiran.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvIchiran.Size = new Size(276, 533);
            dgvIchiran.TabIndex = 24;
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
            dataGridViewCellStyle7.Alignment = DataGridViewContentAlignment.MiddleRight;
            colYobiKyodo.DefaultCellStyle = dataGridViewCellStyle7;
            colYobiKyodo.DataPropertyName = "YOBI_KYODO";
            colYobiKyodo.HeaderText = "呼び強度";
            colYobiKyodo.Name = "colYobiKyodo";
            colYobiKyodo.ReadOnly = true;
            colYobiKyodo.Width = 70;
            //
            // colSlump
            //
            dataGridViewCellStyle8.Alignment = DataGridViewContentAlignment.MiddleRight;
            colSlump.DefaultCellStyle = dataGridViewCellStyle8;
            colSlump.DataPropertyName = "SLUMP";
            colSlump.HeaderText = "スランプ";
            colSlump.Name = "colSlump";
            colSlump.ReadOnly = true;
            colSlump.Width = 60;
            //
            // colSaidaiSunpo
            //
            colSaidaiSunpo.DefaultCellStyle = dataGridViewCellStyle8;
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
            dataGridViewCellStyle9.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridViewCellStyle9.Format = "0.000";
            colYosekiWarimashi.DefaultCellStyle = dataGridViewCellStyle9;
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
            Controls.Add(btnHanei);
            Controls.Add(dgvTanni);
            Controls.Add(txtBiko);
            Controls.Add(lblBiko);
            Controls.Add(txtCementShurui);
            Controls.Add(lblCementShurui);
            Controls.Add(txtSaikotsuzaiRitsu);
            Controls.Add(lblSaikotsuzaiRitsu);
            Controls.Add(txtSaidaiSunpo);
            Controls.Add(lblSaidaiSunpo);
            Controls.Add(txtSlump);
            Controls.Add(lblSlump);
            Controls.Add(txtYobiKyodo);
            Controls.Add(lblYobiKyodo);
            Controls.Add(txtYobikata);
            Controls.Add(lblYobikata);
            Controls.Add(txtYosekiWarimashi);
            Controls.Add(lblYosekiWarimashi);
            Controls.Add(txtHaigoNo);
            Controls.Add(lblHaigoNo);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(660, 420);
            Name = "FrmHaigo";
            StartPosition = FormStartPosition.CenterParent;
            Text = "配合情報";
            Load += FrmHaigo_Load;
            Shown += FrmHaigo_Shown;
            ((System.ComponentModel.ISupportInitialize)dgvTanni).EndInit();
            ((System.ComponentModel.ISupportInitialize)dgvIchiran).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblHaigoNo;
        private TextBox txtHaigoNo;
        private Label lblYosekiWarimashi;
        private TextBox txtYosekiWarimashi;
        private Label lblYobikata;
        private TextBox txtYobikata;
        private Label lblYobiKyodo;
        private TextBox txtYobiKyodo;
        private Label lblSlump;
        private TextBox txtSlump;
        private Label lblSaidaiSunpo;
        private TextBox txtSaidaiSunpo;
        private Label lblSaikotsuzaiRitsu;
        private TextBox txtSaikotsuzaiRitsu;
        private Label lblCementShurui;
        private TextBox txtCementShurui;
        private Label lblBiko;
        private TextBox txtBiko;
        private DataGridView dgvTanni;
        private DataGridViewTextBoxColumn colBinNo;
        private DataGridViewTextBoxColumn colBinKigo;
        private DataGridViewTextBoxColumn colZairyoMei;
        private DataGridViewTextBoxColumn colHaigoRetsuMei;
        private DataGridViewTextBoxColumn colHiritsu;
        private DataGridViewTextBoxColumn colHaigoRyo;
        private DataGridViewTextBoxColumn colTanniRyo;
        private DataGridViewTextBoxColumn colZairyoKbn;
        private DataGridViewTextBoxColumn colKeiryoKeta;
        private DataGridViewTextBoxColumn colKongoHiritsu;
        private Button btnHanei;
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
