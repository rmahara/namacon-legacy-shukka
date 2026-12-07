using System.Data;
using LegacyShukka.Common;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Tests;

/// <summary>
/// 小数の列が REAL の前の版の DB を、起動時に TEXT の列へ作り直す移行（設計書 5）。
/// 予定・伝票・動荷重はキーの移行（DbKeyIkoTests）で今の定義に作り直したうえで値を TEXT にする
/// </summary>
[Collection("DB")]
public sealed class DbSuchiIkoTests : IDisposable
{
    private readonly string _dir;
    private readonly string _oldPath;

    public DbSuchiIkoTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaSuchiIkoTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _oldPath = DbAccess.DbPath;
        DbAccess.DbPath = Path.Combine(_dir, "shukka.db");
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

    private static string Kata(string table, string retsu)
    {
        return DbAccess.ToStr(DbAccess.Scalar(
            "SELECT type FROM pragma_table_info(@TABLE) WHERE name = @RETSU", DbAccess.P("@TABLE", table), DbAccess.P("@RETSU", retsu)));
    }

    /// <summary>
    /// 前の版の M_HAIGO・T_YOTEI（小数の列が REAL）を作って値を入れる。T_YOTEI は予定番号がキーの版なので、
    /// 起動するとキーも直す（予定番号 7 → 2026-01-05 の 001-01、8 → 001-02）
    /// </summary>
    private static void MakeMaeNoHaigoYotei()
    {
        DbAccess.Execute(
            "CREATE TABLE M_HAIGO (HAIGO_NO TEXT NOT NULL PRIMARY KEY, YOBIKATA TEXT, YOBI_KYODO INTEGER, SLUMP INTEGER, " +
            "SAIDAI_SUNPO INTEGER, CEMENT_SHURUI TEXT, YOSEKI_WARIMASHI REAL, BIKO TEXT, SAIKOTSUZAI_RITSU REAL)");
        DbAccess.Execute("INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOBI_KYODO, YOSEKI_WARIMASHI, SAIKOTSUZAI_RITSU) VALUES ('X001', '普通', 21, 1.015, 47.3)");
        DbAccess.Execute("INSERT INTO M_HAIGO (HAIGO_NO, YOSEKI_WARIMASHI, SAIKOTSUZAI_RITSU) VALUES ('X002', 1, NULL)");
        DbAccess.Execute(
            "CREATE TABLE T_YOTEI (YOTEI_NO INTEGER PRIMARY KEY AUTOINCREMENT, SHUKKA_BI TEXT, KEIYAKU_CD TEXT, HAIGO_NO TEXT, " +
            "YOTEI_SURYO REAL, KAISHI_JIKOKU TEXT, BIKO TEXT)");
        DbAccess.Execute("INSERT INTO T_YOTEI (YOTEI_NO, SHUKKA_BI, HAIGO_NO, YOTEI_SURYO) VALUES (7, '2026-01-05', 'X001', 3.3)");
        DbAccess.Execute("INSERT INTO T_YOTEI (YOTEI_NO, SHUKKA_BI, HAIGO_NO, YOTEI_SURYO) VALUES (8, '2026-01-05', 'X002', 0.1)");
    }

    [Fact]
    public void 小数の列がREALの前の版のDBは起動時にTEXTの列に作り直し値は丸めずに文字にする()
    {
        MakeMaeNoHaigoYotei();

        DbInit.Init();

        Assert.Equal("TEXT", Kata("M_HAIGO", "YOSEKI_WARIMASHI"));
        Assert.Equal("TEXT", Kata("M_HAIGO", "SAIKOTSUZAI_RITSU"));
        Assert.Equal("TEXT", Kata("T_YOTEI", "YOTEI_SURYO"));
        // 前の版で REAL に 3.3 が入っていたら "3.3"（"3.2999999999999998" にしない）
        Assert.Equal("3.3", DbAccess.Scalar("SELECT YOTEI_SURYO FROM T_YOTEI WHERE SHUKKA_NO = 1 AND EDABAN = 1"));
        Assert.Equal("0.1", DbAccess.Scalar("SELECT YOTEI_SURYO FROM T_YOTEI WHERE SHUKKA_NO = 1 AND EDABAN = 2"));
        Assert.Equal("1.015", DbAccess.Scalar("SELECT YOSEKI_WARIMASHI FROM M_HAIGO WHERE HAIGO_NO = 'X001'"));
        Assert.Equal("47.3", DbAccess.Scalar("SELECT SAIKOTSUZAI_RITSU FROM M_HAIGO WHERE HAIGO_NO = 'X001'"));
        Assert.Equal("1", DbAccess.Scalar("SELECT YOSEKI_WARIMASHI FROM M_HAIGO WHERE HAIGO_NO = 'X002'"));
        Assert.Equal(DBNull.Value, DbAccess.Scalar("SELECT SAIKOTSUZAI_RITSU FROM M_HAIGO WHERE HAIGO_NO = 'X002'"));
        // ほかの列の値もそのまま
        Assert.Equal("普通", DbAccess.Scalar("SELECT YOBIKATA FROM M_HAIGO WHERE HAIGO_NO = 'X001'"));
        Assert.Equal(21L, DbAccess.Scalar("SELECT YOBI_KYODO FROM M_HAIGO WHERE HAIGO_NO = 'X001'"));
        Assert.Equal(3.3m, DbAccess.ToDecimal(DbAccess.Scalar("SELECT YOTEI_SURYO FROM T_YOTEI WHERE SHUKKA_NO = 1 AND EDABAN = 1")));
    }

    [Fact]
    public void 作り直したテーブルは主キーを今の定義のまま持つ()
    {
        MakeMaeNoHaigoYotei();

        DbInit.Init();

        // 主キー（重複は入らない）
        Assert.ThrowsAny<SqliteException>(() => DbAccess.Execute("INSERT INTO M_HAIGO (HAIGO_NO) VALUES ('X001')"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_YOTEI') WHERE name = 'YOTEI_NO'"));
        Assert.ThrowsAny<SqliteException>(() =>
            DbAccess.Execute("INSERT INTO T_YOTEI (SHUKKA_BI, SHUKKA_NO, EDABAN) VALUES ('2026-01-05', 1, 2)"));
        DbAccess.Execute("INSERT INTO T_YOTEI (SHUKKA_BI, SHUKKA_NO, EDABAN, YOTEI_SURYO) VALUES ('2026-01-06', 1, 1, @V)", DbAccess.P("@V", 2.50m));
        Assert.Equal("2.50", DbAccess.Scalar("SELECT YOTEI_SURYO FROM T_YOTEI WHERE SHUKKA_BI = '2026-01-06'"));
        // 作り直しに使ったテーブルは残さない
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name LIKE '%IKO%'"));
    }

    [Fact]
    public void 二回起動しても作り直しは一度だけで値は変わらない()
    {
        MakeMaeNoHaigoYotei();

        DbInit.Init();
        DbAccess.Execute("UPDATE T_YOTEI SET YOTEI_SURYO = @V WHERE SHUKKA_NO = 1 AND EDABAN = 2", DbAccess.P("@V", 4.20m));
        DbInit.Init();

        Assert.Equal("TEXT", Kata("T_YOTEI", "YOTEI_SURYO"));
        Assert.Equal("3.3", DbAccess.Scalar("SELECT YOTEI_SURYO FROM T_YOTEI WHERE SHUKKA_NO = 1 AND EDABAN = 1"));
        Assert.Equal("4.20", DbAccess.Scalar("SELECT YOTEI_SURYO FROM T_YOTEI WHERE SHUKKA_NO = 1 AND EDABAN = 2"));
        Assert.Equal(2L, DbAccess.Scalar("SELECT COUNT(*) FROM T_YOTEI"));
    }

    [Fact]
    public void 動荷重と配合表単位量のREALの列もTEXTにして値は読める()
    {
        DbAccess.Execute(
            "CREATE TABLE M_HAIGO_TANNI (HAIGO_NO TEXT NOT NULL, BIN_NO INTEGER NOT NULL, TANNI_RYO REAL, KONGO_HIRITSU REAL, " +
            "PRIMARY KEY (HAIGO_NO, BIN_NO))");
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 11, 3.3, NULL)");
        DbAccess.Execute(
            "CREATE TABLE T_DOKAJU (SHUKKA_NO TEXT NOT NULL, BATCH_NO INTEGER NOT NULL, BIN_NO INTEGER NOT NULL, " +
            "NERI_RYO REAL, SETTEI_CHI REAL, KEIRYO_CHI REAL, HYOMENSUI_RITSU REAL, PRIMARY KEY (SHUKKA_NO, BATCH_NO, BIN_NO))");
        DbAccess.Execute("INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU) VALUES ('X-01', 1, 7, 1.75, 270.9, 271.3, NULL)");
        // 動荷重を移す先の伝票（X-01 → 2026-01-05 の 001-01-01）
        MaeNoDb.CreateYoteiToJisseki("2026-01-05", "X-01");

        DbInit.Init();

        foreach (string retsu in new[] { "HAIGO_RYO", "TANNI_RYO", "KONGO_HIRITSU" })
        {
            Assert.Equal("TEXT", Kata("M_HAIGO_TANNI", retsu));
        }
        foreach (string retsu in new[] { "NERI_RYO", "SETTEI_CHI", "KEIRYO_CHI", "HYOMENSUI_RITSU" })
        {
            Assert.Equal("TEXT", Kata("T_DOKAJU", retsu));
        }
        // 入力した単位量の列は足したうえで配合表単位量を写す（前からの移行）
        Assert.Equal("3.3", DbAccess.Scalar("SELECT TANNI_RYO FROM M_HAIGO_TANNI"));
        Assert.Equal("3.3", DbAccess.Scalar("SELECT HAIGO_RYO FROM M_HAIGO_TANNI"));
        var d = DbAccess.Query("SELECT NERI_RYO, SETTEI_CHI, KEIRYO_CHI, RUIKEI_BATCH_NO FROM T_DOKAJU WHERE " +
            TestData.DkWhere("2026-01-05", "001-01-01")).Rows[0];
        Assert.Equal("1.75", d["NERI_RYO"]);
        Assert.Equal("270.9", d["SETTEI_CHI"]);
        Assert.Equal("271.3", d["KEIRYO_CHI"]);
        Assert.Equal(1L, d["RUIKEI_BATCH_NO"]);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.0")]
    [InlineData("0.00")]
    public void TEXTの列に移したあとも比率0は起動のたびに空欄にする(string zero)
    {
        DbInit.Init();
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('Z001', 4, '420', @Z)",
            DbAccess.P("@Z", zero));
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('Z001', 5, '410', '0.5')");

        DbInit.Init();

        Assert.Equal(DBNull.Value, DbAccess.Scalar("SELECT KONGO_HIRITSU FROM M_HAIGO_TANNI WHERE HAIGO_NO = 'Z001' AND BIN_NO = 4"));
        Assert.Equal("420", DbAccess.Scalar("SELECT TANNI_RYO FROM M_HAIGO_TANNI WHERE HAIGO_NO = 'Z001' AND BIN_NO = 4"));
        Assert.Equal("0.5", DbAccess.Scalar("SELECT KONGO_HIRITSU FROM M_HAIGO_TANNI WHERE HAIGO_NO = 'Z001' AND BIN_NO = 5"));
    }

    [Fact]
    public void 移行の途中で失敗したら元のDBのまま残る()
    {
        MakeMaeNoHaigoYotei();
        // 前の版の T_DOKAJU に、今の主キーでは入らない重複した行がある（作り直しの途中で失敗する）
        DbAccess.Execute(
            "CREATE TABLE T_DOKAJU (SHUKKA_NO TEXT NOT NULL, BATCH_NO INTEGER NOT NULL, BIN_NO INTEGER NOT NULL, " +
            "NERI_RYO REAL, SETTEI_CHI REAL, KEIRYO_CHI REAL, HYOMENSUI_RITSU REAL)");
        DbAccess.Execute("INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, NERI_RYO) VALUES ('X-01', 1, 7, 2.0)");
        DbAccess.Execute("INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, NERI_RYO) VALUES ('X-01', 1, 7, 2.0)");
        MaeNoDb.CreateJisseki();
        MaeNoDb.AddJisseki("X-01", "2026-01-05", 7, "", "X001", "08:00", 1);

        Assert.ThrowsAny<SqliteException>(DbInit.Init);

        // 先に作り直した M_HAIGO・T_YOTEI も元の REAL のまま、値もそのまま
        Assert.Equal("REAL", Kata("M_HAIGO", "YOSEKI_WARIMASHI"));
        Assert.Equal("REAL", Kata("T_YOTEI", "YOTEI_SURYO"));
        Assert.Equal("REAL", Kata("T_DOKAJU", "NERI_RYO"));
        Assert.Equal(3.3d, DbAccess.Scalar("SELECT YOTEI_SURYO FROM T_YOTEI WHERE YOTEI_NO = 7"));
        Assert.Equal(2L, DbAccess.Scalar("SELECT COUNT(*) FROM T_DOKAJU"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_DOKAJU') WHERE name = 'KEIRYO_JIKOKU'"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name LIKE '%IKO%'"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'M_BIN'"));
        // キーの移行も巻き戻る（前の版のテーブルの名前は元のまま）
        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_YOTEI') WHERE name = 'YOTEI_NO'"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name LIKE '%" + DbInit.KYU_TABLE_ATO + "'"));
    }
}
