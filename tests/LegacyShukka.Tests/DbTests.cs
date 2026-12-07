using LegacyShukka.Common;
using LegacyShukka.Report;

namespace LegacyShukka.Tests;

/// <summary>
/// DbAccess は static なので、DB を使うテストは並列に実行しない
/// </summary>
[CollectionDefinition("DB", DisableParallelization = true)]
public class DbCollection
{
}

/// <summary>
/// 一時フォルダに DB を作り、DbInit・Settei・TanniryoCalc の読み込みを確かめる
/// </summary>
[Collection("DB")]
public sealed class DbTests : IDisposable
{
    private readonly string _dir;
    private readonly string _oldPath;

    public DbTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaTests_" + Guid.NewGuid().ToString("N"));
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

    [Fact]
    public void DBファイルがなければ作る()
    {
        Assert.True(File.Exists(DbAccess.DbPath));
    }

    [Fact]
    public void 二回目のInitでデータを重複させない()
    {
        DbInit.Init();

        Assert.Equal(13L, DbAccess.Scalar("SELECT COUNT(*) FROM M_BIN"));
    }

    [Fact]
    public void サンプルデータの件数()
    {
        Assert.Equal(3L, DbAccess.Scalar("SELECT COUNT(*) FROM M_KEIYAKU"));
        Assert.Equal(3L, DbAccess.Scalar("SELECT COUNT(*) FROM M_HAIGO"));
        Assert.True((long)DbAccess.Scalar("SELECT COUNT(*) FROM T_YOTEI")! >= 3);
        Assert.True((long)DbAccess.Scalar("SELECT COUNT(*) FROM T_JISSEKI")! >= 3);
    }

    [Fact]
    public void パラメータ付きで読み書きできる()
    {
        int count = DbAccess.Execute(
            "UPDATE M_KEIYAKU SET BIKO = @BIKO WHERE KEIYAKU_CD = @KEIYAKU_CD",
            DbAccess.P("@BIKO", "テスト'; DROP TABLE M_KEIYAKU; --"),
            DbAccess.P("@KEIYAKU_CD", "K001"));

        Assert.Equal(1, count);
        var dt = DbAccess.Query("SELECT BIKO FROM M_KEIYAKU WHERE KEIYAKU_CD = @CD", DbAccess.P("@CD", "K001"));
        Assert.Equal("テスト'; DROP TABLE M_KEIYAKU; --", dt.Rows[0]["BIKO"]);
    }

    [Fact]
    public void nullはDBNullとして書き込む()
    {
        DbAccess.Execute(
            "UPDATE M_KEIYAKU SET BIKO = @BIKO WHERE KEIYAKU_CD = 'K001'",
            DbAccess.P("@BIKO", null));

        Assert.Equal(DBNull.Value, DbAccess.Scalar("SELECT BIKO FROM M_KEIYAKU WHERE KEIYAKU_CD = 'K001'"));
    }

    [Fact]
    public void トランザクションは例外で巻き戻す()
    {
        Assert.Throws<InvalidOperationException>(() => DbAccess.RunInTransaction((cn, tran) =>
        {
            DbAccess.Execute(cn, tran, "DELETE FROM M_KEIYAKU");
            throw new InvalidOperationException("テスト");
        }));

        Assert.Equal(3L, DbAccess.Scalar("SELECT COUNT(*) FROM M_KEIYAKU"));
    }

    [Fact]
    public void 設定の初期値と書き込み()
    {
        Assert.Equal("架空生コンクリート株式会社", Settei.KaishaMei);
        Assert.Equal(1m, Settei.GetHanteiKijun(1));
        Assert.Equal(2m, Settei.GetHanteiKijun(2));
        Assert.Equal(3m, Settei.GetHanteiKijun(6));
        Assert.Equal(0, Settei.GosaInjiKeta);

        Settei.SetValue(Settei.KEY_GOSA_INJI_KETA, "1");
        Settei.SetHanteiKijun(4, 2.5m);

        Assert.Equal(1, Settei.GosaInjiKeta);
        Assert.Equal(2.5m, Settei.GetHanteiKijunAll()[4]);
    }

    [Fact]
    public void 一件目をDBから読んで計算すると期待値どおり()
    {
        var kekka = TanniryoCalc.Sakusei("901-02");

        Assert.Equal("2026-12-01", kekka.Header.ShukkaBi);
        Assert.Equal("318", kekka.Header.ShaBan);
        Assert.Equal(3.75m, kekka.Header.SeizoRyo);
        Assert.Equal(1.018m, kekka.Header.YosekiWarimashi);
        Assert.Equal("普通 21-15-20 N", kekka.Header.Yobikata);
        Assert.Equal(302.0m, kekka.TanniA[TestData.RETSU_CEMENT]);
        Assert.Equal(3.0203m, kekka.TanniA[TestData.RETSU_EKI1]);
        Assert.Equal(863.6m, kekka.TanniB[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.Equal(-1m, kekka.Sa[TestData.RETSU_EKI2]);
        Assert.Equal(36.4m, kekka.ModoshiRyo[TestData.RETSU_MIZU]);
        Assert.Equal(207.0m, kekka.ModoshiGo[TestData.RETSU_SAI3]);
        Assert.All(kekka.Gohi.Where(g => g.HasValue), g => Assert.True(g));
    }

    [Fact]
    public void ビンの初期データは貯蔵ビンの並び()
    {
        var dt = DbAccess.Query("SELECT BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI FROM M_BIN ORDER BY BIN_NO");

        string[] mei = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["ZAIRYO_MEI"])).ToArray();
        Assert.Equal(new[]
        {
            "粗骨材①", "粗骨材②", "粗骨材③", "細骨材①", "細骨材②", "細骨材③", "水", "セメント",
            "混和材①", "混和材②", "混和剤①", "混和剤②", "混和剤③",
        }, mei);
    }

    [Fact]
    public void 一件目の帳票の列は配合表の順で材料ごとの値が設計書どおり()
    {
        var kekka = TanniryoCalc.Sakusei("901-02");

        Assert.Equal(new[]
        {
            "セメント", "混和材①", "混和材②", "水", "細骨材①", "細骨材②", "細骨材③", "細骨材計",
            "粗骨材①", "粗骨材②", "粗骨材③", "粗骨材計", "混和剤①", "混和剤②", "混和剤③",
        }, kekka.Retsu.Select(r => r.Midashi));
        // 設計書 9 の配合計画値: セメント 302、水 172、細骨材① 337、細骨材② 295、細骨材③ 211、粗骨材① 541、粗骨材② 443、混和剤① 3.020、混和剤② 1.510
        Assert.Equal(new decimal?[] { 302m, null, null, 172m, 337m, 295m, 211m, null, 541m, 443m, null, null, 3.020m, 1.510m, null },
            kekka.HaigoKeikakuChi);
        // 設定計: 1153、518、1318、1162、846、2078、1711、11.530、5.764
        Assert.Equal(new decimal?[] { 1153m, null, null, 518m, 1318m, 1162m, 846m, null, 2078m, 1711m, null, null, 11.530m, 5.764m, null },
            kekka.SetteiKei);
        // 〔B〕: 302.0、135.4、341.6、304.6、217.4、細骨材計 863.6、542.5、452.4、粗骨材計 994.9、3.0124、1.4931
        Assert.Equal(new decimal?[] { 302.0m, null, null, 135.4m, 341.6m, 304.6m, 217.4m, 863.6m, 542.5m, 452.4m, null, 994.9m, 3.0124m, 1.4931m, null },
            kekka.TanniB);
        // 表面水率の平均: 2.4、3.2、4.9、0.6、1.2
        Assert.Equal(new decimal?[] { null, null, null, null, 2.4m, 3.2m, 4.9m, null, 0.6m, 1.2m, null, null, null, null, null },
            kekka.HyomensuiRitsuHeikin);
    }

    [Fact]
    public void サンプルの出荷実績に不合格が1件だけある()
    {
        var shukkaNoList = TanniryoCalc.GetShukkaNoList("2000-01-01", "2099-12-31", null, null);
        var fugokaku = shukkaNoList
            .Where(no => TanniryoCalc.Sakusei(no).Gohi.Any(g => g == false))
            .ToList();

        Assert.Single(fugokaku);
    }

    [Fact]
    public void 出荷Noの一覧は条件で絞り込み出荷No順()
    {
        var all = TanniryoCalc.GetShukkaNoList("2026-12-01", "2026-12-01", null, null);
        Assert.Equal(new[] { "901-02", "901-03" }, all);

        var hani = TanniryoCalc.GetShukkaNoList("2026-12-01", "2026-12-31", "901-03", "902-01");
        Assert.Equal(new[] { "901-03", "902-01" }, hani);
    }

    [Fact]
    public void 存在しない出荷Noは例外()
    {
        Assert.Throws<InvalidOperationException>(() => TanniryoCalc.Yomikomi("999-99"));
    }

    [Fact]
    public void サンプルのバッチ番号は出荷日ごとの通し番号で2件目の伝票は3バッチ目から()
    {
        // 設計書 9: 同じ日の1件目が 1、2 バッチ、2件目が 3、4 バッチ
        var dt = DbAccess.Query(
            "SELECT DISTINCT D.SHUKKA_NO, D.BATCH_NO FROM T_DOKAJU D " +
            "JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO WHERE J.SHUKKA_BI = '2026-12-01' ORDER BY D.BATCH_NO");

        var batch = dt.Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["SHUKKA_NO"]) + ":" + DbAccess.ToStr(r["BATCH_NO"])).ToArray();
        Assert.Equal(new[] { "901-02:1", "901-02:2", "901-03:3", "901-03:4" }, batch);
    }

    [Fact]
    public void サンプルのバッチ番号は同じ出荷日の中で伝票をまたいで重複しない()
    {
        long jufuku = (long)DbAccess.Scalar(
            "SELECT COUNT(*) FROM (SELECT J.SHUKKA_BI, D.BATCH_NO FROM T_DOKAJU D " +
            "JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO " +
            "GROUP BY J.SHUKKA_BI, D.BATCH_NO HAVING COUNT(DISTINCT D.SHUKKA_NO) > 1)")!;

        Assert.Equal(0L, jufuku);
        // 同じ日に伝票が2件以上ある日がある
        Assert.True((long)DbAccess.Scalar(
            "SELECT COUNT(*) FROM (SELECT SHUKKA_BI FROM T_JISSEKI GROUP BY SHUKKA_BI HAVING COUNT(*) >= 2)")! >= 1);
    }

    [Fact]
    public void サンプルの計量時刻は発時刻より前でバッチ番号順に進む()
    {
        var dt = DbAccess.Query(
            "SELECT D.SHUKKA_NO, D.BATCH_NO, MIN(D.KEIRYO_JIKOKU) AS JIKOKU_MIN, MAX(D.KEIRYO_JIKOKU) AS JIKOKU_MAX, " +
            "J.SHUKKA_BI, J.HATSU_JIKOKU FROM T_DOKAJU D JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO " +
            "GROUP BY D.SHUKKA_NO, D.BATCH_NO ORDER BY J.SHUKKA_BI, D.BATCH_NO");

        string maeBi = "";
        string maeJikoku = "";
        foreach (System.Data.DataRow r in dt.Rows)
        {
            string jikoku = DbAccess.ToStr(r["JIKOKU_MIN"]);
            string bi = DbAccess.ToStr(r["SHUKKA_BI"]);
            // 計量時刻はバッチ単位の値（同じバッチのビンはすべて同じ時刻）
            Assert.Equal(jikoku, DbAccess.ToStr(r["JIKOKU_MAX"]));
            Assert.True(NyuryokuCheck.IsTime(jikoku), jikoku);
            Assert.True(string.CompareOrdinal(jikoku, DbAccess.ToStr(r["HATSU_JIKOKU"])) < 0, r["SHUKKA_NO"] + " " + jikoku);
            if (bi == maeBi)
            {
                Assert.True(string.CompareOrdinal(maeJikoku, jikoku) < 0, bi + " " + maeJikoku + " → " + jikoku);
            }
            maeBi = bi;
            maeJikoku = jikoku;
        }
        // 設計書 9 の例: 発時刻 08:20 の 901-02 は 08:12、08:16
        Assert.Equal("08:12", DbAccess.ToStr(dt.Rows[0]["JIKOKU_MIN"]));
        Assert.Equal("08:16", DbAccess.ToStr(dt.Rows[1]["JIKOKU_MIN"]));
    }

    [Fact]
    public void 二件目の伝票は帳票でバッチ番号ではなく伝票の中の順番で何バッチ目かを出す()
    {
        // 901-03 のバッチ番号は 3、4
        var gyo = TanniryoCalc.Sakusei("901-03").ToInjiGyo();

        var settei = gyo.Where(g => g.Shubetsu == TanniryoGyoShubetsu.SetteiChi).Select(g => g.Shomidashi).ToArray();
        var keiryo = gyo.Where(g => g.Shubetsu == TanniryoGyoShubetsu.KeiryoChi).Select(g => g.Shomidashi).ToArray();
        var sui = gyo.Where(g => g.Shubetsu == TanniryoGyoShubetsu.HyomensuiRitsu).Select(g => g.Shomidashi).ToArray();
        Assert.Equal(new[] { "1バッチ目 練量 2.00", "2バッチ目 練量 1.50" }, settei);
        Assert.Equal(new[] { "1バッチ目", "2バッチ目" }, keiryo);
        Assert.Equal(new[] { "1バッチ目", "2バッチ目" }, sui);
        Assert.DoesNotContain(gyo, g => g.Shomidashi.Contains("3バッチ") || g.Shomidashi.Contains("4バッチ"));
    }
}

/// <summary>
/// 計量時刻の列がない、前の版の DB ファイルを起動時に直す
/// </summary>
[Collection("DB")]
public sealed class DbIkoTests : IDisposable
{
    private readonly string _dir;
    private readonly string _oldPath;

    public DbIkoTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaIkoTests_" + Guid.NewGuid().ToString("N"));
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

    [Fact]
    public void 計量時刻の列がない動荷重のテーブルには起動時に列を足し値は空欄のまま()
    {
        // 前の版の T_DOKAJU（KEIRYO_JIKOKU がない）とデータ
        DbAccess.Execute(
            "CREATE TABLE T_DOKAJU (SHUKKA_NO TEXT NOT NULL, BATCH_NO INTEGER NOT NULL, BIN_NO INTEGER NOT NULL, " +
            "NERI_RYO REAL, SETTEI_CHI REAL, KEIRYO_CHI REAL, HYOMENSUI_RITSU REAL, PRIMARY KEY (SHUKKA_NO, BATCH_NO, BIN_NO))");
        DbAccess.Execute("INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, NERI_RYO, SETTEI_CHI, KEIRYO_CHI) VALUES ('X-01', 1, 8, 2.0, 500, 501)");

        DbInit.Init();

        var dt = DbAccess.Query("SELECT SHUKKA_NO, KEIRYO_JIKOKU, SETTEI_CHI FROM T_DOKAJU");
        Assert.Single(dt.Rows);
        Assert.Equal("X-01", dt.Rows[0]["SHUKKA_NO"]);
        Assert.Equal(DBNull.Value, dt.Rows[0]["KEIRYO_JIKOKU"]);
        Assert.Equal(500m, DbAccess.ToDecimal(dt.Rows[0]["SETTEI_CHI"]));
        // もう一度起動しても列を足し直さない（エラーにならない）
        DbInit.Init();
        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_DOKAJU') WHERE name = 'KEIRYO_JIKOKU'"));
    }

    [Fact]
    public void 細骨材率の列がない配合のテーブルには起動時に列を足し値は空欄のまま()
    {
        // 前の版の M_HAIGO（SAIKOTSUZAI_RITSU がない）とデータ
        DbAccess.Execute(
            "CREATE TABLE M_HAIGO (HAIGO_NO TEXT NOT NULL PRIMARY KEY, YOBIKATA TEXT, YOBI_KYODO INTEGER, SLUMP INTEGER, " +
            "SAIDAI_SUNPO INTEGER, CEMENT_SHURUI TEXT, YOSEKI_WARIMASHI REAL, BIKO TEXT)");
        DbAccess.Execute("INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOSEKI_WARIMASHI) VALUES ('X001', '普通 21-8-20 N', 1.0)");

        DbInit.Init();
        DbInit.Init();

        var dt = DbAccess.Query("SELECT HAIGO_NO, SAIKOTSUZAI_RITSU FROM M_HAIGO");
        Assert.Single(dt.Rows);
        Assert.Equal(DBNull.Value, dt.Rows[0]["SAIKOTSUZAI_RITSU"]);
        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('M_HAIGO') WHERE name = 'SAIKOTSUZAI_RITSU'"));
    }

    [Fact]
    public void 工場名の設定がない前の版のDBには起動時に設定を足し初期値の架空工場を入れる()
    {
        // 前の版の M_SETTEI（KOJO_MEI がない）
        DbAccess.Execute("CREATE TABLE M_SETTEI (SETTEI_KEY TEXT NOT NULL PRIMARY KEY, SETTEI_CHI TEXT, BIKO TEXT)");
        DbAccess.Execute("INSERT INTO M_SETTEI (SETTEI_KEY, SETTEI_CHI) VALUES ('KAISHA_MEI', '既存の会社')");

        DbInit.Init();
        DbInit.Init();

        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM M_SETTEI WHERE SETTEI_KEY = 'KOJO_MEI'"));
        // 設計書 7-2: 初期値「架空工場」（移行した DB でも納入書の工場名を空欄にしない）
        Assert.Equal("架空工場", Settei.KojoMei);
        Assert.Equal("既存の会社", Settei.KaishaMei);
    }

    [Theory]
    [InlineData("本社工場")]
    [InlineData("")]
    public void 工場名の設定がすでにあるDBは起動しても値を変えない(string chi)
    {
        DbAccess.Execute("CREATE TABLE M_SETTEI (SETTEI_KEY TEXT NOT NULL PRIMARY KEY, SETTEI_CHI TEXT, BIKO TEXT)");
        DbAccess.Execute("INSERT INTO M_SETTEI (SETTEI_KEY, SETTEI_CHI) VALUES ('KOJO_MEI', @CHI)", DbAccess.P("@CHI", chi));

        DbInit.Init();

        Assert.Equal(chi, Settei.KojoMei);
    }

    [Fact]
    public void 新しく作るDBには工場名の初期値と配合の細骨材率が入る()
    {
        DbInit.Init();

        Assert.Equal("架空工場", Settei.KojoMei);
        var dt = DbAccess.Query("SELECT HAIGO_NO, SAIKOTSUZAI_RITSU FROM M_HAIGO ORDER BY HAIGO_NO");
        Assert.Equal(3, dt.Rows.Count);
        Assert.All(dt.Rows.Cast<System.Data.DataRow>(), r => Assert.NotNull(DbAccess.ToDecimal(r["SAIKOTSUZAI_RITSU"])));
        Assert.Equal(47.0m, DbAccess.ToDecimal(dt.Rows[0]["SAIKOTSUZAI_RITSU"]));
    }
}
