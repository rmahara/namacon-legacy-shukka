using LegacyShukka.Common;

namespace LegacyShukka.Tests;

public class MarumeTests
{
    [Theory]
    [InlineData("0.5", 0, "1")]
    [InlineData("-0.5", 0, "-1")]
    [InlineData("1.45", 1, "1.5")]
    [InlineData("-1.45", 1, "-1.5")]
    [InlineData("2.5", 0, "3")]       // 銀行丸めなら 2
    [InlineData("3.01774", 4, "3.0177")]
    [InlineData("1.24", 1, "1.2")]
    public void 四捨五入する(string value, int keta, string expected)
    {
        decimal actual = Marume.Round(decimal.Parse(value), keta);

        Assert.Equal(decimal.Parse(expected), actual);
    }

    [Fact]
    public void nullはnullのまま()
    {
        Assert.Null(Marume.Round((decimal?)null, 1));
        Assert.Equal(1.2m, Marume.Round((decimal?)1.24m, 1));
    }
}
