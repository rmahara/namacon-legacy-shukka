using System.ComponentModel;
using System.Drawing.Printing;
using LegacyShukka.Common;

namespace LegacyShukka.Report
{
    /// <summary>
    /// 単位量計量印字記録 プレビュー。
    /// 出力条件画面から、対象の出荷No（出荷No 順）と「合否判定基準を印字するか」を受け取って開く
    /// </summary>
    public partial class FrmTanniryoPreview : Form
    {
        /// <summary>拡大率の選択肢。倍率 0 は「全体表示」（ページ全体が入る大きさ）</summary>
        private static readonly (string Mei, double Bairitsu)[] BAIRITSU_LIST =
        {
            ("全体表示", 0d),
            ("50%", 0.5d),
            ("75%", 0.75d),
            ("100%", 1d),
            ("150%", 1.5d),
            ("200%", 2d),
        };

        private readonly IReadOnlyList<DenpyoKey> _denpyoList;
        private readonly bool _isKijunInji;
        private TanniryoPrint? _print;
        /// <summary>帳票に出していないビンの警告（開いたあとに1回だけ出す。なければ null）</summary>
        private string? _keikoku;

        /// <summary>
        /// デザイナー用（対象なし）
        /// </summary>
        public FrmTanniryoPreview()
            : this(Array.Empty<DenpyoKey>(), true)
        {
        }

        /// <summary>
        /// 対象を指定して開く
        /// </summary>
        /// <param name="denpyoList">対象の伝票（出荷日・出荷No・枝番・伝票No の順。1件 1ページ以上）</param>
        /// <param name="isKijunInji">true: 合否判定基準の行を印字する</param>
        public FrmTanniryoPreview(IReadOnlyList<DenpyoKey> denpyoList, bool isKijunInji)
        {
            ArgumentNullException.ThrowIfNull(denpyoList);
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            _denpyoList = denpyoList;
            _isKijunInji = isKijunInji;

            cmbBairitsu.Items.AddRange(BAIRITSU_LIST.Select(b => (object)b.Mei).ToArray());
            cmbBairitsu.SelectedIndex = 0;
            HyojiPage();
            Shown += FrmTanniryoPreview_Shown;
        }

        /// <summary>全ページ数</summary>
        private int PageSu => _print?.PageSu ?? 0;

        // ============================================================
        // 初期表示
        // ============================================================

        private void FrmTanniryoPreview_Load(object? sender, EventArgs e)
        {
            try
            {
                // 計算は先にすべて済ませておく（プレビューの描画中に DB の例外を出さないため）
                var kekkaList = _denpyoList.Select(TanniryoCalc.Sakusei).ToList();
                _keikoku = GetKeikokuMessage(kekkaList);
                _print = new TanniryoPrint(kekkaList, Settei.KaishaMei, _isKijunInji);
                ppcPreview.Document = _print.Document;
                ppcPreview.StartPage = 0;
                HyojiPage();
            }
            catch (Exception ex)
            {
                MessageBox.Show("帳票の作成に失敗しました。\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        /// <summary>プレビューを開いたあとに、帳票に出していないビンの警告を出す（プレビューは開いたまま）</summary>
        private void FrmTanniryoPreview_Shown(object? sender, EventArgs e)
        {
            if (_keikoku != null)
            {
                MessageBox.Show(this, _keikoku, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>
        /// 表示する伝票の警告（TanniryoKekka.Keikoku）を1つのメッセージにまとめる。
        /// 1行に「2026-12-01 出荷No 001-01 の伝票No 2: 警告」（出荷日と出荷No-枝番と伝票No）。警告のある伝票がなければ null
        /// </summary>
        internal static string? GetKeikokuMessage(IEnumerable<TanniryoKekka> kekkaList)
        {
            var gyo = kekkaList
                .SelectMany(k => k.Keikoku.Select(msg =>
                    k.Header.ShukkaBi + " 出荷No " + k.Header.ShukkaNo + " の伝票No " + k.Header.DenpyoNo + ": " + msg))
                .ToList();
            if (gyo.Count == 0)
            {
                return null;
            }
            return "動荷重に値があるのに帳票に出していないビンがあります。そのビンの値は、計・〔A〕〔B〕・判定にも入れていません。\n\n"
                + string.Join("\n", gyo);
        }

        private void FrmTanniryoPreview_FormClosed(object? sender, FormClosedEventArgs e)
        {
            ppcPreview.Document = null;
            _print?.Dispose();
            _print = null;
        }

        // ============================================================
        // 拡大率とページ
        // ============================================================

        private void cmbBairitsu_SelectedIndexChanged(object? sender, EventArgs e)
        {
            int idx = cmbBairitsu.SelectedIndex;
            if (idx < 0 || idx >= BAIRITSU_LIST.Length)
            {
                return;
            }
            double bairitsu = BAIRITSU_LIST[idx].Bairitsu;
            if (bairitsu <= 0d)
            {
                ppcPreview.AutoZoom = true;
            }
            else
            {
                ppcPreview.AutoZoom = false;
                ppcPreview.Zoom = bairitsu;
            }
        }

        private void btnMae_Click(object? sender, EventArgs e)
        {
            if (ppcPreview.StartPage > 0)
            {
                ppcPreview.StartPage--;
            }
        }

        private void btnTsugi_Click(object? sender, EventArgs e)
        {
            if (ppcPreview.StartPage < PageSu - 1)
            {
                ppcPreview.StartPage++;
            }
        }

        private void ppcPreview_StartPageChanged(object? sender, EventArgs e)
        {
            HyojiPage();
        }

        /// <summary>ページ番号（n / 全ページ）とボタンの使用可否を表示する</summary>
        private void HyojiPage()
        {
            int pageSu = PageSu;
            int genzai = pageSu == 0 ? 0 : Math.Min(ppcPreview.StartPage, pageSu - 1) + 1;
            lblPage.Text = genzai + " / " + pageSu;
            btnMae.Enabled = genzai > 1;
            btnTsugi.Enabled = genzai < pageSu;
            btnInsatsu.Enabled = pageSu > 0;
        }

        // ============================================================
        // 印刷・閉じる
        // ============================================================

        private void btnInsatsu_Click(object? sender, EventArgs e)
        {
            if (_print == null || PageSu == 0)
            {
                return;
            }
            try
            {
                using var dlg = new PrintDialog
                {
                    Document = _print.Document,
                    UseEXDialog = true,
                    AllowSomePages = false,
                    AllowSelection = false,
                };
                if (dlg.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                _print.Document.Print();
            }
            catch (Exception ex) when (ex is InvalidPrinterException || ex is Win32Exception || ex is InvalidOperationException)
            {
                MessageBox.Show("印刷できませんでした。\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClose_Click(object? sender, EventArgs e)
        {
            Close();
        }
    }
}
