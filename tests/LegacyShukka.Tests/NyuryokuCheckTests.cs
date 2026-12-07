using LegacyShukka.Common;

namespace LegacyShukka.Tests;

/// <summary>
/// 入力チェックの補助（必須、数値と桁、日付、時刻、コード、表示の桁）
/// </summary>
public class NyuryokuCheckTests
{
    [Theory]
    [InlineData("A", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void 必須(string text, bool expected)
    {
        Assert.Equal(expected, NyuryokuCheck.IsHissu(text));
    }

    [Theory]
    [InlineData("3.75", 2, 2, true)]
    [InlineData("10.50", 3, 2, true)]
    [InlineData("4", 2, 2, true)]
    [InlineData(" 3.75 ", 2, 2, true)]
    [InlineData("3.755", 2, 2, false)]
    [InlineData("100", 2, 2, false)]
    [InlineData("-1", 2, 2, false)]
    [InlineData("1.", 2, 2, false)]
    [InlineData(".5", 2, 2, false)]
    [InlineData("abc", 2, 2, false)]
    [InlineData("１２", 2, 0, false)]
    [InlineData("3.5", 5, 0, false)]
    [InlineData("302", 5, 0, true)]
    [InlineData("3.020", 5, 3, true)]
    public void 数値と桁(string text, int seisuKeta, int shosuKeta, bool expected)
    {
        Assert.Equal(expected, NyuryokuCheck.IsSuchi(text, seisuKeta, shosuKeta));
    }

    [Theory]
    [InlineData("2026-12-01", true)]
    [InlineData("2028-02-29", true)]
    [InlineData("2026-02-29", false)]
    [InlineData("2026/12/01", false)]
    [InlineData("2026-12-1", false)]
    [InlineData("20261201", false)]
    [InlineData("", false)]
    public void 日付はyyyy_MM_dd(string text, bool expected)
    {
        Assert.Equal(expected, NyuryokuCheck.IsDate(text));
    }

    [Theory]
    [InlineData("0206-12-01", false)]
    [InlineData("1752-12-31", false)]
    [InlineData("1999-12-31", false)]
    [InlineData("2000-01-01", true)]
    [InlineData("2099-12-31", true)]
    [InlineData("2100-01-01", false)]
    public void 日付の年は2000年から2099年まで(string text, bool expected)
    {
        Assert.Equal(expected, NyuryokuCheck.IsDate(text));
    }

    [Theory]
    [InlineData("08:30", true)]
    [InlineData("00:00", true)]
    [InlineData("23:59", true)]
    [InlineData("24:00", false)]
    [InlineData("8:30", false)]
    [InlineData("08:60", false)]
    [InlineData("0830", false)]
    public void 時刻はHH_mm(string text, bool expected)
    {
        Assert.Equal(expected, NyuryokuCheck.IsTime(text));
    }

    [Theory]
    [InlineData("901-02", true)]
    [InlineData("A04163", true)]
    [InlineData("K 01", false)]
    [InlineData("Ｋ００１", false)]
    public void コードは半角英数字とハイフン(string text, bool expected)
    {
        Assert.Equal(expected, NyuryokuCheck.IsCode(text));
    }

    [Fact]
    public void 文字数の上限()
    {
        Assert.True(NyuryokuCheck.IsKetaNai("あいう", 3));
        Assert.False(NyuryokuCheck.IsKetaNai("あいうえ", 3));
    }

    [Theory]
    [InlineData("615", 0, "615")]
    [InlineData("6.15", 3, "6.150")]
    [InlineData("1.018", 3, "1.018")]
    [InlineData("2.6", 1, "2.6")]
    public void 数値を桁に合わせて表示する(string value, int keta, string expected)
    {
        decimal d = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(expected, NyuryokuCheck.FormatSuchi(d, keta));
    }

    [Fact]
    public void nullは空文字で表示する()
    {
        Assert.Equal("", NyuryokuCheck.FormatSuchi(null, 2));
    }

    [Fact]
    public void 空欄はnullに変換する()
    {
        Assert.Null(NyuryokuCheck.ToDecimalOrNull(""));
        Assert.Null(NyuryokuCheck.ToIntOrNull(" "));
        Assert.Equal(3.75m, NyuryokuCheck.ToDecimalOrNull("3.75"));
        Assert.Equal(12, NyuryokuCheck.ToIntOrNull("12"));
    }

    [Fact]
    public void 材料区分の名前と骨材の判定()
    {
        Assert.Equal("セメント", ZairyoKbn.GetMei(ZairyoKbn.CEMENT));
        Assert.Equal("混和剤", ZairyoKbn.GetMei(ZairyoKbn.KONWAZAI_EKI));
        Assert.Equal("", ZairyoKbn.GetMei(0));
        Assert.Equal("", ZairyoKbn.GetMei(7));
        Assert.True(ZairyoKbn.IsKotsuzai(ZairyoKbn.SAIKOTSUZAI));
        Assert.True(ZairyoKbn.IsKotsuzai(ZairyoKbn.SOKOTSUZAI));
        Assert.False(ZairyoKbn.IsKotsuzai(ZairyoKbn.MIZU));
    }
}
