namespace LegacyShukka.Master
{
    partial class FrmHaigoTanni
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
            cboHaigoNo = new ComboBox();
            lblHaigoJoho = new Label();
            lblSetsumei = new Label();
            dgvTanni = new DataGridView();
            colBinNo = new DataGridViewTextBoxColumn();
            colZairyoMei = new DataGridViewTextBoxColumn();
            colZairyoKbn = new DataGridViewTextBoxColumn();
            colKeiryoKeta = new DataGridViewTextBoxColumn();
            colTanniRyo = new DataGridViewTextBoxColumn();
            colKongoHiritsu = new DataGridViewTextBoxColumn();
            btnShinki = new Button();
            btnToroku = new Button();
            btnSakujo = new Button();
            btnTojiru = new Button();
            ((System.ComponentModel.ISupportInitialize)dgvTanni).BeginInit();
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
            // cboHaigoNo
            //
            cboHaigoNo.DropDownStyle = ComboBoxStyle.DropDownList;
            cboHaigoNo.FormattingEnabled = true;
            cboHaigoNo.Location = new Point(110, 15);
            cboHaigoNo.Name = "cboHaigoNo";
            cboHaigoNo.Size = new Size(300, 20);
            cboHaigoNo.TabIndex = 1;
            cboHaigoNo.SelectionChangeCommitted += cboHaigoNo_SelectionChangeCommitted;
            //
            // lblHaigoJoho
            //
            lblHaigoJoho.AutoSize = true;
            lblHaigoJoho.Location = new Point(110, 45);
            lblHaigoJoho.Name = "lblHaigoJoho";
            lblHaigoJoho.Size = new Size(0, 12);
            lblHaigoJoho.TabIndex = 2;
            //
            // lblSetsumei
            //
            lblSetsumei.AutoSize = true;
            lblSetsumei.Location = new Point(20, 70);
            lblSetsumei.Name = "lblSetsumei";
            lblSetsumei.Size = new Size(509, 12);
            lblSetsumei.TabIndex = 3;
            lblSetsumei.Text = "使用中のビンの単位量（kg/m³）と、骨材の混合比率（%）を入力してください。単位量が空欄のビンは登録しません。";
            //
            // dgvTanni
            //
            dgvTanni.AllowUserToAddRows = false;
            dgvTanni.AllowUserToDeleteRows = false;
            dgvTanni.AllowUserToResizeRows = false;
            dgvTanni.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            dgvTanni.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvTanni.Columns.AddRange(new DataGridViewColumn[] { colBinNo, colZairyoMei, colZairyoKbn, colKeiryoKeta, colTanniRyo, colKongoHiritsu });
            dgvTanni.EditMode = DataGridViewEditMode.EditOnEnter;
            dgvTanni.Location = new Point(12, 90);
            dgvTanni.MultiSelect = false;
            dgvTanni.Name = "dgvTanni";
            dgvTanni.RowHeadersVisible = false;
            dgvTanni.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvTanni.Size = new Size(776, 452);
            dgvTanni.TabIndex = 4;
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
            colBinNo.Width = 70;
            //
            // colZairyoMei
            //
            dataGridViewCellStyle2.BackColor = SystemColors.Control;
            colZairyoMei.DefaultCellStyle = dataGridViewCellStyle2;
            colZairyoMei.HeaderText = "材料名";
            colZairyoMei.Name = "colZairyoMei";
            colZairyoMei.ReadOnly = true;
            colZairyoMei.SortMode = DataGridViewColumnSortMode.NotSortable;
            colZairyoMei.Width = 150;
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
            // colTanniRyo
            //
            dataGridViewCellStyle3.Alignment = DataGridViewContentAlignment.MiddleRight;
            colTanniRyo.DefaultCellStyle = dataGridViewCellStyle3;
            colTanniRyo.HeaderText = "単位量（kg/m³）";
            colTanniRyo.MaxInputLength = 10;
            colTanniRyo.Name = "colTanniRyo";
            colTanniRyo.SortMode = DataGridViewColumnSortMode.NotSortable;
            colTanniRyo.Width = 120;
            //
            // colKongoHiritsu
            //
            colKongoHiritsu.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            colKongoHiritsu.MinimumWidth = 130;
            dataGridViewCellStyle4.Alignment = DataGridViewContentAlignment.MiddleRight;
            colKongoHiritsu.DefaultCellStyle = dataGridViewCellStyle4;
            colKongoHiritsu.HeaderText = "骨材の混合比率（%）";
            colKongoHiritsu.MaxInputLength = 5;
            colKongoHiritsu.Name = "colKongoHiritsu";
            colKongoHiritsu.SortMode = DataGridViewColumnSortMode.NotSortable;
            //
            // btnShinki
            //
            btnShinki.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnShinki.Location = new Point(438, 556);
            btnShinki.Name = "btnShinki";
            btnShinki.Size = new Size(80, 28);
            btnShinki.TabIndex = 5;
            btnShinki.Text = "新規";
            btnShinki.UseVisualStyleBackColor = true;
            btnShinki.Click += btnShinki_Click;
            //
            // btnToroku
            //
            btnToroku.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnToroku.Location = new Point(528, 556);
            btnToroku.Name = "btnToroku";
            btnToroku.Size = new Size(80, 28);
            btnToroku.TabIndex = 6;
            btnToroku.Text = "登録";
            btnToroku.UseVisualStyleBackColor = true;
            btnToroku.Click += btnToroku_Click;
            //
            // btnSakujo
            //
            btnSakujo.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSakujo.Location = new Point(618, 556);
            btnSakujo.Name = "btnSakujo";
            btnSakujo.Size = new Size(80, 28);
            btnSakujo.TabIndex = 7;
            btnSakujo.Text = "削除";
            btnSakujo.UseVisualStyleBackColor = true;
            btnSakujo.Click += btnSakujo_Click;
            //
            // btnTojiru
            //
            btnTojiru.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnTojiru.Location = new Point(708, 556);
            btnTojiru.Name = "btnTojiru";
            btnTojiru.Size = new Size(80, 28);
            btnTojiru.TabIndex = 8;
            btnTojiru.Text = "閉じる";
            btnTojiru.UseVisualStyleBackColor = true;
            btnTojiru.Click += btnTojiru_Click;
            //
            // FrmHaigoTanni
            //
            AutoScaleDimensions = new SizeF(6F, 12F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 600);
            Controls.Add(btnTojiru);
            Controls.Add(btnSakujo);
            Controls.Add(btnToroku);
            Controls.Add(btnShinki);
            Controls.Add(dgvTanni);
            Controls.Add(lblSetsumei);
            Controls.Add(lblHaigoJoho);
            Controls.Add(cboHaigoNo);
            Controls.Add(lblHaigoNo);
            Font = new Font("MS UI Gothic", 9F, FontStyle.Regular, GraphicsUnit.Point, 128);
            MinimumSize = new Size(640, 400);
            Name = "FrmHaigoTanni";
            StartPosition = FormStartPosition.CenterParent;
            Text = "配合表単位量マスタ";
            Load += FrmHaigoTanni_Load;
            ((System.ComponentModel.ISupportInitialize)dgvTanni).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblHaigoNo;
        private ComboBox cboHaigoNo;
        private Label lblHaigoJoho;
        private Label lblSetsumei;
        private DataGridView dgvTanni;
        private DataGridViewTextBoxColumn colBinNo;
        private DataGridViewTextBoxColumn colZairyoMei;
        private DataGridViewTextBoxColumn colZairyoKbn;
        private DataGridViewTextBoxColumn colKeiryoKeta;
        private DataGridViewTextBoxColumn colTanniRyo;
        private DataGridViewTextBoxColumn colKongoHiritsu;
        private Button btnShinki;
        private Button btnToroku;
        private Button btnSakujo;
        private Button btnTojiru;
    }
}
