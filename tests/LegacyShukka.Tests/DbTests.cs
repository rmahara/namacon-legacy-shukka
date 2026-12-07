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
        // 設計書 9: 契約 6 件、配合 5 件、予定 15 件（1日3件×5日）、伝票 36 件、バッチ 66 件
        Assert.Equal(6L, DbAccess.Scalar("SELECT COUNT(*) FROM M_KEIYAKU"));
        Assert.Equal(5L, DbAccess.Scalar("SELECT COUNT(*) FROM M_HAIGO"));
        Assert.Equal(15L, DbAccess.Scalar("SELECT COUNT(*) FROM T_YOTEI"));
        Assert.Equal(36L, DbAccess.Scalar("SELECT COUNT(*) FROM T_JISSEKI"));
        Assert.Equal(66L, DbAccess.Scalar("SELECT COUNT(*) FROM (SELECT DISTINCT SHUKKA_NO, BATCH_NO FROM T_DOKAJU)"));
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

        Assert.Equal(6L, DbAccess.Scalar("SELECT COUNT(*) FROM M_KEIYAKU"));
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
        Assert.Equal(1.015m, kekka.Header.YosekiWarimashi);
        Assert.Equal("普通 21-15-20 N", kekka.Header.Yobikata);
        Assert.Equal(301.9m, kekka.TanniA[TestData.RETSU_CEMENT]);
        Assert.Equal(3.0187m, kekka.TanniA[TestData.RETSU_EKI1]);
        Assert.Equal(862.7m, kekka.TanniB[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.Equal(-1m, kekka.Sa[TestData.RETSU_EKI2]);
        Assert.Equal(36.3m, kekka.ModoshiRyo[TestData.RETSU_MIZU]);
        Assert.Equal(206.7m, kekka.ModoshiGo[TestData.RETSU_SAI3]);
        Assert.All(kekka.Gohi.Where(g => g.HasValue), g => Assert.True(g));
    }

    [Fact]
    public void ビンの初期データは貯蔵ビンの並びで材料名は実際の材料名()
    {
        var dt = DbAccess.Query("SELECT BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI FROM M_BIN ORDER BY BIN_NO");

        string[] mei = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["ZAIRYO_MEI"])).ToArray();
        Assert.Equal(new[]
        {
            "砕石2005", "砕石1505", "砕石4005", "陸砂", "砕砂", "山砂", "上水道水", "普通ポルトランド",
            "フライアッシュ", "高炉スラグ微粉末", "AE減水剤", "AE剤", "高性能AE減水剤",
        }, mei);
        int[] kbn = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToInt(r["ZAIRYO_KBN"]) ?? 0).ToArray();
        Assert.Equal(new[] { 5, 5, 5, 4, 4, 4, 3, 1, 2, 2, 6, 6, 6 }, kbn);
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
        // 設計書 9 の配合計画値: セメント 302、水 172.0、細骨材① 337、細骨材② 295、細骨材③ 211、粗骨材① 541、粗骨材② 443、混和剤① 3.02、混和剤② 1.51
        Assert.Equal(new decimal?[] { 302m, null, null, 172.0m, 337m, 295m, 211m, null, 541m, 443m, null, null, 3.02m, 1.51m, null },
            kekka.HaigoKeikakuChi);
        // 設定計: 1149、516.3、1314、1159、842、2072、1706、11.49、5.75
        Assert.Equal(new decimal?[] { 1149m, null, null, 516.3m, 1314m, 1159m, 842m, null, 2072m, 1706m, null, null, 11.49m, 5.75m, null },
            kekka.SetteiKei);
        // 〔B〕: 301.9、135.4、341.5、304.2、217.0、細骨材計 862.7、542.5、452.4、粗骨材計 994.9、3.0108、1.4949
        Assert.Equal(new decimal?[] { 301.9m, null, null, 135.4m, 341.5m, 304.2m, 217.0m, 862.7m, 542.5m, 452.4m, null, 994.9m, 3.0108m, 1.4949m, null },
            kekka.TanniB);
        // 表面水率の平均: 2.4、3.2、4.9、0.6、1.2
        Assert.Equal(new decimal?[] { null, null, null, null, 2.4m, 3.2m, 4.9m, null, 0.6m, 1.2m, null, null, null, null, null },
            kekka.HyomensuiRitsuHeikin);
    }

    [Fact]
    public void 出荷Noの一覧は条件で絞り込み出荷No順()
    {
        var all = TanniryoCalc.GetShukkaNoList("2026-12-01", "2026-12-01", null, null);
        Assert.Equal(new[] { "901-02", "901-03", "905-01", "905-02", "905-03", "906-01", "906-02" }, all);

        var hani = TanniryoCalc.GetShukkaNoList("2026-12-01", "2026-12-31", "901-03", "902-01");
        Assert.Equal(new[] { "901-03", "902-01" }, hani);
    }

    [Fact]
    public void 存在しない出荷Noは例外()
    {
        Assert.Throws<InvalidOperationException>(() => TanniryoCalc.Yomikomi("999-99"));
    }

    [Fact]
    public void 二件目の伝票は帳票で当日累計ではなくバッチ数で何バッチ目かを出す()
    {
        // 901-03 の当日累計バッチ数は 3、4、バッチ数は 1、2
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
    public void 当日累計の列がない前の版のDBは今の番号を当日累計にしてバッチ数を伝票ごとに番号順で振り直す()
    {
        // 前の版の T_DOKAJU（BATCH_NO が1日の通し番号。RUIKEI_BATCH_NO がない）。1バッチ2ビンずつ
        DbAccess.Execute(
            "CREATE TABLE T_DOKAJU (SHUKKA_NO TEXT NOT NULL, BATCH_NO INTEGER NOT NULL, BIN_NO INTEGER NOT NULL, KEIRYO_JIKOKU TEXT, " +
            "NERI_RYO REAL, SETTEI_CHI REAL, KEIRYO_CHI REAL, HYOMENSUI_RITSU REAL, PRIMARY KEY (SHUKKA_NO, BATCH_NO, BIN_NO))");
        // X-01: 1、2　X-02: 3、4　X-03: 6、9（間が空いている）　X-04: 2、3（振り直すと 1、2。途中で番号がぶつかる並び）
        var batch = new (string No, int Batch)[]
        {
            ("X-01", 1), ("X-01", 2), ("X-02", 3), ("X-02", 4), ("X-03", 9), ("X-03", 6), ("X-04", 3), ("X-04", 2),
        };
        foreach (var (no, b) in batch)
        {
            foreach (int bin in new[] { 7, 8 })
            {
                DbAccess.Execute("INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, NERI_RYO, SETTEI_CHI, KEIRYO_CHI) VALUES (@NO, @BATCH, @BIN, 2.0, @CHI, @CHI)",
                    DbAccess.P("@NO", no), DbAccess.P("@BATCH", b), DbAccess.P("@BIN", bin), DbAccess.P("@CHI", b * 100 + bin));
            }
        }

        DbInit.Init();
        // もう一度起動しても振り直さない
        DbInit.Init();

        var dt = DbAccess.Query(
            "SELECT DISTINCT SHUKKA_NO, BATCH_NO, RUIKEI_BATCH_NO, SETTEI_CHI FROM T_DOKAJU WHERE BIN_NO = 8 ORDER BY SHUKKA_NO, BATCH_NO");
        var gyo = dt.Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["SHUKKA_NO"]) + " " + DbAccess.ToStr(r["BATCH_NO"]) + " " + DbAccess.ToStr(r["RUIKEI_BATCH_NO"]) +
                         " " + DbAccess.ToDecimal(r["SETTEI_CHI"]))
            .ToArray();
        // 「伝票 バッチ数 当日累計 設定値（元の番号×100＋ビン）」。値は元のバッチのまま
        Assert.Equal(new[]
        {
            "X-01 1 1 108", "X-01 2 2 208", "X-02 1 3 308", "X-02 2 4 408",
            "X-03 1 6 608", "X-03 2 9 908", "X-04 1 2 208", "X-04 2 3 308",
        }, gyo);
        Assert.Equal(16L, DbAccess.Scalar("SELECT COUNT(*) FROM T_DOKAJU"));
        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_DOKAJU') WHERE name = 'RUIKEI_BATCH_NO'"));
    }

    [Fact]
    public void 新しく作るDBの動荷重には当日累計の列があり振り直しはしない()
    {
        DbInit.Init();

        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_DOKAJU') WHERE name = 'RUIKEI_BATCH_NO'"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM T_DOKAJU WHERE RUIKEI_BATCH_NO IS NULL"));
        // 901-02 はバッチ数 1、2（当日累計 1、2）
        Assert.Equal(2L, DbAccess.Scalar("SELECT COUNT(DISTINCT BATCH_NO) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = RUIKEI_BATCH_NO"));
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
        Assert.Equal(5, dt.Rows.Count);
        Assert.All(dt.Rows.Cast<System.Data.DataRow>(), r => Assert.NotNull(DbAccess.ToDecimal(r["SAIKOTSUZAI_RITSU"])));
        Assert.Equal(47.0m, DbAccess.ToDecimal(dt.Select("HAIGO_NO = 'A04163'")[0]["SAIKOTSUZAI_RITSU"]));
    }

    [Fact]
    public void ビン記号の列がない前の版のDBは材料区分と区分の中のビン番号順で記号を入れ材料名は変えない()
    {
        // 前の版の M_BIN（BIN_KIGO がない）。ビン番号の並びは区分ごとにばらばら
        DbAccess.Execute(
            "CREATE TABLE M_BIN (BIN_NO INTEGER NOT NULL PRIMARY KEY, ZAIRYO_KBN INTEGER NOT NULL, ZAIRYO_MEI TEXT NOT NULL, " +
            "KEIRYO_KETA INTEGER NOT NULL DEFAULT 0, TANNI_KETA INTEGER NOT NULL DEFAULT 1, SHIYO_FLG INTEGER NOT NULL DEFAULT 1)");
        var bins = new (int No, int Kbn)[] { (1, 5), (2, 4), (3, 5), (4, 3), (5, 1), (6, 4), (7, 6), (8, 2), (9, 6) };
        foreach (var (no, kbn) in bins)
        {
            DbAccess.Execute("INSERT INTO M_BIN (BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI) VALUES (@NO, @KBN, @MEI)",
                DbAccess.P("@NO", no), DbAccess.P("@KBN", kbn), DbAccess.P("@MEI", "材料" + no));
        }

        DbInit.Init();
        // もう一度起動しても記号を入れ直さない（直した記号を戻さない）
        DbAccess.Execute("UPDATE M_BIN SET BIN_KIGO = 'GX' WHERE BIN_NO = 1");
        DbInit.Init();

        var dt = DbAccess.Query("SELECT BIN_NO, BIN_KIGO, ZAIRYO_MEI, KEIRYO_KETA FROM M_BIN ORDER BY BIN_NO");
        var kigo = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["BIN_KIGO"])).ToArray();
        Assert.Equal(new[] { "GX", "S1", "G2", "W1", "C1", "S2", "AE1", "F1", "AE2" }, kigo);
        Assert.Equal("材料1", dt.Rows[0]["ZAIRYO_MEI"]);
        // 既存のビンの計量値の小数桁は利用者が決めた値なので変えない（水・混和剤も 0 のまま）
        Assert.All(dt.Rows.Cast<System.Data.DataRow>(), r => Assert.Equal(0, DbAccess.ToInt(r["KEIRYO_KETA"])));
        // 使用材料名の列とビンの比率の列はなくしたので足さない
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('M_BIN') WHERE name = 'SHIYO_ZAIRYO_MEI'"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('M_BIN') WHERE name = 'HIRITSU'"));
    }

    [Fact]
    public void 使用材料名とビンの比率の列がある前の版のDBも起動でき列は残して読まず材料名は変えない()
    {
        // 変更7の版の M_BIN（SHIYO_ZAIRYO_MEI と HIRITSU がある。材料名は「粗骨材①」の形）
        DbAccess.Execute(
            "CREATE TABLE M_BIN (BIN_NO INTEGER NOT NULL PRIMARY KEY, ZAIRYO_KBN INTEGER NOT NULL, ZAIRYO_MEI TEXT NOT NULL, " +
            "KEIRYO_KETA INTEGER NOT NULL DEFAULT 0, TANNI_KETA INTEGER NOT NULL DEFAULT 1, SHIYO_FLG INTEGER NOT NULL DEFAULT 1, " +
            "BIN_KIGO TEXT, HIRITSU REAL, SHIYO_ZAIRYO_MEI TEXT)");
        DbAccess.Execute("INSERT INTO M_BIN (BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, BIN_KIGO, HIRITSU, SHIYO_ZAIRYO_MEI) VALUES (1, 5, '粗骨材①', 'G1', 100, '砕石2005')");

        DbInit.Init();
        DbInit.Init();

        Assert.Equal("粗骨材①", DbAccess.Scalar("SELECT ZAIRYO_MEI FROM M_BIN WHERE BIN_NO = 1"));
        Assert.Equal("砕石2005", DbAccess.Scalar("SELECT SHIYO_ZAIRYO_MEI FROM M_BIN WHERE BIN_NO = 1"));
        // 計量ビンマスタの一覧と登録も使える（使用材料名とビンの比率は読まない）
        var ichiran = LegacyShukka.Master.FrmBin.GetIchiran();
        Assert.False(ichiran.Columns.Contains("SHIYO_ZAIRYO_MEI"));
        Assert.False(ichiran.Columns.Contains("HIRITSU"));
        LegacyShukka.Master.FrmBin.SaveBin(new LegacyShukka.Master.FrmBin.BinData
        {
            BinNo = 1, ZairyoKbn = 5, ZairyoMei = "砕石2005", KeiryoKeta = 0, TanniKeta = 1, IsShiyo = true, BinKigo = "G1",
        }, false);
        Assert.Equal("砕石2005", DbAccess.Scalar("SELECT ZAIRYO_MEI FROM M_BIN WHERE BIN_NO = 1"));
        // 残した比率の列は書き換えない
        Assert.Equal(100m, DbAccess.ToDecimal(DbAccess.Scalar("SELECT HIRITSU FROM M_BIN WHERE BIN_NO = 1")));
    }

    [Fact]
    public void 入力した単位量の列がない前の版のDBは配合表単位量を入力した単位量に写す()
    {
        // 前の版の M_HAIGO_TANNI（HAIGO_RYO がない）
        DbAccess.Execute(
            "CREATE TABLE M_HAIGO_TANNI (HAIGO_NO TEXT NOT NULL, BIN_NO INTEGER NOT NULL, TANNI_RYO REAL, KONGO_HIRITSU REAL, " +
            "PRIMARY KEY (HAIGO_NO, BIN_NO))");
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 8, 300, NULL)");
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 4, 420.5, 50)");

        DbInit.Init();
        DbAccess.Execute("UPDATE M_HAIGO_TANNI SET HAIGO_RYO = 1 WHERE BIN_NO = 8");
        DbInit.Init();

        var dt = DbAccess.Query("SELECT BIN_NO, HAIGO_RYO, TANNI_RYO, KONGO_HIRITSU FROM M_HAIGO_TANNI ORDER BY BIN_NO");
        Assert.Equal(420.5m, DbAccess.ToDecimal(dt.Rows[0]["HAIGO_RYO"]));
        Assert.Equal(420.5m, DbAccess.ToDecimal(dt.Rows[0]["TANNI_RYO"]));
        Assert.Equal(50m, DbAccess.ToDecimal(dt.Rows[0]["KONGO_HIRITSU"]));
        // 2回目の起動では写し直さない
        Assert.Equal(1m, DbAccess.ToDecimal(dt.Rows[1]["HAIGO_RYO"]));
        Assert.Equal(300m, DbAccess.ToDecimal(dt.Rows[1]["TANNI_RYO"]));
    }

    [Fact]
    public void 新しく作るDBのビンには記号が入り比率と使用材料名の列はない()
    {
        DbInit.Init();

        var dt = DbAccess.Query("SELECT BIN_NO, BIN_KIGO, ZAIRYO_MEI FROM M_BIN ORDER BY BIN_NO");
        var kigo = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["BIN_KIGO"])).ToArray();
        Assert.Equal(new[] { "G1", "G2", "G3", "S1", "S2", "S3", "W1", "C1", "F1", "F2", "AE1", "AE2", "AE3" }, kigo);
        Assert.Equal("陸砂", DbAccess.ToStr(dt.Rows[3]["ZAIRYO_MEI"]));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('M_BIN') WHERE name = 'SHIYO_ZAIRYO_MEI'"));
        // 骨材の比率は配合ごとに持つ（M_HAIGO_TANNI.KONGO_HIRITSU）ので、ビンには比率の列を作らない
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('M_BIN') WHERE name = 'HIRITSU'"));
    }

    [Fact]
    public void 新しく作るDBのビンの計量値の小数桁は水1桁混和剤2桁ほかは0桁()
    {
        DbInit.Init();

        var dt = DbAccess.Query("SELECT BIN_KIGO, KEIRYO_KETA FROM M_BIN ORDER BY BIN_NO");
        var keta = dt.Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["BIN_KIGO"]) + " " + DbAccess.ToInt(r["KEIRYO_KETA"])).ToArray();
        Assert.Equal(new[]
        {
            "G1 0", "G2 0", "G3 0", "S1 0", "S2 0", "S3 0", "W1 1", "C1 0", "F1 0", "F2 0", "AE1 2", "AE2 2", "AE3 2",
        }, keta);
    }
}
