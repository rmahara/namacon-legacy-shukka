using System.Windows.Forms;
using LegacyShukka.Common;
using LegacyShukka.Master;
using LegacyShukka.Report;
using LegacyShukka.Shukka;

namespace LegacyShukka.Tests;

/// <summary>
/// 14pt にした画面の配置を確かめる（設計書 3）。
/// ・1366×768 の画面（タスクバーを除く作業領域 1366×728）でも、入力欄とボタンが全部画面の中にある
/// ・部品が重ならない、ボタンや見出しの文字が切れない
/// ・一覧のある画面はサイズを変えられて、一覧が Anchor で広がる
/// </summary>
public class GamenLayoutTests
{
    /// <summary>1366×768 の画面の作業領域（タスクバーの高さ 40 を除く）</summary>
    private static readonly Size SAGYO_RYOIKI_1366 = new(1366, 728);

    /// <summary>一覧に少なくとも見えてほしい行数（見出しを含む）</summary>
    private const int ICHIRAN_GYO_SU_MIN = 3;

    /// <summary>ボタンの文字の左右の余白（合計）</summary>
    private const int BUTTON_YOHAKU_YOKO = 12;

    /// <summary>
    /// 一覧の列見出しの文字の左右の余白（合計）。並べ替えの印の場所も含む
    /// （見出しの幅＋約 25 より狭いと2行に折り返すのを目で確かめた。少し余裕をみた値）
    /// </summary>
    private const int MIDASHI_YOHAKU_YOKO = 30;

    /// <summary>一覧のある画面の最小の幅の上限（作業領域の幅に対する割合）</summary>
    private const double SAISHO_HABA_WARIAI_MAX = 0.8;

    public static TheoryData<Type> Forms => new()
    {
        typeof(FrmMenu),
        typeof(FrmKeiyaku),
        typeof(FrmHaigo),
        typeof(FrmBin),
        typeof(FrmYotei),
        typeof(FrmJisseki),
        typeof(FrmDokaju),
        typeof(FrmTanniryoJoken),
        typeof(FrmTanniryoPreview),
        typeof(FrmNonyushoPreview),
    };

    public static TheoryData<Type> IchiranForms => new()
    {
        typeof(FrmKeiyaku),
        typeof(FrmHaigo),
        typeof(FrmBin),
        typeof(FrmYotei),
        typeof(FrmJisseki),
        typeof(FrmDokaju),
    };

    [Theory]
    [MemberData(nameof(Forms))]
    public void 作業領域が1366x728でも入力欄とボタンが全部画面の中にある(Type formType)
    {
        var mondai = new List<string>();
        StaHelper.Run(() =>
        {
            using var frm = (Form)Activator.CreateInstance(formType)!;
            if (frm.MinimumSize.Width > SAGYO_RYOIKI_1366.Width || frm.MinimumSize.Height > SAGYO_RYOIKI_1366.Height)
            {
                mondai.Add("最小の大きさ " + frm.MinimumSize + " が作業領域より大きい");
            }
            OsameruSize(frm, SAGYO_RYOIKI_1366);

            mondai.AddRange(GetHamidashi(frm));
        });

        Assert.True(mondai.Count == 0, string.Join("\n", mondai));
    }

    [Theory]
    [MemberData(nameof(Forms))]
    public void 部品が重ならずボタンや見出しの文字が切れない(Type formType)
    {
        var mondai = new List<string>();
        StaHelper.Run(() =>
        {
            using var frm = (Form)Activator.CreateInstance(formType)!;
            // 開いたときの大きさと、1366×728 に収めたときの大きさの両方で確かめる
            mondai.AddRange(GetKasanari(frm).Select(m => "開いたとき: " + m));
            mondai.AddRange(GetMojiKire(frm).Select(m => "開いたとき: " + m));
            OsameruSize(frm, SAGYO_RYOIKI_1366);
            mondai.AddRange(GetKasanari(frm).Select(m => "1366×728: " + m));
            mondai.AddRange(GetMojiKire(frm).Select(m => "1366×728: " + m));
        });

        Assert.True(mondai.Count == 0, string.Join("\n", mondai.Distinct()));
    }

    [Theory]
    [MemberData(nameof(IchiranForms))]
    public void 最小の大きさまで縮めても部品が画面の中にあり重ならず文字が切れない(Type formType)
    {
        var mondai = new List<string>();
        StaHelper.Run(() =>
        {
            using var frm = (Form)Activator.CreateInstance(formType)!;
            frm.WindowState = FormWindowState.Normal;
            frm.Size = frm.MinimumSize;
            frm.PerformLayout();
            mondai.AddRange(GetHamidashi(frm));
            mondai.AddRange(GetKasanari(frm));
            mondai.AddRange(GetMojiKire(frm));
        });

        Assert.True(mondai.Count == 0, string.Join("\n", mondai.Distinct()));
    }

    [Theory]
    [MemberData(nameof(IchiranForms))]
    public void 最小の幅は作業領域の幅いっぱいにしない(Type formType)
    {
        // 16pt のときは最小の幅が 1366 近くまで広がっていた。14pt では部品が入る分まで詰めて、画面を横に狭められるようにする
        int haba = 0;
        StaHelper.Run(() =>
        {
            using var frm = (Form)Activator.CreateInstance(formType)!;
            haba = frm.MinimumSize.Width;
        });

        Assert.True(haba <= SAGYO_RYOIKI_1366.Width * SAISHO_HABA_WARIAI_MAX,
            "最小の幅 " + haba + " が作業領域の幅 " + SAGYO_RYOIKI_1366.Width + " の " + SAISHO_HABA_WARIAI_MAX + " 倍より大きい");
    }

    [Theory]
    [MemberData(nameof(IchiranForms))]
    public void 一覧のある画面はサイズを変えられて一覧が広がる(Type formType)
    {
        FormBorderStyle waku = FormBorderStyle.None;
        var ichiran = new List<(string Name, AnchorStyles Anchor, int TakasaMae, int TakasaAto)>();
        StaHelper.Run(() =>
        {
            using var frm = (Form)Activator.CreateInstance(formType)!;
            waku = frm.FormBorderStyle;
            OsameruSize(frm, SAGYO_RYOIKI_1366);
            var mae = GetKoControl(frm).OfType<DataGridView>().ToDictionary(d => d.Name, d => d.Height);
            frm.Height += 100;
            frm.PerformLayout();
            foreach (DataGridView dgv in GetKoControl(frm).OfType<DataGridView>())
            {
                ichiran.Add((dgv.Name, dgv.Anchor, mae[dgv.Name], dgv.Height));
            }
        });

        Assert.Equal(FormBorderStyle.Sizable, waku);
        Assert.NotEmpty(ichiran);
        Assert.All(ichiran, d =>
        {
            Assert.True(d.Anchor.HasFlag(AnchorStyles.Top | AnchorStyles.Bottom), d.Name + " が上下に広がらない");
            Assert.Equal(d.TakasaMae + 100, d.TakasaAto);
        });
    }

    [Fact]
    public void 開くときに作業領域からはみ出す画面は作業領域に収める()
    {
        Rectangle ato = Rectangle.Empty;
        Rectangle ryoiki = Rectangle.Empty;

        StaHelper.Run(() =>
        {
            // 作業領域より大きく、右下にはみ出した画面（開くとき＝ハンドルを作った後に呼ぶ）。
            // 画面の中心は主モニターの中にあるので、主モニターの作業領域に収まる
            using var frm = new Form { StartPosition = FormStartPosition.Manual };
            _ = frm.Handle;
            ryoiki = Screen.PrimaryScreen!.WorkingArea;
            frm.Bounds = new Rectangle(ryoiki.Left + 100, ryoiki.Top + 100, ryoiki.Width + 100, ryoiki.Height + 100);

            GamenFont.OsameruSagyoRyoiki(frm);
            ato = frm.Bounds;
        });

        Assert.True(ryoiki.Contains(ato), ato + " が作業領域 " + ryoiki + " からはみ出している");
    }

    /// <summary>ビンの初期データの材料名（長いもの）。材料名の列に省略されずに入ってほしい</summary>
    private static readonly string[] NAGAI_ZAIRYO_MEI = { "高炉スラグ微粉末", "普通ポルトランド", "高性能AE減水剤", "フライアッシュ" };

    /// <summary>一覧のセルの文字の左右の余白（合計）</summary>
    private const int CELL_YOHAKU_YOKO = 10;

    public static TheoryData<Type, string> ZairyoMeiIchiran => new()
    {
        { typeof(FrmHaigo), "dgvTanni" },
        { typeof(FrmDokaju), "dgvMeisai" },
    };

    [Theory]
    [MemberData(nameof(ZairyoMeiIchiran))]
    public void 明細の材料名の列は長い材料名も省略せずに入る(Type formType, string dgvName)
    {
        int haba = 0;
        int mojiMax = 0;
        StaHelper.Run(() =>
        {
            using var frm = (Form)Activator.CreateInstance(formType)!;
            var dgv = StaHelper.GetControl<DataGridView>(frm, dgvName);
            var col = dgv.Columns["colZairyoMei"]!;
            haba = col.AutoSizeMode == DataGridViewAutoSizeColumnMode.Fill ? col.MinimumWidth : col.Width;
            Font font = dgv.DefaultCellStyle.Font ?? dgv.Font;
            mojiMax = NAGAI_ZAIRYO_MEI.Max(m => TextRenderer.MeasureText(m, font).Width);
        });

        Assert.True(mojiMax + CELL_YOHAKU_YOKO <= haba, "材料名の文字 " + mojiMax + " が列の幅 " + haba + " に入らない");
    }

    [Fact]
    public void 一覧の列の幅と行の高さはフォントに合わせて広げる()
    {
        int kakuchoGo = 0;
        int gyoTakasa = 0;
        int mojiTakasa = 0;
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran");
            kakuchoGo = dgv.Columns["colShukkaNo"]!.Width;
            gyoTakasa = dgv.RowTemplate.Height;
            mojiTakasa = TextRenderer.MeasureText("あ", dgv.Font).Height;
        });

        // デザイナーの列の幅 70（9pt）より広い
        Assert.True(kakuchoGo > 70, "列の幅 " + kakuchoGo);
        Assert.True(gyoTakasa > mojiTakasa, "行の高さ " + gyoTakasa + "、文字の高さ " + mojiTakasa);
    }

    // ============================================================
    // 補助
    // ============================================================

    /// <summary>画面を作業領域の大きさまで小さくする（大きいときだけ）</summary>
    private static void OsameruSize(Form frm, Size ryoiki)
    {
        frm.WindowState = FormWindowState.Normal;
        frm.Size = new Size(Math.Min(frm.Width, ryoiki.Width), Math.Min(frm.Height, ryoiki.Height));
        frm.PerformLayout();
    }

    /// <summary>画面のクライアント領域からはみ出している部品と、小さすぎる一覧</summary>
    private static IEnumerable<string> GetHamidashi(Form frm)
    {
        Rectangle client = frm.ClientRectangle;
        foreach (Control c in GetKoControl(frm))
        {
            Rectangle r = GetGamenIchi(frm, c);
            if (!client.Contains(r))
            {
                yield return c.Name + " " + r + " が画面 " + client.Size + " からはみ出している";
            }
            if (c is DataGridView dgv && r.Height < GamenFont.GetGyoTakasa(dgv.Font) * ICHIRAN_GYO_SU_MIN)
            {
                yield return c.Name + " の高さ " + r.Height + " が " + ICHIRAN_GYO_SU_MIN + " 行分より小さい";
            }
        }
    }

    /// <summary>同じ親の中で重なっている部品の組</summary>
    private static IEnumerable<string> GetKasanari(Form frm)
    {
        foreach (Control parent in GetKoControl(frm).Prepend(frm).Where(p => p is Form or GroupBox or Panel && p.Controls.Count > 1))
        {
            var ko = parent.Controls.Cast<Control>().ToList();
            for (int i = 0; i < ko.Count; i++)
            {
                for (int j = i + 1; j < ko.Count; j++)
                {
                    if (ko[i].Bounds.IntersectsWith(ko[j].Bounds))
                    {
                        yield return ko[i].Name + " " + ko[i].Bounds + " と " + ko[j].Name + " " + ko[j].Bounds + " が重なっている";
                    }
                }
            }
        }
    }

    /// <summary>文字が入りきらないボタン・ラベル・チェックボックス・グループの見出し・一覧の列見出し</summary>
    private static IEnumerable<string> GetMojiKire(Form frm)
    {
        foreach (Control c in GetKoControl(frm))
        {
            Size moji = TextRenderer.MeasureText(c.Text, c.Font);
            switch (c)
            {
                case Button b when moji.Width + BUTTON_YOHAKU_YOKO > b.Width || moji.Height > b.Height:
                    yield return b.Name + "「" + b.Text + "」の文字 " + moji + " がボタン " + b.Size + " に入らない";
                    break;
                case Label l when l.PreferredSize.Width > l.Width || l.PreferredSize.Height > l.Height:
                    yield return l.Name + "「" + l.Text + "」の文字 " + l.PreferredSize + " がラベル " + l.Size + " に入らない";
                    break;
                case CheckBox k when k.PreferredSize.Width > k.Width || k.PreferredSize.Height > k.Height:
                    yield return k.Name + "「" + k.Text + "」の文字 " + k.PreferredSize + " がチェックボックス " + k.Size + " に入らない";
                    break;
                case GroupBox g when moji.Width + BUTTON_YOHAKU_YOKO > g.Width:
                    yield return g.Name + "「" + g.Text + "」の見出しがグループ " + g.Size + " に入らない";
                    break;
                case DataGridView dgv:
                    foreach (DataGridViewColumn col in dgv.Columns.Cast<DataGridViewColumn>().Where(col => col.Visible))
                    {
                        // Fill の列は狭くなっても最小の幅までなので、最小の幅で確かめる
                        int haba = col.AutoSizeMode == DataGridViewAutoSizeColumnMode.Fill ? col.MinimumWidth : col.Width;
                        int midashi = TextRenderer.MeasureText(col.HeaderText, dgv.ColumnHeadersDefaultCellStyle.Font ?? dgv.Font).Width;
                        if (midashi + MIDASHI_YOHAKU_YOKO > haba)
                        {
                            yield return dgv.Name + " の列「" + col.HeaderText + "」の見出し " + midashi + " が列の幅 " + haba + " に入らない";
                        }
                    }
                    break;
            }
        }
    }

    /// <summary>部品の、画面のクライアント領域の中での位置</summary>
    private static Rectangle GetGamenIchi(Form frm, Control c)
    {
        Rectangle r = c.Bounds;
        for (Control? p = c.Parent; p != null && p != frm; p = p.Parent)
        {
            r.Offset(p.Location);
        }
        return r;
    }

    /// <summary>
    /// 子孫の部品をすべて返す。中に入るのはグループとパネルだけ
    /// （一覧のスクロールバーなど、部品の中の部品は見ない）
    /// </summary>
    private static IEnumerable<Control> GetKoControl(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            yield return c;
            if (c is GroupBox or Panel)
            {
                foreach (Control mago in GetKoControl(c))
                {
                    yield return mago;
                }
            }
        }
    }
}
