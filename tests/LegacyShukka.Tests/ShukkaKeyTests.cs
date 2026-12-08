using LegacyShukka.Common;

namespace LegacyShukka.Tests;

/// <summary>
/// 予定のキー（出荷日＋出荷No＋枝番）と伝票のキー（＋累計台数）の番号の文字（設計書 5）
/// </summary>
public sealed class ShukkaKeyTests
{
    [Fact]
    public void 予定の番号は出荷No3桁と枝番2桁をハイフンでつなぐ()
    {
        Assert.Equal("001-01", new YoteiKey("2026-12-01", 1, 1).Bangou);
        Assert.Equal("012-03", new YoteiKey("2026-12-01", 12, 3).Bangou);
        Assert.Equal("999-99", YoteiKey.FormatBangou(999, 99));
    }

    [Fact]
    public void 伝票のキーの文字は予定の番号に累計台数2桁をつなぐ()
    {
        var key = DenpyoKey.Of(new YoteiKey("2026-12-01", 2, 1), 3);

        Assert.Equal("002-01-03", key.Bangou);
        Assert.Equal(new YoteiKey("2026-12-01", 2, 1), key.Yotei);
        Assert.Equal(new DenpyoKey("2026-12-01", 2, 1, 3), key);
    }

    [Fact]
    public void 伝票Noは累計台数をそのまま数字で出し出荷No枝番とは別に出す()
    {
        var key = DenpyoKey.Of(new YoteiKey("2026-12-01", 2, 1), 3);
        var junmei = DenpyoKey.Of(new YoteiKey("2026-12-01", 1, 1), 12);

        Assert.Equal("3", key.DenpyoNo);
        Assert.Equal("12", junmei.DenpyoNo);
        Assert.Equal("出荷No 002-01 の伝票No 3", key.Hyoji);
    }

    [Theory]
    [InlineData("001-01", 1, 1)]
    [InlineData(" 002-03 ", 2, 3)]
    [InlineData("1-2", 1, 2)]
    public void 予定の番号を読む(string bangou, int no, int eda)
    {
        Assert.Equal(new YoteiKey("2026-12-01", no, eda), YoteiKey.Parse("2026-12-01", bangou));
    }

    [Theory]
    [InlineData(null)]           // 区切りの数が違う（null も空文字と同じ）
    [InlineData("001-")]         // 空の部分がある
    [InlineData("００１-０１")]   // 半角の数字でない
    [InlineData("000-01")]       // 0 がある（番号は 1 から）
    public void 形が違う予定の番号はnull(string? bangou)
    {
        Assert.Null(YoteiKey.Parse("2026-12-01", bangou));
    }

    [Theory]
    [InlineData("001-01-02", 1, 1, 2)]
    [InlineData("003-02-10", 3, 2, 10)]
    public void 伝票の番号を読む(string bangou, int no, int eda, int daisu)
    {
        Assert.Equal(new DenpyoKey("2026-12-01", no, eda, daisu), DenpyoKey.Parse("2026-12-01", bangou));
    }

    [Theory]
    [InlineData("001-01")]
    [InlineData("001-01-00")]
    [InlineData("001-01-02-03")]
    public void 形が違う伝票の番号はnull(string bangou)
    {
        Assert.Null(DenpyoKey.Parse("2026-12-01", bangou));
    }

    [Fact]
    public void キーの条件とパラメータの名前がそろっている()
    {
        var p = DenpyoKey.Of(new YoteiKey("2026-12-01", 1, 2), 3).P(DbAccess.P("@HOKA", "x"));

        Assert.Equal(new[] { "@SHUKKA_BI", "@SHUKKA_NO", "@EDABAN", "@RUIKEI_DAISU", "@HOKA" }, p.Select(x => x.ParameterName));
        Assert.Equal(new object[] { "2026-12-01", 1, 2, 3, "x" }, p.Select(x => x.Value));
        Assert.Equal("Y.SHUKKA_BI = J.SHUKKA_BI AND Y.SHUKKA_NO = J.SHUKKA_NO AND Y.EDABAN = J.EDABAN", YoteiKey.On("Y", "J"));
        Assert.Equal("printf('%03d-%02d-%02d', J.SHUKKA_NO, J.EDABAN, J.RUIKEI_DAISU)", DenpyoKey.BangouSql("J"));
        foreach (string name in new[] { "@SHUKKA_BI", "@SHUKKA_NO", "@EDABAN", "@RUIKEI_DAISU" })
        {
            Assert.Contains(name, DenpyoKey.WHERE);
        }
    }
}
