using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Drawing.Text;
using LegacyShukka.Common;
using LegacyShukka.Report;

namespace LegacyShukka.Tests;

/// <summary>
/// 帳票の描画を Bitmap に対して実行して確かめる。
/// 環境変数 TANNIRYO_PNG_DIR にフォルダを指定すると、紙面を PNG に書き出す（目で確かめる用）
/// </summary>
[Collection("DB")]
public sealed class TanniryoPrintTests : IDisposable
{
    /// <summary>PNG の解像度（dpi）</summary>
    private const float DPI = 150f;

    private readonly string _dir;
    private readonly string _oldPath;

    public TanniryoPrintTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaPrintTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _oldPath = DbAccess.DbPath;
        DbAccess.DbPath = Path.Combine(_dir, "shukka.db");
        DbInit.Init();
    }

    public void Dispose()
    {
        DbAccess.DbPath = _oldPath;
        try
        {
            Directory.Delete(_dir, true);
        }
        catch (IOException)
        {
            // 一時フォルダの削除に失敗してもテストの結果には関係しない
        }
    }

    [Theory]
    [InlineData("901-02", true)]
    [InlineData("902-01", true)]
    [InlineData("902-01", false)]
    public void 一ページをBitmapに描ける(string shukkaNo, bool isKijunInji)
    {
        var kekka = TanniryoCalc.Sakusei(shukkaNo);
        using var print = new TanniryoPrint(new[] { kekka }, Settei.KaishaMei, isKijunInji);

        using Bitmap bmp = DrawToBitmap(print, kekka, 1);

        // 紙面に何か描かれている（黒い点がある）
        Assert.True(CountKuroi(bmp) > 1000);
        SavePng(bmp, "tanniryo-" + shukkaNo + (isKijunInji ? "" : "-kijun-nashi") + ".png");
    }

    [Fact]
    public void 表の下にはフッターの枠や補足の文字を描かない()
    {
        // 利用者の要望でフッター（出力順と補足の枠）を廃止した
        var kekka = TanniryoCalc.Sakusei("901-02");
        using var print = new TanniryoPrint(new[] { kekka }, Settei.KaishaMei, true);
        var layout = TanniryoLayout.KeisanA4(TanniryoPrint.GetInjiGyo(kekka, true), kekka.Retsu);

        using Bitmap bmp = DrawToBitmap(print, kekka, 1);

        // 表の下端の実線より下（紙の下端まで）は何も描かれていない
        var shita = RectangleF.FromLTRB(0f, layout.HyoBottom + 3f, TanniryoLayout.A4_YOKO_HABA, TanniryoLayout.A4_YOKO_TAKASA);
        Assert.Equal(0, CountKuroi(bmp, shita));
    }

    [Fact]
    public void 長い材料名でも列見出しが隣の列にはみ出さない()
    {
        // 材料名の上限（全角 20 文字）と、レビューで見つかった長さ（全角 9 文字）
        DbAccess.Execute("UPDATE M_BIN SET ZAIRYO_MEI = '高性能ＡＥ減水剤標準形Ｉ種遅延形第一工場' WHERE BIN_NO IN (1, 5, 8)");
        DbAccess.Execute("UPDATE M_BIN SET ZAIRYO_MEI = '高性能AE減水剤①' WHERE BIN_NO = 11");
        DbAccess.Execute("UPDATE M_BIN SET ZAIRYO_MEI = '細骨材①砕砂' WHERE BIN_NO = 6");
        var kekka = TanniryoCalc.Sakusei("901-02");
        using var print = new TanniryoPrint(new[] { kekka }, Settei.KaishaMei, true);
        var layout = TanniryoLayout.KeisanA4(TanniryoPrint.GetInjiGyo(kekka, true), kekka.Retsu);

        using Bitmap bmp = DrawToBitmap(print, kekka, 1);
        SavePng(bmp, "tanniryo-901-02-nagai-zairyomei.png");

        // 列の境目（左右に 1.5）の、見出しの行（上下の実線を除く）に何も描かれていない
        var sakai = layout.RetsuX.Append(layout.RetsuX[^1] + layout.RetsuHaba);
        foreach (float x in sakai)
        {
            var r = RectangleF.FromLTRB(x - 1.5f, layout.MidashiRect.Top + 2f, x + 1.5f, layout.MidashiRect.Bottom - 2f);
            Assert.True(CountKuroi(bmp, r) == 0, "x = " + x);
        }
        // 15列とも見出しが書かれている（縮めすぎや行の高さ不足で消えていない）
        for (int i = 0; i < layout.RetsuX.Count; i++)
        {
            var seru = RectangleF.FromLTRB(layout.RetsuX[i] + 2f, layout.MidashiRect.Top + 2f,
                layout.RetsuX[i] + layout.RetsuHaba - 2f, layout.MidashiRect.Bottom - 2f);
            Assert.True(CountKuroi(bmp, seru) > 0, kekka.Retsu[i].Midashi + " の見出しがない");
        }
        // 表の文字は標準の大きさのまま
        Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE, layout.HonbunFontSize);
    }

    [Fact]
    public void 不合格のある出荷は合否の判定の行に不合格が出る()
    {
        var kekka = TanniryoCalc.Sakusei("902-01");

        var hantei = TanniryoPrint.GetInjiGyo(kekka, true).Single(g => g.Shubetsu == TanniryoGyoShubetsu.Hantei);

        Assert.True(kekka.HasFugokaku);
        // 水の列（配合表の順で 3 列目）
        Assert.Equal("不合格", hantei.Atai[TestData.RETSU_MIZU]);
    }

    [Fact]
    public void 基準を印字しないときは合否判定基準の行を除く()
    {
        var kekka = TanniryoCalc.Sakusei("901-02");

        var ari = TanniryoPrint.GetInjiGyo(kekka, true);
        var nashi = TanniryoPrint.GetInjiGyo(kekka, false);

        Assert.Contains(ari, g => g.Shubetsu == TanniryoGyoShubetsu.HanteiKijun);
        Assert.DoesNotContain(nashi, g => g.Shubetsu == TanniryoGyoShubetsu.HanteiKijun);
        Assert.Equal(ari.Count - 1, nashi.Count);
    }

    [Fact]
    public void プレビューでは出荷ごとに1ページ出荷No順に作られる()
    {
        if (!HasPrinter())
        {
            // 使えるプリンターがない環境ではプレビューを作れないので確かめない
            return;
        }
        var shukkaNoList = TanniryoCalc.GetShukkaNoList("2000-01-01", "2099-12-31", null, null);
        var kekkaList = shukkaNoList.Select(TanniryoCalc.Sakusei).ToList();
        using var print = new TanniryoPrint(kekkaList, Settei.KaishaMei, true);
        var controller = new PreviewPrintController();
        print.Document.PrintController = controller;

        print.Document.Print();
        PreviewPageInfo[] pages = controller.GetPreviewPageInfo();

        Assert.Equal(shukkaNoList.Count, pages.Length);
        Assert.All(pages, p => Assert.True(p.PhysicalSize.Width > p.PhysicalSize.Height, "A4 横"));
        for (int i = 0; i < pages.Length; i++)
        {
            using Bitmap bmp = MetafileToBitmap(pages[i]);
            SavePng(bmp, "preview-" + (i + 1) + "-" + shukkaNoList[i] + ".png");
            pages[i].Image.Dispose();
        }
    }

    [Fact]
    public void 二回プレビューしても一ページ目から作り直す()
    {
        if (!HasPrinter())
        {
            return;
        }
        var kekkaList = new[] { TanniryoCalc.Sakusei("901-02"), TanniryoCalc.Sakusei("902-01") };
        using var print = new TanniryoPrint(kekkaList, Settei.KaishaMei, true);

        int Preview()
        {
            var controller = new PreviewPrintController();
            print.Document.PrintController = controller;
            print.Document.Print();
            var pages = controller.GetPreviewPageInfo();
            foreach (var p in pages)
            {
                p.Image.Dispose();
            }
            return pages.Length;
        }

        Assert.Equal(2, Preview());
        Assert.Equal(2, Preview());
    }

    // ============================================================
    // 補助
    // ============================================================

    /// <summary>既定のプリンターが使えるなら true（PreviewPrintController はプリンターの情報を使う）</summary>
    private static bool HasPrinter()
    {
        return PrinterSettings.InstalledPrinters.Count > 0 && new PrinterSettings().IsValid;
    }

    /// <summary>A4 横の Bitmap（150dpi）に1ページ描く</summary>
    private static Bitmap DrawToBitmap(TanniryoPrint print, TanniryoKekka kekka, int pageNo)
    {
        int w = (int)(TanniryoLayout.A4_YOKO_HABA / 100f * DPI);
        int h = (int)(TanniryoLayout.A4_YOKO_TAKASA / 100f * DPI);
        var bmp = new Bitmap(w, h);
        bmp.SetResolution(DPI, DPI);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // PrintDocument と同じ 1/100 インチの単位にする
        g.PageUnit = GraphicsUnit.Inch;
        g.PageScale = 0.01f;
        print.DrawPage(g, new RectangleF(0f, 0f, TanniryoLayout.A4_YOKO_HABA, TanniryoLayout.A4_YOKO_TAKASA), kekka, pageNo);
        return bmp;
    }

    /// <summary>プレビューのページ（メタファイル）を Bitmap にする</summary>
    private static Bitmap MetafileToBitmap(PreviewPageInfo page)
    {
        int w = (int)(page.PhysicalSize.Width / 100f * DPI);
        int h = (int)(page.PhysicalSize.Height / 100f * DPI);
        var bmp = new Bitmap(w, h);
        bmp.SetResolution(DPI, DPI);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        g.DrawImage(page.Image, 0, 0, w, h);
        return bmp;
    }

    /// <summary>紙面の範囲 r（1/100 インチ）の中の黒い点の数（1 点ずつ数える）</summary>
    private static int CountKuroi(Bitmap bmp, RectangleF r)
    {
        float scale = DPI / 100f;
        int x0 = Math.Max(0, (int)Math.Floor(r.Left * scale));
        int x1 = Math.Min(bmp.Width - 1, (int)Math.Ceiling(r.Right * scale));
        int y0 = Math.Max(0, (int)Math.Floor(r.Top * scale));
        int y1 = Math.Min(bmp.Height - 1, (int)Math.Ceiling(r.Bottom * scale));
        int count = 0;
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                if (bmp.GetPixel(x, y).GetBrightness() < 0.5f)
                {
                    count++;
                }
            }
        }
        return count;
    }

    private static int CountKuroi(Bitmap bmp)
    {
        int count = 0;
        for (int y = 0; y < bmp.Height; y += 2)
        {
            for (int x = 0; x < bmp.Width; x += 2)
            {
                if (bmp.GetPixel(x, y).GetBrightness() < 0.5f)
                {
                    count++;
                }
            }
        }
        return count;
    }

    /// <summary>環境変数 TANNIRYO_PNG_DIR があれば、そこに PNG で保存する</summary>
    private static void SavePng(Bitmap bmp, string fileName)
    {
        string? dir = Environment.GetEnvironmentVariable("TANNIRYO_PNG_DIR");
        if (string.IsNullOrWhiteSpace(dir))
        {
            return;
        }
        Directory.CreateDirectory(dir);
        bmp.Save(Path.Combine(dir, fileName), ImageFormat.Png);
    }
}
