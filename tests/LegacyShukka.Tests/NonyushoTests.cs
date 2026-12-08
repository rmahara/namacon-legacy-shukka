using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using LegacyShukka.Common;
using LegacyShukka.Report;
using LegacyShukka.Shukka;

using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 納入書のデータの組み立て（DB から読む。設計書 7-2）
/// </summary>
[Collection("DB")]
public sealed class NonyushoDataTests : GamenTestBase
{
    [Fact]
    public void 宛先は施工者名に殿を付ける()
    {
        var data = NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01"));

        Assert.Equal("架空開発株式会社 殿", data.Atesaki);
    }

    [Fact]
    public void 伝票と設定の値を印字する文字列にする()
    {
        var data = NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01"));

        // No. は伝票No（その予定の累計台数の数字）
        Assert.Equal("1", data.DenpyoNo);
        Assert.Equal("2", NonyushoData.Sakusei(Dk("2026-12-01", "001-02-02")).DenpyoNo);
        Assert.Equal("2026年12月1日", data.NonyuBi);
        Assert.Equal("架空生コンクリート株式会社", data.KaishaMei);
        Assert.Equal("架空工場", data.KojoMei);
        Assert.Equal("架空中央倉庫新築工事", data.NonyuBasho);
        Assert.Equal("318", data.ShaBan);
        Assert.Equal("08:20", data.HatsuJikoku);
        Assert.Equal("", data.ChakuJikoku);
        Assert.Equal("3.75", data.NonyuYoseki);
        Assert.Equal("", data.SludgeKokeibunRitsu);
    }

    [Fact]
    public void 呼び方は種類の記号と強度とスランプと寸法とセメントの記号に分ける()
    {
        var data = NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01"));

        Assert.Equal("普通", data.YobikataKigo);
        Assert.Equal("21", data.YobiKyodo);
        Assert.Equal("15", data.Slump);
        Assert.Equal("20", data.SaidaiSunpo);
        Assert.Equal("N", data.CementKigo);
    }

    [Fact]
    public void 備考は配合の種別と配合の備考()
    {
        DbAccess.Execute("UPDATE M_HAIGO SET BIKO = '夏期配合' WHERE HAIGO_NO = 'A04163'");

        var data = NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01"));

        Assert.Equal(new[] { "配合の種別: 標準配合", "夏期配合" }, data.Biko);
    }

    [Theory]
    [InlineData("2026-12-01", "001-01-02", "7.25")]
    [InlineData("2026-12-01", "001-02-01", "4.00")]
    [InlineData("2026-12-02", "003-01-01", "2.00")]
    public void 累計は同じ予定の伝票をこの伝票まで足す(string shukkaBi, string denpyoNo, string kitai)
    {
        // 12/01 の 001-01（A04163）と 001-02（A02418）は同じ契約だが配合が違う予定なので足さない。
        // 12/02 の 002-01（K002）と 003-01（K003）は契約が違うので足さない
        Assert.Equal(kitai, NonyushoData.Sakusei(Dk(shukkaBi, denpyoNo)).Ruikei);
    }

    [Fact]
    public void 累計は別の日の同じ出荷No枝番の予定を足さない()
    {
        DbAccess.Execute(
            "INSERT INTO T_JISSEKI (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, KEIYAKU_CD, HAIGO_NO, SHA_BAN, SEIZO_RYO, HATSU_JIKOKU) " +
            "VALUES ('2026-11-30', 1, 1, 1, 'K001', 'A04163', '101', '5.00', '07:00')");

        Assert.Equal("3.75", NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")).Ruikei);
    }

    [Fact]
    public void 配合表は配合計画値を材料区分の列に出す()
    {
        var data = NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01"));

        Assert.Equal(13, data.HaigoRetsu.Count);
        Assert.Equal(
            new[] { "セメント", "混和材①", "混和材②", "水", "細骨材①", "細骨材②", "細骨材③", "粗骨材①", "粗骨材②", "粗骨材③", "混和剤①", "混和剤②", "混和剤③" },
            data.HaigoRetsu.Select(r => r.Midashi));
        Assert.Equal(
            new[] { "302", "", "", "172.0", "337", "295", "211", "541", "443", "", "3.02", "1.51", "" },
            data.HaigoRetsu.Select(r => r.Atai));
    }

    [Fact]
    public void 水セメント比と水結合材比は配合計画値から出す()
    {
        // A04163: 水 172 ÷ セメント 302 × 100 = 56.95… → 57.0。混和材がないので水結合材比は空欄
        var a = NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01"));
        // B02418: 水 175 ÷ セメント 380 × 100 = 46.05… → 46.1。水 175 ÷（380 ＋ 混和材 30）× 100 = 42.68… → 42.7
        var b = NonyushoData.Sakusei(Dk("2026-12-02", "003-01-01"));

        Assert.Equal("57.0", a.MizuCementHi);
        Assert.Equal("", a.MizuKetsugozaiHi);
        Assert.Equal("46.1", b.MizuCementHi);
        Assert.Equal("42.7", b.MizuKetsugozaiHi);
        Assert.Equal("30", b.HaigoRetsu[1].Atai);
    }

    [Fact]
    public void 出荷Noがなければ例外()
    {
        Assert.Throws<InvalidOperationException>(() => NonyushoData.Sakusei(Dk("2026-12-01", "999-99-99")));
    }
}

/// <summary>
/// 納入書の計算（DB を使わない）
/// </summary>
public sealed class NonyushoKeisanTests
{
    private static NonyushoNyuryoku Nyuryoku(IReadOnlyList<BinJoho>? bins = null, params HaigoTanniJoho[] tanni) => new(
        DenpyoNo: "1",
        ShukkaBi: "2026-12-01",
        SekoshaMei: "テスト施工",
        GenbaMei: "テスト現場",
        ShaBan: "100",
        HatsuJikoku: "08:00",
        SeizoRyo: 3.75m,
        Ruikei: 3.75m,
        Yobikata: "普通 21-15-20 N",
        YobiKyodo: 21,
        Slump: 15,
        SaidaiSunpo: 20,
        SaikotsuzaiRitsu: null,
        HaigoBiko: "",
        Bins: bins ?? TestData.HyojunBins(),
        HaigoTanni: tanni,
        KaishaMei: "会社",
        KojoMei: "工場");

    [Theory]
    [InlineData("52.25", "100", "52.3")]
    [InlineData("52.24", "100", "52.2")]
    [InlineData("172", "302", "57.0")]
    public void 水セメント比は小数1桁に四捨五入する(string mizu, string cement, string kitai)
    {
        decimal? hi = NonyushoData.KeisanMizuCementHi(decimal.Parse(mizu), decimal.Parse(cement));

        Assert.Equal(kitai, TanniryoCalc.FormatSuchi(hi, 1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    public void セメントが0か空欄なら水セメント比は空欄(string? cement)
    {
        Assert.Null(NonyushoData.KeisanMizuCementHi(172m, cement == null ? null : decimal.Parse(cement)));
    }

    [Fact]
    public void 水が空欄なら水セメント比も水結合材比も空欄()
    {
        Assert.Null(NonyushoData.KeisanMizuCementHi(null, 302m));
        Assert.Null(NonyushoData.KeisanMizuKetsugozaiHi(null, 302m, new decimal?[] { 30m }));
    }

    [Fact]
    public void 水結合材比はセメントと混和材の合計で割り混和材がなければ空欄()
    {
        // 175 ÷（380 ＋ 20 ＋ 10）× 100 = 42.68… → 42.7（混和材が2つあれば両方足す）
        Assert.Equal(42.7m, NonyushoData.KeisanMizuKetsugozaiHi(175m, 380m, new decimal?[] { 20m, 10m }));
        Assert.Null(NonyushoData.KeisanMizuKetsugozaiHi(175m, 380m, Array.Empty<decimal?>()));
        Assert.Null(NonyushoData.KeisanMizuKetsugozaiHi(175m, 380m, new decimal?[] { null, null }));
        Assert.Null(NonyushoData.KeisanMizuKetsugozaiHi(175m, 380m, new decimal?[] { 0m }));
    }

    [Fact]
    public void 水結合材比は小数1桁に四捨五入する()
    {
        // 52.25 ÷（90 ＋ 10）× 100 = 52.25 → 52.3（銀行丸めなら 52.2）
        Assert.Equal(52.3m, NonyushoData.KeisanMizuKetsugozaiHi(52.25m, 90m, new decimal?[] { 10m }));
    }

    [Fact]
    public void 累計は発時刻順_同じ時刻は伝票No順にこの伝票まで足す()
    {
        // 伝票No 3 は番号は大きいが発時刻が一番早い。1 と 2 は同じ時刻。同じ時刻の 12 と 4 は数字で比べて 4 が先
        var gyo = new[]
        {
            new NonyushoRuikeiGyo(3, "08:00", 1.00m),
            new NonyushoRuikeiGyo(2, "08:30", 2.00m),
            new NonyushoRuikeiGyo(1, "08:30", 4.00m),
            new NonyushoRuikeiGyo(12, "10:00", 16.00m),
            new NonyushoRuikeiGyo(4, "10:00", 8.00m),
        };

        Assert.Equal(1.00m, NonyushoData.KeisanRuikei(gyo, 3));
        Assert.Equal(5.00m, NonyushoData.KeisanRuikei(gyo, 1));
        Assert.Equal(7.00m, NonyushoData.KeisanRuikei(gyo, 2));
        Assert.Equal(15.00m, NonyushoData.KeisanRuikei(gyo, 4));
        Assert.Equal(31.00m, NonyushoData.KeisanRuikei(gyo, 12));
        Assert.Null(NonyushoData.KeisanRuikei(gyo, 5));
    }

    [Fact]
    public void 配合表の列と見出しは材料区分と区分の中のビン番号順で決めビンの材料名は見出しに使わない()
    {
        // ビン番号の並びが配合表の順と違うビン（細骨材はビン 21 と 20、混和材は 31 と 30、混和剤は 40 と 41）
        var bins = new List<BinJoho>
        {
            new(10, 1, "セメント", 0, true),
            new(31, 2, "混和材B", 0, true),
            new(30, 2, "混和材A", 0, true),
            new(11, 3, "水", 0, true),
            new(21, 4, "細骨材Y", 0, true),
            new(20, 4, "細骨材X", 0, true),
            new(5, 5, "粗骨材", 0, true),
            new(41, 6, "混和剤B", 3, true),
            new(40, 6, "混和剤A", 3, true),
        };
        var data = NonyushoData.Kumitate(Nyuryoku(bins,
            new HaigoTanniJoho(10, 300m), new HaigoTanniJoho(30, 20m), new HaigoTanniJoho(31, 10m),
            new HaigoTanniJoho(11, 170m), new HaigoTanniJoho(20, 400m), new HaigoTanniJoho(21, 380m),
            new HaigoTanniJoho(5, 900m), new HaigoTanniJoho(40, 3m), new HaigoTanniJoho(41, 2.5m)));

        Assert.Equal(13, data.HaigoRetsu.Count);
        Assert.Equal(("セメント", "300"), (data.HaigoRetsu[0].Midashi, data.HaigoRetsu[0].Atai));
        Assert.Equal(("混和材①", "20"), (data.HaigoRetsu[1].Midashi, data.HaigoRetsu[1].Atai));
        Assert.Equal(("混和材②", "10"), (data.HaigoRetsu[2].Midashi, data.HaigoRetsu[2].Atai));
        Assert.Equal(("水", "170"), (data.HaigoRetsu[3].Midashi, data.HaigoRetsu[3].Atai));
        Assert.Equal(("細骨材①", "400"), (data.HaigoRetsu[4].Midashi, data.HaigoRetsu[4].Atai));
        Assert.Equal(("細骨材②", "380"), (data.HaigoRetsu[5].Midashi, data.HaigoRetsu[5].Atai));
        Assert.Equal(("粗骨材①", "900"), (data.HaigoRetsu[7].Midashi, data.HaigoRetsu[7].Atai));
        Assert.Equal(("混和剤①", "3.000"), (data.HaigoRetsu[10].Midashi, data.HaigoRetsu[10].Atai));
        Assert.Equal(("混和剤②", "2.500"), (data.HaigoRetsu[11].Midashi, data.HaigoRetsu[11].Atai));
        // ビンのない列も見出しは同じ決まりの名前にして値は空欄
        Assert.Equal(("細骨材③", ""), (data.HaigoRetsu[6].Midashi, data.HaigoRetsu[6].Atai));
        // 水結合材比は混和材を両方足す: 170 ÷（300 ＋ 20 ＋ 10）× 100 = 51.51… → 51.5
        Assert.Equal("51.5", data.MizuKetsugozaiHi);
    }

    [Fact]
    public void 使用を外したビンの配合計画値は出さない()
    {
        var data = NonyushoData.Kumitate(Nyuryoku(TestData.HyojunBins(TestData.BIN_SAI3),
            new HaigoTanniJoho(TestData.BIN_CEMENT, 302m), new HaigoTanniJoho(TestData.BIN_SAI3, 211m)));

        Assert.Equal("302", data.HaigoRetsu[0].Atai);
        Assert.Equal("", data.HaigoRetsu[6].Atai);
    }

    [Fact]
    public void 細骨材率が空欄なら空欄で値があれば小数1桁()
    {
        Assert.Equal("", NonyushoData.Kumitate(Nyuryoku()).SaikotsuzaiRitsu);
        Assert.Equal("44.5", NonyushoData.Kumitate(Nyuryoku() with { SaikotsuzaiRitsu = 44.5m }).SaikotsuzaiRitsu);
    }

    [Theory]
    [InlineData("普通 21-15-20 N", "普通", "N")]
    [InlineData("早強 24-12-20 H", "早強", "H")]
    [InlineData("普通", "普通", "")]
    [InlineData("", "", "")]
    public void 呼び方の最初の語を種類の記号_3語以上なら最後の語をセメントの記号にする(string yobikata, string shurui, string cement)
    {
        var data = NonyushoData.Kumitate(Nyuryoku() with { Yobikata = yobikata });

        Assert.Equal(shurui, data.YobikataKigo);
        Assert.Equal(cement, data.CementKigo);
    }
}

/// <summary>
/// 納入書の紙面のレイアウトと描画、PDF 出力
/// 環境変数 TANNIRYO_PNG_DIR があれば紙面を PNG に、NONYUSHO_PDF_DIR があればそこに PDF を書き出す（目で確かめる用）
/// </summary>
[Collection("DB")]
public sealed class NonyushoPrintTests : GamenTestBase
{
    /// <summary>PNG の解像度（dpi）</summary>
    private const float DPI = 150f;

    private static readonly RectangleF A5_YOKO = new(0f, 0f, NonyushoLayout.A5_YOKO_HABA, NonyushoLayout.A5_YOKO_TAKASA);

    [Fact]
    public void 紙はA5横()
    {
        Assert.True(NonyushoLayout.A5_YOKO_HABA > NonyushoLayout.A5_YOKO_TAKASA);
        // A5 は 210mm × 148mm（1/100 インチ）
        Assert.Equal(827f, NonyushoLayout.A5_YOKO_HABA, 0f);
        Assert.Equal(583f, NonyushoLayout.A5_YOKO_TAKASA, 0f);
    }

    [Theory]
    [InlineData("2026-12-01", "001-01-01")]
    [InlineData("2026-12-02", "003-01-01")]
    public void 枠と文字がA5横の余白の中に収まり枠が重ならない(string shukkaBi, string denpyoNo)
    {
        var layout = NonyushoLayout.Keisan(A5_YOKO, NonyushoData.Sakusei(Dk(shukkaBi, denpyoNo)));

        Assert.True(A5_YOKO.Contains(layout.Naka));
        Assert.NotEmpty(layout.Seru);
        Assert.All(layout.Seru, s => Assert.True(Hirogeru(layout.Naka, 0.01f).Contains(s.Rect), s.Moji + " " + s.Rect + " が紙面 " + layout.Naka + " からはみ出している"));
        var waku = layout.Seru.Where(s => s.IsWaku).ToList();
        for (int i = 0; i < waku.Count; i++)
        {
            for (int j = i + 1; j < waku.Count; j++)
            {
                Assert.False(Hirogeru(waku[i].Rect, -0.01f).IntersectsWith(Hirogeru(waku[j].Rect, -0.01f)),
                    waku[i].Moji + " " + waku[i].Rect + " と " + waku[j].Moji + " " + waku[j].Rect + " が重なっている");
            }
        }
    }

    [Theory]
    [InlineData("2026-12-01", "001-01-01")]
    [InlineData("2026-12-02", "003-01-01")]
    public void 項目名と値が枠の幅に入る(string shukkaBi, string denpyoNo)
    {
        var layout = NonyushoLayout.Keisan(A5_YOKO, NonyushoData.Sakusei(Dk(shukkaBi, denpyoNo)));

        Assert.All(layout.Seru.Where(s => s.Moji != ""), s =>
        {
            float haba = NonyushoLayout.MojiHabaMitsumori(s.Moji, NonyushoLayout.GetFontSize(s.Shurui));
            Assert.True(haba <= s.Rect.Width - NonyushoLayout.SERU_YOHAKU * 2,
                "「" + s.Moji + "」の幅 " + haba + " が枠 " + s.Rect.Width + " に入らない");
        });
    }

    [Fact]
    public void 必要な項目がすべて紙面にある()
    {
        var data = NonyushoData.Sakusei(Dk("2026-12-01", "001-01-02"));
        var moji = NonyushoLayout.Keisan(A5_YOKO, data).Seru.Select(s => s.Moji).ToList();

        Assert.Contains("レディーミクストコンクリート納入書", moji);
        Assert.Contains("架空開発株式会社 殿", moji);
        // No. は伝票No（その予定の累計台数）の数字だけ。「出荷No-枝番-累計台数」の形では出さない
        Assert.Equal("2", moji[moji.IndexOf("No.") + 1]);
        Assert.DoesNotContain("001-01-02", moji);
        Assert.Contains("2026年12月1日", moji);
        Assert.Contains("3.50 m³", moji);
        Assert.Contains("7.25 m³", moji);
        Assert.Contains("57.0", moji);
        Assert.Contains("47.0", moji);
        Assert.Contains("荷受職員認印", moji);
        Assert.Contains("出荷係", moji);
        Assert.Contains("配合の種別: 標準配合", moji);
    }

    [Theory]
    [InlineData("2026-12-01", "001-01-01")]
    [InlineData("2026-12-01", "001-01-02")]
    public void 一ページをBitmapに描ける(string shukkaBi, string denpyoNo)
    {
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk(shukkaBi, denpyoNo)));
        int w = (int)(NonyushoLayout.A5_YOKO_HABA / 100f * DPI);
        int h = (int)(NonyushoLayout.A5_YOKO_TAKASA / 100f * DPI);
        using var bmp = new Bitmap(w, h);
        bmp.SetResolution(DPI, DPI);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PageUnit = GraphicsUnit.Inch;
            g.PageScale = 0.01f;
            print.DrawPage(g, A5_YOKO);
        }

        Assert.True(CountKuroi(bmp) > 1000);
        SavePng(bmp, "nonyusho-" + shukkaBi + "-" + denpyoNo + ".png");
    }

    [Fact]
    public void MicrosoftPrintToPDFがないPCではPDFを作らずメッセージを返す()
    {
        string path = Path.Combine(Path.GetTempPath(), "nonyusho_test_" + Guid.NewGuid().ToString("N") + ".pdf");
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));

        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path, new[] { "ほかのプリンター" });

        Assert.False(kekka.IsSeiko);
        Assert.Contains("Microsoft Print to PDF", kekka.Message);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void 保存先が空ならPDFを作らずメッセージを返す()
    {
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));

        NonyushoPdfKekka kekka = print.ShutsuryokuPdf("", new[] { NonyushoPrint.PDF_PRINTER });

        Assert.False(kekka.IsSeiko);
        Assert.NotEqual("", kekka.Message);
    }

    [Fact]
    public void PDFの初期ファイル名は納入書_出荷日_出荷No枝番_伝票No()
    {
        Assert.Equal("納入書_2026-12-01_001-01_1.pdf", NonyushoPrint.GetPdfFileMei(Dk("2026-12-01", "001-01-01")));
        Assert.Equal("納入書_2026-12-01_001-02_3.pdf", NonyushoPrint.GetPdfFileMei(Dk("2026-12-01", "001-02-03")));
    }

    [Theory]
    [InlineData(@"C:\work\納入書_2026-12-01_001-01-01.pdf", true)]
    [InlineData(@"C:\work\X.PDF", true)]
    [InlineData(@"C:\work\x.Pdf", true)]
    [InlineData(@"C:\work\x.bat", false)]
    [InlineData(@"C:\work\shukka.db", false)]
    [InlineData(@"C:\work\x.pdf.bat", false)]
    [InlineData(@"C:\work\x", false)]
    [InlineData(@"C:\work\x.pdf ", false)]
    [InlineData(@"C:\work\x.bat:y.pdf", false)]
    [InlineData("", false)]
    public void PDFの保存先は拡張子がpdfのときだけで大文字小文字は区別しない(string path, bool kitai)
    {
        Assert.Equal(kitai, NonyushoPrint.IsPdfPath(path));
    }

    [Theory]
    [InlineData("x.bat")]
    [InlineData("shukka.db")]
    [InlineData("x.pdf.bat")]
    [InlineData("kakuchoshi_nashi")]
    public void 保存先の拡張子がpdfでなければ既存のファイルを消さず何も出力せずエラー(string fileMei)
    {
        using var folder = new PdfTestFolder();
        string path = folder.GetPath(fileMei);
        File.WriteAllText(path, "moto");
        var yobareta = new List<string>();
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));

        // プリンターがない PC でも、拡張子のエラーを先に返す
        NonyushoPdfKekka nashi = print.ShutsuryokuPdf(path, new[] { "ほかのプリンター" });
        Assert.False(nashi.IsSeiko);
        Assert.Contains(".pdf", nashi.Message);
        // プリンターがある PC でも、印刷を呼ばない
        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path, new[] { NonyushoPrint.PDF_PRINTER },
            p => { yobareta.Add(p); File.WriteAllText(p, "%PDF-dummy"); }, 1000);

        Assert.False(kekka.IsSeiko);
        Assert.Contains(".pdf", kekka.Message);
        Assert.Empty(yobareta);
        Assert.Equal("moto", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(folder.Dir));
    }

    [Theory]
    [InlineData("納入書_2026-12-01_001-01-01.pdf")]
    [InlineData("NONYUSHO.PDF")]
    public void 拡張子がpdfなら大文字でもPDFを書き出せる(string fileMei)
    {
        using var folder = new PdfTestFolder();
        string path = folder.GetPath(fileMei);
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));

        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path, new[] { NonyushoPrint.PDF_PRINTER },
            p => File.WriteAllText(p, "%PDF-atarashii"), 3000);

        Assert.True(kekka.IsSeiko, kekka.Message);
        Assert.Equal("%PDF-atarashii", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(folder.Dir));
    }

    [Fact]
    public void スプーラーが書いている途中のファイルは成功にしない()
    {
        using var folder = new PdfTestFolder();
        string path = folder.GetPath("納入書_2026-12-01_001-01-01.pdf");
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));
        FileStream? kakichu = null;
        try
        {
            // 中身は書いてある（0 バイトより大きい）が、まだ閉じていない
            NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path, new[] { NonyushoPrint.PDF_PRINTER }, p =>
            {
                kakichu = new FileStream(p, FileMode.Create, FileAccess.Write, FileShare.Read);
                kakichu.Write("%PDF-kakichu"u8);
                kakichu.Flush();
            }, 600);

            Assert.False(kekka.IsSeiko);
        }
        finally
        {
            kakichu?.Dispose();
        }
    }

    [Fact]
    public void スプーラーが書き終わって閉じるのを待ってから成功にする()
    {
        using var folder = new PdfTestFolder();
        string path = folder.GetPath("納入書_2026-12-01_001-01-01.pdf");
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));
        Task? tojiru = null;
        bool isTojita = false;

        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path, new[] { NonyushoPrint.PDF_PRINTER }, p =>
        {
            var fs = new FileStream(p, FileMode.Create, FileAccess.Write, FileShare.Read);
            fs.Write("%PDF-kakiowari"u8);
            fs.Flush();
            tojiru = Task.Run(async () =>
            {
                await Task.Delay(500);
                Volatile.Write(ref isTojita, true);
                fs.Dispose();
            });
        }, 10000);
        bool isTojitaModori = Volatile.Read(ref isTojita);
        tojiru?.Wait();

        Assert.True(kekka.IsSeiko, kekka.Message);
        Assert.True(isTojitaModori, "スプーラーがファイルを閉じる前に成功にした");
        Assert.Equal("%PDF-kakiowari", File.ReadAllText(path));
    }

    [Fact]
    public void 上書きは同じフォルダの拡張子pdfの一時ファイルに出してから置き換える()
    {
        using var folder = new PdfTestFolder();
        string path = folder.GetPath("納入書_2026-12-01_001-01-01.pdf");
        File.WriteAllText(path, "furui");
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));
        string uketa = "";
        bool isFuruiAri = false;

        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path, new[] { NonyushoPrint.PDF_PRINTER }, p =>
        {
            uketa = p;
            isFuruiAri = File.Exists(path) && File.ReadAllText(path) == "furui";
            File.WriteAllText(p, "%PDF-atarashii");
        }, 3000);

        Assert.True(kekka.IsSeiko, kekka.Message);
        // 印刷している間は古い PDF が残っている
        Assert.True(isFuruiAri);
        Assert.NotEqual(path, uketa, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(Path.GetDirectoryName(path), Path.GetDirectoryName(uketa));
        Assert.Equal(".pdf", Path.GetExtension(uketa), StringComparer.OrdinalIgnoreCase);
        Assert.Equal("%PDF-atarashii", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(folder.Dir));
    }

    [Fact]
    public void 上書きで印刷に失敗したら古いPDFを残し一時ファイルも残さない()
    {
        using var folder = new PdfTestFolder();
        string path = folder.GetPath("納入書_2026-12-01_001-01-01.pdf");
        File.WriteAllText(path, "furui");
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));

        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path, new[] { NonyushoPrint.PDF_PRINTER }, p =>
        {
            File.WriteAllText(p, "%PDF-tochu");
            throw new System.ComponentModel.Win32Exception("テストの印刷の失敗");
        }, 600);

        Assert.False(kekka.IsSeiko);
        Assert.Equal("furui", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(folder.Dir));
    }

    [Fact]
    public void 上書きでPDFができなかったら古いPDFを残す()
    {
        using var folder = new PdfTestFolder();
        string path = folder.GetPath("納入書_2026-12-01_001-01-01.pdf");
        File.WriteAllText(path, "furui");
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));

        // 印刷から戻っても、ファイルができない
        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path, new[] { NonyushoPrint.PDF_PRINTER }, _ => { }, 600);

        Assert.False(kekka.IsSeiko);
        Assert.Equal("furui", File.ReadAllText(path));
        Assert.Single(Directory.GetFiles(folder.Dir));
    }

    [Fact]
    public void 環境変数で指定したフォルダに実際にPDFを書き出せる()
    {
        // 目で確かめる用。NONYUSHO_PDF_DIR がないときは何もしない（プリンターの有無に左右されないように）
        string? dir = Environment.GetEnvironmentVariable("NONYUSHO_PDF_DIR");
        if (string.IsNullOrWhiteSpace(dir))
        {
            return;
        }
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, NonyushoPrint.GetPdfFileMei(Dk("2026-12-01", "001-01-02")));
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-02")));

        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path);

        Assert.True(kekka.IsSeiko, kekka.Message);
        Assert.True(new FileInfo(path).Length > 0);
    }

    [Fact]
    public void 環境変数で指定したフォルダで既存のファイルにもPDFにも上書きできて一時ファイルが残らない()
    {
        // 目で確かめる用。NONYUSHO_PDF_DIR がないときは何もしない
        string? dir = Environment.GetEnvironmentVariable("NONYUSHO_PDF_DIR");
        if (string.IsNullOrWhiteSpace(dir))
        {
            return;
        }
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "上書き_" + NonyushoPrint.GetPdfFileMei(Dk("2026-12-01", "001-01-01")));
        File.WriteAllText(path, "furui");
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));

        // PDF ではない古いファイルへの上書き
        NonyushoPdfKekka kekka1 = print.ShutsuryokuPdf(path);
        Assert.True(kekka1.IsSeiko, kekka1.Message);
        Assert.True(IsPdfNoNakami(path));
        // できた PDF への上書き
        NonyushoPdfKekka kekka2 = print.ShutsuryokuPdf(path);
        Assert.True(kekka2.IsSeiko, kekka2.Message);
        Assert.True(IsPdfNoNakami(path));
        Assert.Empty(Directory.GetFiles(dir, NonyushoPrint.ICHIJI_FILE_ATAMA + "*"));
    }

    [Fact]
    public void 環境変数で指定したフォルダで拡張子がbatの保存先はエラーで既存のファイルが残る()
    {
        // 目で確かめる用。NONYUSHO_PDF_DIR がないときは何もしない
        string? dir = Environment.GetEnvironmentVariable("NONYUSHO_PDF_DIR");
        if (string.IsNullOrWhiteSpace(dir))
        {
            return;
        }
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, "x.bat");
        const string MOTO = "rem テスト用の既存ファイル（実行しない）";
        File.WriteAllText(path, MOTO);
        using var print = new NonyushoPrint(NonyushoData.Sakusei(Dk("2026-12-01", "001-01-01")));

        // 入っているプリンター（Microsoft Print to PDF を含む）をそのまま使う
        NonyushoPdfKekka kekka = print.ShutsuryokuPdf(path);

        Assert.False(kekka.IsSeiko);
        Assert.Contains(".pdf", kekka.Message);
        Assert.Equal(MOTO, File.ReadAllText(path));
        Assert.Empty(Directory.GetFiles(dir, NonyushoPrint.ICHIJI_FILE_ATAMA + "*"));
    }

    /// <summary>ファイルの先頭が PDF の印（%PDF-）か</summary>
    private static bool IsPdfNoNakami(string path)
    {
        byte[] atama = new byte[5];
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return fs.Read(atama, 0, atama.Length) == atama.Length && System.Text.Encoding.ASCII.GetString(atama) == "%PDF-";
    }

    private static RectangleF Hirogeru(RectangleF r, float haba)
    {
        return RectangleF.FromLTRB(r.Left - haba, r.Top - haba, r.Right + haba, r.Bottom + haba);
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

/// <summary>
/// PDF 出力のテストで使う一時フォルダ（終わったら消す）
/// </summary>
internal sealed class PdfTestFolder : IDisposable
{
    public string Dir { get; }

    public PdfTestFolder()
    {
        Dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaPdfTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Dir);
    }

    /// <summary>フォルダの中のファイルのパス</summary>
    public string GetPath(string fileMei) => Path.Combine(Dir, fileMei);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Dir, true);
        }
        catch (IOException)
        {
            // 一時フォルダの削除に失敗してもテストの結果には関係しない
        }
    }
}

/// <summary>
/// 出荷実績の「納入書」ボタンの対象
/// </summary>
[Collection("DB")]
public sealed class NonyushoGamenTests : GamenTestBase
{
    [Fact]
    public void 一覧で選んでいる伝票が納入書の対象で選んでいなければ対象なし()
    {
        DenpyoKey? sentaku = null;
        DenpyoKey? shinki = Dk("2026-01-01", "009-09-09");
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 2));
            StaHelper.ClickIchiranGyoData(frm, "DENPYO_KEY", "003-01-01");
            sentaku = frm.GetNonyushoTaishoKey();
            frm.ShowShinki();
            shinki = frm.GetNonyushoTaishoKey();
        });

        Assert.Equal(Dk("2026-12-02", "003-01-01"), sentaku);
        Assert.Null(shinki);
    }

    [Fact]
    public void 納入書のプレビュー画面を作れて印刷とPDF出力のボタンがある()
    {
        string title = "";
        bool hasPdf = false;
        bool hasInsatsu = false;
        StaHelper.Run(() =>
        {
            using var frm = new FrmNonyushoPreview(Dk("2026-12-01", "001-01-01"));
            title = frm.Text;
            hasPdf = StaHelper.GetControl<Button>(frm, "btnPdf").Text == "PDF出力";
            hasInsatsu = StaHelper.GetControl<Button>(frm, "btnInsatsu").Text == "印刷";
        });

        Assert.Equal("レディーミクストコンクリート納入書 プレビュー", title);
        Assert.True(hasPdf);
        Assert.True(hasInsatsu);
    }
}
