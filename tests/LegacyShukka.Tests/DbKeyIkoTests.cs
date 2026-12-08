using System.Data;
using LegacyShukka.Common;
using LegacyShukka.Shukka;

namespace LegacyShukka.Tests;

/// <summary>
/// 前の版（予定＝予定番号 YOTEI_NO、伝票＝出荷No SHUKKA_NO の文字がキー）のテーブルを作る。移行のテストで使う
/// </summary>
internal static class MaeNoDb
{
    public static void CreateYotei()
    {
        DbAccess.Execute(
            "CREATE TABLE T_YOTEI (YOTEI_NO INTEGER PRIMARY KEY AUTOINCREMENT, SHUKKA_BI TEXT, KEIYAKU_CD TEXT, HAIGO_NO TEXT, " +
            "YOTEI_SURYO TEXT, KAISHI_JIKOKU TEXT, BIKO TEXT)");
    }

    public static void AddYotei(int yoteiNo, string shukkaBi, string keiyakuCd, string haigoNo, string kaishiJikoku)
    {
        DbAccess.Execute(
            "INSERT INTO T_YOTEI (YOTEI_NO, SHUKKA_BI, KEIYAKU_CD, HAIGO_NO, YOTEI_SURYO, KAISHI_JIKOKU) VALUES (@NO, @BI, @KEIYAKU, @HAIGO, '10', @KAISHI)",
            DbAccess.P("@NO", yoteiNo), DbAccess.P("@BI", shukkaBi), DbAccess.P("@KEIYAKU", keiyakuCd),
            DbAccess.P("@HAIGO", haigoNo), DbAccess.P("@KAISHI", kaishiJikoku));
    }

    public static void CreateJisseki()
    {
        DbAccess.Execute(
            "CREATE TABLE T_JISSEKI (SHUKKA_NO TEXT NOT NULL PRIMARY KEY, SHUKKA_BI TEXT, YOTEI_NO INTEGER, KEIYAKU_CD TEXT, HAIGO_NO TEXT, " +
            "SHA_BAN TEXT, SEIZO_RYO TEXT, RUIKEI_DAISU INTEGER, HATSU_JIKOKU TEXT)");
    }

    public static void AddJisseki(string shukkaNo, string shukkaBi, int? yoteiNo, string keiyakuCd, string haigoNo, string hatsuJikoku, int? ruikeiDaisu)
    {
        DbAccess.Execute(
            "INSERT INTO T_JISSEKI (SHUKKA_NO, SHUKKA_BI, YOTEI_NO, KEIYAKU_CD, HAIGO_NO, SHA_BAN, SEIZO_RYO, RUIKEI_DAISU, HATSU_JIKOKU) " +
            "VALUES (@NO, @BI, @YOTEI, @KEIYAKU, @HAIGO, @SHA, '3.75', @RUIKEI, @HATSU)",
            DbAccess.P("@NO", shukkaNo), DbAccess.P("@BI", shukkaBi), DbAccess.P("@YOTEI", yoteiNo), DbAccess.P("@KEIYAKU", keiyakuCd),
            DbAccess.P("@HAIGO", haigoNo), DbAccess.P("@SHA", "S" + shukkaNo), DbAccess.P("@RUIKEI", ruikeiDaisu), DbAccess.P("@HATSU", hatsuJikoku));
    }

    /// <summary>1日1つの予定（予定番号 1）と、その伝票（出荷No ごとに 10 分おきに出た）を作る</summary>
    public static void CreateYoteiToJisseki(string shukkaBi, params string[] shukkaNo)
    {
        CreateYotei();
        AddYotei(1, shukkaBi, "K001", "X001", "08:00");
        CreateJisseki();
        for (int i = 0; i < shukkaNo.Length; i++)
        {
            AddJisseki(shukkaNo[i], shukkaBi, 1, "K001", "X001", "08:" + (i * 10).ToString("00"), null);
        }
    }

    /// <summary>伝票のキーの文字の列（出荷No-枝番-累計台数）を作る SQL の式</summary>
    public const string DENPYO_NO = "printf('%03d-%02d-%02d', SHUKKA_NO, EDABAN, RUIKEI_DAISU)";
}

/// <summary>
/// 予定番号・出荷No がキーの前の版の DB を、出荷日＋出荷No＋枝番（＋累計台数）がキーのテーブルに作り直す移行（設計書 5）
/// </summary>
[Collection("DB")]
public sealed class DbKeyIkoTests : IDisposable
{
    private readonly string _dir;
    private readonly string _oldPath;

    public DbKeyIkoTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaKeyIkoTests_" + Guid.NewGuid().ToString("N"));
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

    /// <summary>
    /// 前の版の予定・伝票・動荷重（前の版に出荷指示配合値のテーブルはない）。12/01 は K002 が最初（08:05）に出て、K001 は配合 A1・A2 の2つの予定がある。
    /// S-05 は予定番号の予定と契約が違い、同じ契約・配合の予定もない。S-06 は予定番号がない
    /// </summary>
    private static void MakeMaeNoDb()
    {
        MaeNoDb.CreateYotei();
        MaeNoDb.AddYotei(1, "2026-12-01", "K001", "A1", "08:00");
        MaeNoDb.AddYotei(2, "2026-12-01", "K002", "A1", "07:30");
        MaeNoDb.AddYotei(3, "2026-12-01", "K001", "A2", "09:00");
        MaeNoDb.AddYotei(4, "2026-12-02", "K001", "A1", "08:00");
        MaeNoDb.CreateJisseki();
        MaeNoDb.AddJisseki("S-01", "2026-12-01", 1, "K001", "A1", "08:10", 1);
        MaeNoDb.AddJisseki("S-02", "2026-12-01", 2, "K002", "A1", "08:05", 1);
        MaeNoDb.AddJisseki("S-03", "2026-12-01", 1, "K001", "A1", "08:40", 2);
        MaeNoDb.AddJisseki("S-04", "2026-12-01", 3, "K001", "A2", "09:10", 1);
        MaeNoDb.AddJisseki("S-05", "2026-12-01", 1, "K003", "A1", "10:00", 1);
        MaeNoDb.AddJisseki("S-06", "2026-12-01", null, "K001", "A2", "09:30", null);
        DbAccess.Execute(
            "CREATE TABLE T_DOKAJU (SHUKKA_NO TEXT NOT NULL, BATCH_NO INTEGER NOT NULL, BIN_NO INTEGER NOT NULL, RUIKEI_BATCH_NO INTEGER, " +
            "KEIRYO_JIKOKU TEXT, NERI_RYO TEXT, SETTEI_CHI TEXT, KEIRYO_CHI TEXT, HYOMENSUI_RITSU TEXT, PRIMARY KEY (SHUKKA_NO, BATCH_NO, BIN_NO))");
        DbAccess.Execute("INSERT INTO T_DOKAJU VALUES ('S-03', 1, 7, 3, '08:35', '2.00', '345', '346.5', NULL)");
        DbAccess.Execute("INSERT INTO T_DOKAJU VALUES ('S-03', 1, 8, 3, '08:35', '2.00', '604', '605', NULL)");
        // 伝票を消したあとに残っていたバッチ
        DbAccess.Execute("INSERT INTO T_DOKAJU VALUES ('S-99', 1, 7, 9, '11:00', '1.00', '170', '171', NULL)");
    }

    private static string[] Gyo(string sql)
    {
        return DbAccess.Query(sql).Rows.Cast<DataRow>()
            .Select(r => string.Join(" ", r.ItemArray.Select(DbAccess.ToStr)))
            .ToArray();
    }

    [Fact]
    public void 予定は出荷日ごとに契約を最初に出た順に出荷Noを振り同じ契約の配合違いは枝番にする()
    {
        MakeMaeNoDb();

        DbInit.Init();

        var yotei = Gyo("SELECT SHUKKA_BI, printf('%03d-%02d', SHUKKA_NO, EDABAN), KEIYAKU_CD, HAIGO_NO, BIKO FROM T_YOTEI " +
                        "ORDER BY SHUKKA_BI, SHUKKA_NO, EDABAN");
        // 予定のない伝票（S-05）には予定を作る
        Assert.Equal(new[]
        {
            "2026-12-01 001-01 K002 A1 ",
            "2026-12-01 002-01 K001 A1 ",
            "2026-12-01 002-02 K001 A2 ",
            "2026-12-01 003-01 K003 A1 " + DbInit.IKO_YOTEI_BIKO,
            "2026-12-02 001-01 K001 A1 ",
        }, yotei);
    }

    [Fact]
    public void 伝票は予定の子にして累計台数を予定の中で1から振り直し値はそのまま()
    {
        MakeMaeNoDb();

        DbInit.Init();

        var denpyo = Gyo("SELECT SHUKKA_BI, " + MaeNoDb.DENPYO_NO + ", KEIYAKU_CD, HAIGO_NO, SHA_BAN, SEIZO_RYO, HATSU_JIKOKU FROM T_JISSEKI " +
                         "ORDER BY SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU");
        // S-06 は予定番号がないので同じ契約・配合の予定（前の版の予定 3）に付き、累計台数のある S-04 の後ろ
        Assert.Equal(new[]
        {
            "2026-12-01 001-01-01 K002 A1 SS-02 3.75 08:05",
            "2026-12-01 002-01-01 K001 A1 SS-01 3.75 08:10",
            "2026-12-01 002-01-02 K001 A1 SS-03 3.75 08:40",
            "2026-12-01 002-02-01 K001 A2 SS-04 3.75 09:10",
            "2026-12-01 002-02-02 K001 A2 SS-06 3.75 09:30",
            "2026-12-01 003-01-01 K003 A1 SS-05 3.75 10:00",
        }, denpyo);
    }

    [Fact]
    public void キーを移した伝票には出荷日ごとに発時刻順の当日伝票累計台数を振る()
    {
        MakeMaeNoDb();

        DbInit.Init();

        var tojitsu = Gyo("SELECT SHUKKA_BI, " + MaeNoDb.DENPYO_NO + ", HATSU_JIKOKU, TOJITSU_RUIKEI_DAISU FROM T_JISSEKI " +
                          "ORDER BY SHUKKA_BI, TOJITSU_RUIKEI_DAISU");
        Assert.Equal(new[]
        {
            "2026-12-01 001-01-01 08:05 1", "2026-12-01 002-01-01 08:10 2", "2026-12-01 002-01-02 08:40 3",
            "2026-12-01 002-02-01 09:10 4", "2026-12-01 002-02-02 09:30 5", "2026-12-01 003-01-01 10:00 6",
        }, tojitsu);
    }

    [Fact]
    public void 動荷重は新しいキーに移し伝票のない行は前の版のテーブルに残す()
    {
        MakeMaeNoDb();

        DbInit.Init();

        var dokaju = Gyo("SELECT SHUKKA_BI, " + MaeNoDb.DENPYO_NO + ", BATCH_NO, BIN_NO, RUIKEI_BATCH_NO, KEIRYO_JIKOKU, NERI_RYO, SETTEI_CHI, KEIRYO_CHI " +
                         "FROM T_DOKAJU ORDER BY BIN_NO");
        Assert.Equal(new[]
        {
            "2026-12-01 002-01-02 1 7 3 08:35 2.00 345 346.5",
            "2026-12-01 002-01-02 1 8 3 08:35 2.00 604 605",
        }, dokaju);
        // 前の版のテーブルは名前を変えて全部の行を残す
        Assert.Equal(4L, DbAccess.Scalar("SELECT COUNT(*) FROM T_YOTEI" + DbInit.KYU_TABLE_ATO));
        Assert.Equal(6L, DbAccess.Scalar("SELECT COUNT(*) FROM T_JISSEKI" + DbInit.KYU_TABLE_ATO));
        Assert.Equal(3L, DbAccess.Scalar("SELECT COUNT(*) FROM T_DOKAJU" + DbInit.KYU_TABLE_ATO));
        // 出荷指示配合値は前の版になかったので、今の定義で空のテーブルを作るだけ
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM T_YOTEI_SHIJI"));
        Assert.Equal(new[] { "SHUKKA_BI", "SHUKKA_NO", "EDABAN", "BIN_NO" },
            Gyo("SELECT name FROM pragma_table_info('T_YOTEI_SHIJI') WHERE pk > 0 ORDER BY pk"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM sqlite_master WHERE name = 'T_YOTEI_SHIJI" + DbInit.KYU_TABLE_ATO + "'"));
    }

    [Fact]
    public void 同じ出荷日と契約と配合の前の版の予定は一つにまとめ数量は足し開始時刻は早い方で備考はつなぐ()
    {
        MaeNoDb.CreateYotei();
        MaeNoDb.AddYotei(5, "2026-12-03", "K001", "A1", "09:00");
        MaeNoDb.AddYotei(6, "2026-12-03", "K001", "A1", "08:30");
        MaeNoDb.AddYotei(7, "2026-12-03", "K001", "A2", "10:00");
        DbAccess.Execute("UPDATE T_YOTEI SET BIKO = '午前' WHERE YOTEI_NO = 5");
        DbAccess.Execute("UPDATE T_YOTEI SET BIKO = '追加' WHERE YOTEI_NO = 6");
        MaeNoDb.CreateJisseki();
        MaeNoDb.AddJisseki("S-11", "2026-12-03", 5, "K001", "A1", "09:10", 1);
        MaeNoDb.AddJisseki("S-12", "2026-12-03", 6, "K001", "A1", "08:40", 1);

        DbInit.Init();

        var yotei = Gyo("SELECT printf('%03d-%02d', SHUKKA_NO, EDABAN), HAIGO_NO, KAISHI_JIKOKU, BIKO FROM T_YOTEI ORDER BY SHUKKA_NO, EDABAN");
        Assert.Equal(new[] { "001-01 A1 08:30 午前、追加", "001-02 A2 10:00 " }, yotei);
        Assert.Equal(20m, DbAccess.ToDecimal(DbAccess.Scalar("SELECT YOTEI_SURYO FROM T_YOTEI WHERE EDABAN = 1")));
        // 二つの予定の伝票は、まとめた予定の子にして累計台数を振り直す（前の版の累計台数が同じなら発時刻の順）
        Assert.Equal(new[] { "001-01-01 SS-12", "001-01-02 SS-11" },
            Gyo("SELECT " + MaeNoDb.DENPYO_NO + ", SHA_BAN FROM T_JISSEKI ORDER BY SHUKKA_NO, EDABAN, RUIKEI_DAISU"));
    }

    [Fact]
    public void 移行したあとは今の定義のキーで二回目の起動では作り直さず番号の続きを振れる()
    {
        MakeMaeNoDb();

        DbInit.Init();
        DbAccess.Execute("UPDATE T_JISSEKI SET SHA_BAN = '999' WHERE " + TestData.DkWhere("2026-12-01", "001-01-01"));
        DbInit.Init();

        Assert.Equal(new[] { "SHUKKA_BI", "SHUKKA_NO", "EDABAN" },
            Gyo("SELECT name FROM pragma_table_info('T_YOTEI') WHERE pk > 0 ORDER BY pk"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_JISSEKI') WHERE name = 'YOTEI_NO'"));
        Assert.Equal("999", DbAccess.Scalar("SELECT SHA_BAN FROM T_JISSEKI WHERE " + TestData.DkWhere("2026-12-01", "001-01-01")));
        Assert.Equal(6L, DbAccess.Scalar("SELECT COUNT(*) FROM T_JISSEKI"));
        // K001 の予定は 002-01・002-02 なので、配合違いの次は 002-03。新しい契約は 004-01
        Assert.Equal(TestData.Yk("2026-12-01", "002-03"), FrmYotei.GetFuriKey("2026-12-01", "K001"));
        Assert.Equal(TestData.Yk("2026-12-01", "004-01"), FrmYotei.GetFuriKey("2026-12-01", "K009"));
        Assert.Equal(TestData.Dk("2026-12-01", "002-01-03"), FrmJisseki.SaveJisseki(new FrmJisseki.JissekiData
        {
            Yotei = TestData.Yk("2026-12-01", "002-01"), ShaBan = "1", SeizoRyo = 1m, HatsuJikoku = "11:00",
        }, true));
    }

    [Fact]
    public void 新しく作るDBには前の版のテーブルを作らない()
    {
        DbInit.Init();

        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name LIKE '%" + DbInit.KYU_TABLE_ATO + "'"));
    }
}
