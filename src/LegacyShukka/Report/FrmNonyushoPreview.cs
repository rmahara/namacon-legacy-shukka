using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Printing;
using LegacyShukka.Common;

namespace LegacyShukka.Report
{
    /// <summary>
    /// レディーミクストコンクリート納入書 プレビュー（設計書 7-2）。
    /// 出荷実績の画面から、選んでいる伝票の出荷No を受け取って開く。印刷と PDF 出力ができる
    /// </summary>
    public partial class FrmNonyushoPreview : Form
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

        private readonly DenpyoKey _key;
        private NonyushoPrint? _print;

        /// <summary>
        /// デザイナー用（対象なし）
        /// </summary>
        public FrmNonyushoPreview()
            : this(new DenpyoKey("", 0, 0, 0))
        {
        }

        /// <summary>
        /// 対象の伝票を指定して開く
        /// </summary>
        /// <param name="key">伝票のキー</param>
        public FrmNonyushoPreview(DenpyoKey key)
        {
            InitializeComponent();
            // 画面のフォント（GamenFont.FONT_SIZE）にして、作業領域に収める
            GamenFont.Tekiyo(this);
            _key = key ?? new DenpyoKey("", 0, 0, 0);

            cmbBairitsu.Items.AddRange(BAIRITSU_LIST.Select(b => (object)b.Mei).ToArray());
            cmbBairitsu.SelectedIndex = 0;
            HyojiButton();
        }

        // ============================================================
        // 初期表示
        // ============================================================

        private void FrmNonyushoPreview_Load(object? sender, EventArgs e)
        {
            try
            {
                // データは先に組み立てておく（プレビューの描画中に DB の例外を出さないため）
                _print = new NonyushoPrint(NonyushoData.Sakusei(_key));
                ppcPreview.Document = _print.Document;
                HyojiButton();
            }
            catch (Exception ex)
            {
                MessageBox.Show("納入書の作成に失敗しました。\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }

        private void FrmNonyushoPreview_FormClosed(object? sender, FormClosedEventArgs e)
        {
            ppcPreview.Document = null;
            _print?.Dispose();
            _print = null;
        }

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

        /// <summary>印刷・PDF 出力のボタンは、納入書を作れたときだけ使える</summary>
        private void HyojiButton()
        {
            btnInsatsu.Enabled = _print != null;
            btnPdf.Enabled = _print != null;
        }

        // ============================================================
        // 印刷・PDF 出力・閉じる
        // ============================================================

        private void btnInsatsu_Click(object? sender, EventArgs e)
        {
            if (_print == null)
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

        private void btnPdf_Click(object? sender, EventArgs e)
        {
            if (_print == null)
            {
                return;
            }
            using var dlg = new SaveFileDialog
            {
                FileName = NonyushoPrint.GetPdfFileMei(_key),
                Filter = "PDF ファイル (*.pdf)|*.pdf",
                DefaultExt = "pdf",
                AddExtension = true,
                OverwritePrompt = true,
            };
            if (dlg.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            Cursor = Cursors.WaitCursor;
            NonyushoPdfKekka kekka;
            try
            {
                kekka = _print.ShutsuryokuPdf(dlg.FileName);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
            if (!kekka.IsSeiko)
            {
                MessageBox.Show(kekka.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            HirakuPdf(dlg.FileName);
        }

        /// <summary>
        /// 出力した PDF を既定のアプリで開く。開けなくても PDF はできているので、その旨を知らせる。
        /// 拡張子が .pdf でないファイルは開かない（.bat などを既定の動作で実行しないため）
        /// </summary>
        private void HirakuPdf(string path)
        {
            if (!NonyushoPrint.IsPdfPath(path))
            {
                MessageBox.Show("拡張子が " + NonyushoPrint.PDF_KAKUCHOSHI + " ではないファイルのため、開きません。\n" + path, Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                using var _ = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException)
            {
                MessageBox.Show("PDF は保存しましたが、開けませんでした。\n" + path + "\n" + ex.Message, Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnClose_Click(object? sender, EventArgs e)
        {
            Close();
        }
    }
}
