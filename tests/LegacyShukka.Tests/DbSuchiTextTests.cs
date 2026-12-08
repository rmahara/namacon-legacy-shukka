using System.Data;
using LegacyShukka.Common;
using LegacyShukka.Master;
using LegacyShukka.Shukka;

namespace LegacyShukka.Tests;

/// <summary>
/// 小数は DB に TEXT で保存し、C# の decimal で読み書きする（設計書 5）。
/// DB に浮動小数点を入れる経路をなくす
/// </summary>
[Collection("DB")]
public sealed class DbSuchiTextTests : IDisposable
{
    /// <summary>小数を持つ列（テーブル、列）</summary>
    public static TheoryData<string, string> SuchiRetsu => new()
    {
        { "M_HAIGO", "YOSEKI_WARIMASHI" },
        { "M_HAIGO", "SAIKOTSUZAI_RITSU" },
        { "M_HAIGO_TANNI", "HAIGO_RYO" },
        { "M_HAIGO_TANNI", "TANNI_RYO" },
        { "M_HAIGO_TANNI", "KONGO_HIRITSU" },
        { "T_YOTEI", "YOTEI_SURYO" },
        { "T_JISSEKI", "SEIZO_RYO" },
        { "T_DOKAJU", "NERI_RYO" },
        { "T_DOKAJU", "SETTEI_CHI" },
        { "T_DOKAJU", "KEIRYO_CHI" },
        { "T_DOKAJU", "HYOMENSUI_RITSU" },
    };

    private readonly string _dir;
    private readonly string _oldPath;

    public DbSuchiTextTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaSuchiTests_" + Guid.NewGuid().ToString("N"));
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
    [MemberData(nameof(SuchiRetsu))]
    public void 新しく作るDBの小数の列はTEXTで値も全行がtextかNULL(string table, string retsu)
    {
        // テーブル名・列名はこのテストの固定の文字列だけ
        string kata = DbAccess.ToStr(DbAccess.Scalar(
            "SELECT type FROM pragma_table_info(@TABLE) WHERE name = @RETSU", DbAccess.P("@TABLE", table), DbAccess.P("@RETSU", retsu)));
        long hoka = Convert.ToInt64(DbAccess.Scalar(
            "SELECT COUNT(*) FROM " + table + " WHERE typeof(" + retsu + ") NOT IN ('text', 'null')"));
        long text = Convert.ToInt64(DbAccess.Scalar("SELECT COUNT(*) FROM " + table + " WHERE typeof(" + retsu + ") = 'text'"));

        Assert.Equal("TEXT", kata);
        Assert.Equal(0L, hoka);
        Assert.True(text > 0, table + "." + retsu + " にサンプルデータの値がない");
    }

    [Theory]
    [InlineData("3.30")]
    [InlineData("0.1")]
    [InlineData("1.015")]
    [InlineData("270.9")]
    [InlineData("6.13")]
    [InlineData("10")]
    public void 小数を保存して読み直すと小数桁も同じdecimalになる(string moji)
    {
        decimal atai = decimal.Parse(moji, System.Globalization.CultureInfo.InvariantCulture);

        DbAccess.Execute("UPDATE M_HAIGO SET YOSEKI_WARIMASHI = @V WHERE HAIGO_NO = 'A04163'", DbAccess.P("@V", atai));

        object? raw = DbAccess.Scalar("SELECT YOSEKI_WARIMASHI FROM M_HAIGO WHERE HAIGO_NO = 'A04163'");
        decimal? yomi = DbAccess.ToDecimal(raw);
        Assert.Equal(moji, raw);
        Assert.Equal(atai, yomi);
        Assert.Equal(moji, yomi!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void パラメータにdoubleやfloatを渡すと例外()
    {
        Assert.Throws<ArgumentException>(() => DbAccess.P("@V", 3.3d));
        Assert.Throws<ArgumentException>(() => DbAccess.P("@V", 3.3f));
    }

    [Fact]
    public void decimalのパラメータは小数桁のままの文字列で渡す()
    {
        Assert.Equal("3.30", DbAccess.P("@V", 3.30m).Value);
        Assert.Equal("1.015", DbAccess.P("@V", 1.015m).Value);
        Assert.Equal(DBNull.Value, DbAccess.P("@V", (decimal?)null).Value);
    }

    [Fact]
    public void ToDecimalは文字列と前の版のdoubleやlongを読める()
    {
        Assert.Equal("3.30", DbAccess.ToDecimal("3.30")!.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal(-0.5m, DbAccess.ToDecimal("-0.5"));
        Assert.Equal(3.3m, DbAccess.ToDecimal(3.3d));
        Assert.Equal(0.1m, DbAccess.ToDecimal(0.1d));
        Assert.Equal(5m, DbAccess.ToDecimal(5L));
        Assert.Null(DbAccess.ToDecimal(DBNull.Value));
        Assert.Null(DbAccess.ToDecimal(""));
    }

    [Fact]
    public void バッチの練量は文字の順でなく数値の大きい方を返す()
    {
        // 同じバッチのビンの行に "9" と "10" が入っていても、文字の比較（"9" > "10"）にしない
        string where = TestData.DkWhere("2026-12-01", "001-01-01");
        DbAccess.Execute("UPDATE T_DOKAJU SET NERI_RYO = '9' WHERE " + where + " AND BATCH_NO = 1");
        DbAccess.Execute("UPDATE T_DOKAJU SET NERI_RYO = '10' WHERE " + where + " AND BATCH_NO = 1 AND BIN_NO = 8");

        decimal? neri = FrmDokaju.GetNeriRyo(TestData.Dk("2026-12-01", "001-01-01"), 1);
        var ichiran = FrmDokaju.GetBatchIchiran("2026-12-01");
        var gyo = ichiran.Rows.Cast<DataRow>().Single(r => DbAccess.ToStr(r["DENPYO_KEY"]) == "001-01-01" && DbAccess.ToInt(r["BATCH_NO"]) == 1);

        Assert.Equal(10m, neri);
        Assert.Equal(10m, DbAccess.ToDecimal(gyo["NERI_RYO"]));
    }

    [Fact]
    public void 一覧に出す小数の列はdecimalにして表示の書式が効くようにする()
    {
        // 一覧（DataGridView）の列の書式（"0.00" など）は文字列には効かないので、decimal の列にする
        Assert.Equal(typeof(decimal), FrmHaigo.GetIchiran().Columns["YOSEKI_WARIMASHI"]!.DataType);
        Assert.Equal(typeof(decimal), FrmHaigo.GetIchiran().Columns["SAIKOTSUZAI_RITSU"]!.DataType);
        Assert.Equal(typeof(decimal), FrmYotei.GetIchiran().Columns["YOTEI_SURYO"]!.DataType);
        Assert.Equal(typeof(decimal), FrmJisseki.GetIchiran("2026-12-01").Columns["SEIZO_RYO"]!.DataType);
        Assert.Equal(typeof(decimal), FrmDokaju.GetBatchIchiran("2026-12-01").Columns["NERI_RYO"]!.DataType);
        Assert.Equal(1.015m, DbAccess.ToDecimal(FrmHaigo.GetIchiran().Rows[0]["YOSEKI_WARIMASHI"]));
    }
}
