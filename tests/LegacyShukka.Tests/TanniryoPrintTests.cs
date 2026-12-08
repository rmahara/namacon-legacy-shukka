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
    [InlineData("2026-12-01", "001-01-01", true)]
    [InlineData("2026-12-02", "002-01-01", true)]
    [InlineData("2026-12-02", "002-01-01", false)]
    public void 一ページをBitmapに描ける(string shukkaBi, string denpyoNo, bool isKijunInji)
    {
        var kekka = TanniryoCalc.Sakusei(TestData.Dk(shukkaBi, denpyoNo));
        using var print = new TanniryoPrint(new[] { kekka }, Settei.KaishaMei, isKijunInji);

        using Bitmap bmp = DrawToBitmap(print, kekka, 1);

        // 紙面に何か描かれている（黒い点がある）
        Assert.True(CountKuroi(bmp) > 1000);
        SavePng(bmp, "tanniryo-" + shukkaBi + "_" + denpyoNo + (isKijunInji ? "" : "-kijun-nashi") + ".png");
    }

    [Fact]
    public void 表の下には計算式の説明だけを描きフッターの枠や補足の文字は描かない()
    {
        // 利用者の要望でフッター（出力順と補足の枠）を廃止した。表の下には行の記号の計算式の説明を出す
        var kekka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-01-01"));
        using var print = new TanniryoPrint(new[] { kekka }, Settei.KaishaMei, true);
        var layout = TanniryoLayout.KeisanA4(TanniryoPrint.GetInjiGyo(kekka, true), kekka.HyojiRetsu, TanniryoCalc.KEISAN_SHIKI.Count);

        using Bitmap bmp = DrawToBitmap(print, kekka, 1);

        Assert.True(CountKuroi(bmp, layout.ShikiRect) > 200);
        // 表の下端と説明の間、説明の下（紙の下端まで）は何も描かれていない
        var aida = RectangleF.FromLTRB(0f, layout.HyoBottom[0] + 3f, TanniryoLayout.A4_TATE_HABA, layout.ShikiRect.Top - 1f);
        var shita = RectangleF.FromLTRB(0f, layout.ShikiRect.Bottom + 3f, TanniryoLayout.A4_TATE_HABA, TanniryoLayout.A4_TATE_TAKASA);
        Assert.Equal(0, CountKuroi(bmp, aida));
        Assert.Equal(0, CountKuroi(bmp, shita));
    }

    [Fact]
    public void 長い材料名でも列見出しが隣の列にはみ出さない()
    {
        // 列見出しは配合表の列の名前とビン記号で、材料名は使わない
        // 材料名の上限（全角 20 文字）と、レビューで見つかった長さ（全角 9 文字）
        DbAccess.Execute("UPDATE M_BIN SET ZAIRYO_MEI = '高性能ＡＥ減水剤標準形Ｉ種遅延形第一工場' WHERE BIN_NO IN (1, 5, 8)");
        DbAccess.Execute("UPDATE M_BIN SET ZAIRYO_MEI = '高性能AE減水剤①' WHERE BIN_NO = 11");
        DbAccess.Execute("UPDATE M_BIN SET ZAIRYO_MEI = '細骨材①砕砂' WHERE BIN_NO = 6");
        var kekka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-01-01"));
        using var print = new TanniryoPrint(new[] { kekka }, Settei.KaishaMei, true);
        var layout = TanniryoLayout.KeisanA4(TanniryoPrint.GetInjiGyo(kekka, true), kekka.HyojiRetsu);

        using Bitmap bmp = DrawToBitmap(print, kekka, 1);
        SavePng(bmp, "tanniryo-2026-12-01_001-01-01-nagai-zairyomei.png");

        // 列の境目の罫線のすぐ内側（罫線を除く）の、見出しの行に何も描かれていない
        // 最初の列の左はバッチの欄なので、2本目の境目から見る
        var sakai = layout.RetsuX.Skip(1).Append(layout.HyoRight);
        foreach (float x in sakai)
        {
            var hidari = RectangleF.FromLTRB(x - 2.5f, layout.MidashiRect.Top + 2f, x - 1.3f, layout.MidashiRect.Bottom - 2f);
            var migi = RectangleF.FromLTRB(x + 1.3f, layout.MidashiRect.Top + 2f, x + 2.5f, layout.MidashiRect.Bottom - 2f);
            Assert.True(CountKuroi(bmp, hidari) == 0, "x = " + x);
            Assert.True(x >= layout.HyoRight || CountKuroi(bmp, migi) == 0, "x = " + x);
        }
        // 全部の列で見出し（名前とビン記号）が書かれている（縮めすぎや行の高さ不足で消えていない）
        for (int i = 0; i < layout.RetsuX.Count; i++)
        {
            for (int dan = 0; dan < 2; dan++)
            {
                RectangleF seru = layout.GetRetsuMidashiSeru(i, dan);
                Assert.True(CountKuroi(bmp, seru) > 0, kekka.HyojiRetsu[i].Midashi + " の見出しがない（" + dan + "段目）");
            }
        }
        // 表の文字は標準の大きさのまま
        Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE, layout.HonbunFontSize);
    }

    /// <summary>計量値の桁（KEIRYO_KETA）で出す行（配合値、丸めの行、設定値、計量値、逆算した配合値）</summary>
    private static readonly TanniryoGyoShubetsu[] TANNI_GYO =
    {
        TanniryoGyoShubetsu.HaigoKeikakuChi, TanniryoGyoShubetsu.ShukkaShijiChi, TanniryoGyoShubetsu.Marume,
        TanniryoGyoShubetsu.SetteiChi, TanniryoGyoShubetsu.KeiryoChi,
        TanniryoGyoShubetsu.GyakuMarume, TanniryoGyoShubetsu.GyakuMarume2, TanniryoGyoShubetsu.GyakusanHaigoChi,
    };

    /// <summary>計量値の桁より1桁多く出す単位量の行（設定値単位量、〔A〕〔B〕）</summary>
    private static readonly TanniryoGyoShubetsu[] TANNI_TSUIKA_GYO =
    {
        TanniryoGyoShubetsu.SetteiTanni, TanniryoGyoShubetsu.TanniA, TanniryoGyoShubetsu.TanniB,
    };

    [Fact]
    public void 全部のサンプルの伝票で丸めの行は計量値の桁になり1ページに標準の文字の大きさで入る()
    {
        // 丸めの行・逆算した配合値はビンの計量値の小数桁（水 1、混和剤 2、ほか 0）、〔A〕〔B〕・設定値単位量はそれより1桁多い。
        // サンプルの伝票（1〜2バッチ）は A4 縦の1ページに標準の文字の大きさで入り、値は列の幅に入る（右寄せで描く）
        foreach (DenpyoKey key in TanniryoCalc.GetDenpyoList("2000-01-01", "2099-12-31", null, null))
        {
            var kekka = TanniryoCalc.Sakusei(key);
            string no = key.ShukkaBi + " " + key.Bangou;
            var gyo = TanniryoPrint.GetInjiGyo(kekka, true);
            var layout = TanniryoLayout.KeisanA4(gyo, kekka.HyojiRetsu, TanniryoCalc.KEISAN_SHIKI.Count);
            float haba = layout.RetsuHaba - TanniryoLayout.SERU_YOHAKU * 2;

            Assert.Equal(1, layout.PageSu);
            Assert.Equal(TanniryoLayout.HONBUN_FONT_SIZE, layout.HonbunFontSize);
            Assert.All(gyo.SelectMany(g => g.Atai), s => Assert.True(TanniryoLayout.SuiteiHaba(s, layout.HonbunFontSize) <= haba, no + " " + s));
            foreach (var g in gyo.Where(g => TANNI_GYO.Contains(g.Shubetsu) || TANNI_TSUIKA_GYO.Contains(g.Shubetsu)))
            {
                int tsuika = TANNI_TSUIKA_GYO.Contains(g.Shubetsu) ? 1 : 0;
                for (int i = 0; i < g.Atai.Count; i++)
                {
                    if (g.Atai[i] is not string s)
                    {
                        continue;
                    }
                    int shosu = s.Contains('.') ? s.Length - s.IndexOf('.') - 1 : 0;
                    Assert.True(kekka.HyojiRetsu[i].KeiryoKeta + tsuika == shosu, no + " " + g.Daimidashi + " " + kekka.HyojiRetsu[i].Midashi + " " + s);
                }
            }
        }
    }

    [Fact]
    public void 不合格のある出荷は合否の判定の行に不合格が出る()
    {
        var kekka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-02", "002-01-01"));

        var hantei = TanniryoPrint.GetInjiGyo(kekka, true).Single(g => g.Shubetsu == TanniryoGyoShubetsu.Hantei);

        Assert.Contains(kekka.Gohi, g => g == false);
        // 水の列
        int mizu = kekka.HyojiRetsu.ToList().FindIndex(r => r.BinNo == TestData.BIN_MIZU);
        Assert.Equal("不合格", hantei.Atai[mizu]);
    }

    [Fact]
    public void 行が1ページに入らない伝票は2ページ以上に分けて描く()
    {
        var kekka = TanniryoCalc.Keisan(TanniryoLayoutTests.MakeBatch(10));
        using var print = new TanniryoPrint(new[] { kekka, TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-01-01")) }, Settei.KaishaMei, true);
        var layout = TanniryoLayout.KeisanA4(TanniryoPrint.GetInjiGyo(kekka, true), kekka.HyojiRetsu, TanniryoCalc.KEISAN_SHIKI.Count);

        Assert.True(layout.PageSu >= 2);
        Assert.Equal(layout.PageSu + 1, print.PageSu);
        for (int p = 0; p < layout.PageSu; p++)
        {
            using Bitmap bmp = DrawToBitmap(print, kekka, p + 1, p);
            Assert.True(CountKuroi(bmp) > 1000);
            SavePng(bmp, "tanniryo-10batch-" + (p + 1) + ".png");
        }
    }

    [Fact]
    public void 基準を印字しないときは合否判定基準の行を除く()
    {
        var kekka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-01-01"));

        var ari = TanniryoPrint.GetInjiGyo(kekka, true);
        var nashi = TanniryoPrint.GetInjiGyo(kekka, false);

        Assert.Contains(ari, g => g.Shubetsu == TanniryoGyoShubetsu.HanteiKijun);
        Assert.DoesNotContain(nashi, g => g.Shubetsu == TanniryoGyoShubetsu.HanteiKijun);
        Assert.Equal(ari.Count - 1, nashi.Count);
    }

    [Fact]
    public void プレビューでは伝票ごとに1ページ出荷日と出荷No枝番伝票Noの順にA4縦で作られる()
    {
        if (!HasPrinter())
        {
            // 使えるプリンターがない環境ではプレビューを作れないので確かめない
            return;
        }
        var denpyoList = TanniryoCalc.GetDenpyoList("2000-01-01", "2099-12-31", null, null);
        var kekkaList = denpyoList.Select(TanniryoCalc.Sakusei).ToList();
        using var print = new TanniryoPrint(kekkaList, Settei.KaishaMei, true);
        var controller = new PreviewPrintController();
        print.Document.PrintController = controller;

        print.Document.Print();
        PreviewPageInfo[] pages = controller.GetPreviewPageInfo();

        Assert.Equal(denpyoList.Count, pages.Length);
        Assert.All(pages, p => Assert.True(p.PhysicalSize.Width < p.PhysicalSize.Height, "A4 縦"));
        for (int i = 0; i < pages.Length; i++)
        {
            using Bitmap bmp = MetafileToBitmap(pages[i]);
            SavePng(bmp, "preview-" + (i + 1) + "-" + denpyoList[i].ShukkaBi + "_" + denpyoList[i].Bangou + ".png");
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
        var kekkaList = new[] { TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-01-01")), TanniryoCalc.Sakusei(TestData.Dk("2026-12-02", "002-01-01")) };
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

    /// <summary>A4 縦の Bitmap（150dpi）に1ページ描く（kekkaPage はその伝票の中の何ページ目か。0 始まり）</summary>
    private static Bitmap DrawToBitmap(TanniryoPrint print, TanniryoKekka kekka, int pageNo, int kekkaPage = 0)
    {
        int w = (int)(TanniryoLayout.A4_TATE_HABA / 100f * DPI);
        int h = (int)(TanniryoLayout.A4_TATE_TAKASA / 100f * DPI);
        var bmp = new Bitmap(w, h);
        bmp.SetResolution(DPI, DPI);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // PrintDocument と同じ 1/100 インチの単位にする
        g.PageUnit = GraphicsUnit.Inch;
        g.PageScale = 0.01f;
        print.DrawPage(g, new RectangleF(0f, 0f, TanniryoLayout.A4_TATE_HABA, TanniryoLayout.A4_TATE_TAKASA), kekka, pageNo, kekkaPage);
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
