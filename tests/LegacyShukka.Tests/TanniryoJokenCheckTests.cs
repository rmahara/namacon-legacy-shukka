using LegacyShukka.Report;

namespace LegacyShukka.Tests;

/// <summary>
/// 出力条件画面の入力チェックを確かめる
/// </summary>
public class TanniryoJokenCheckTests
{
    [Theory]
    [InlineData("0", 0)]
    [InlineData("1", 1)]
    [InlineData("2.5", 2.5)]
    [InlineData(" 3 ", 3)]
    public void 合否判定基準は0以上の数値なら読める(string text, double kitai)
    {
        Assert.True(TanniryoJokenCheck.TryParseKijun(text, out decimal kijun));
        Assert.Equal((decimal)kitai, kijun);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("-1")]
    [InlineData("abc")]
    [InlineData("1,000")]
    [InlineData("1e2")]
    [InlineData("+1")]
    public void 合否判定基準はマイナスや数値以外はエラー(string? text)
    {
        Assert.False(TanniryoJokenCheck.TryParseKijun(text, out _));
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("1", 1)]
    [InlineData("2", 2)]
    public void 差の桁は0から2の整数なら読める(string text, int kitai)
    {
        Assert.True(TanniryoJokenCheck.TryParseGosaKeta(text, out int keta));
        Assert.Equal(kitai, keta);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-1")]
    [InlineData("3")]
    [InlineData("1.5")]
    [InlineData("a")]
    public void 差の桁は範囲外や整数以外はエラー(string? text)
    {
        Assert.False(TanniryoJokenCheck.TryParseGosaKeta(text, out _));
    }

    [Fact]
    public void 出荷日は開始が終了より後ならエラー()
    {
        var d1 = new DateTime(2026, 12, 1);
        var d2 = new DateTime(2026, 12, 2);

        Assert.Null(TanniryoJokenCheck.CheckShukkaBi(d1, d2));
        Assert.Null(TanniryoJokenCheck.CheckShukkaBi(d1, d1));
        Assert.NotNull(TanniryoJokenCheck.CheckShukkaBi(d2, d1));
    }

    [Fact]
    public void 出荷日は時刻を見ずに日付だけで比べる()
    {
        var asa = new DateTime(2026, 12, 1, 8, 0, 0);
        var yoru = new DateTime(2026, 12, 1, 20, 0, 0);

        Assert.Null(TanniryoJokenCheck.CheckShukkaBi(yoru, asa));
    }

    [Theory]
    [InlineData("001-01", "002-01", true)]
    [InlineData("001-01-02", "001-01-02", true)]
    [InlineData("001", "001-02", true)]
    [InlineData("", "001-01-02", true)]
    [InlineData("002", "", true)]
    [InlineData(null, null, true)]
    [InlineData("002-01", "001-01", false)]
    [InlineData("001-02", "001-01-05", false)]
    // 帳票の SQL（GetDenpyoList）と同じく、入力の長さまでの前方で比べる。002-01〜002 は 002-01-xx が入る範囲
    [InlineData("002-01", "002", true)]
    [InlineData("002-01-03", "002-01", true)]
    [InlineData("002", "001-05", false)]
    public void 出荷Noは両方あるときだけ開始と終了を比べる(string? from, string? to, bool isOk)
    {
        string? msg = TanniryoJokenCheck.CheckShukkaNo(from, to);

        Assert.Equal(isOk, msg == null);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("01")]
    [InlineData("001-1")]
    [InlineData("001-01-02-03")]
    [InlineData("001_01")]
    [InlineData("ABC")]
    public void 出荷Noは出荷Noか出荷No枝番か出荷No枝番伝票Noの形でなければエラー(string bangou)
    {
        Assert.NotNull(TanniryoJokenCheck.CheckShukkaNo(bangou, null));
        Assert.NotNull(TanniryoJokenCheck.CheckShukkaNo(null, bangou));
    }
}
