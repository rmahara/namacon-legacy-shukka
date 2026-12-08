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
        Assert.Equal(66L, DbAccess.Scalar("SELECT COUNT(*) FROM (SELECT DISTINCT SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, BATCH_NO FROM T_DOKAJU)"));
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
    public void 複合主キーの一部の列だけを読んでも行をまとめない()
    {
        // T_YOTEI の主キーは 出荷日＋出荷No＋枝番。出荷日だけを読んでも、予定の件数だけ行がある
        var dt = DbAccess.Query("SELECT SHUKKA_BI FROM T_YOTEI WHERE SHUKKA_BI = '2026-12-01'");

        Assert.Equal(3, dt.Rows.Count);
        Assert.Empty(dt.PrimaryKey);
    }

    [Fact]
    public void 同じ名前の列は後ろに番号を付けて読む()
    {
        var dt = DbAccess.Query("SELECT Y.SHUKKA_BI, J.SHUKKA_BI FROM T_YOTEI Y JOIN T_JISSEKI J ON " + YoteiKey.On("Y", "J") + " LIMIT 1");

        Assert.Equal(new[] { "SHUKKA_BI", "SHUKKA_BI1" }, dt.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName));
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
        var kekka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-01-01"));

        Assert.Equal("2026-12-01", kekka.Header.ShukkaBi);
        Assert.Equal("318", kekka.Header.ShaBan);
        Assert.Equal(3.75m, kekka.Header.SeizoRyo);
        Assert.Equal(1.015m, kekka.Header.YosekiWarimashi);
        Assert.Equal("普通 21-15-20 N", kekka.Header.Yobikata);
        Assert.Equal(302.4m, kekka.TanniA[TestData.RETSU_CEMENT]);
        Assert.Equal(3.024m, kekka.TanniA[TestData.RETSU_EKI1]);
        Assert.Equal(862.7m, kekka.TanniB[TanniryoCalc.RETSU_SAIKOTSUZAI_KEI]);
        Assert.Equal(-1m, kekka.Sa[TestData.RETSU_EKI2]);
        Assert.Equal(136.72m, kekka.TanniA[TestData.RETSU_MIZU]);
        Assert.Equal(207m, kekka.GyakusanHaigoChi[TestData.RETSU_SAI3]);
        Assert.Equal(171.5m, kekka.GyakusanHaigoChi[TestData.RETSU_MIZU]);
        Assert.All(kekka.Gohi.Where(g => g.HasValue), g => Assert.True(g));
        // ヘッダーの出荷No（出荷No-枝番）・伝票No（何台目か）とバッチごとの計量時刻、列見出しのビン記号
        Assert.Equal("001-01", kekka.Header.ShukkaNo);
        Assert.Equal("1", kekka.Header.DenpyoNo);
        Assert.Equal(new[] { "08:12", "08:16" }, kekka.BatchJikoku);
        Assert.Equal(new[] { "C1", "W1", "S1", "S2", "S3", "G1", "G2", "AE1", "AE2" }, kekka.HyojiRetsu.Select(r => r.BinKigo));
    }

    [Fact]
    public void 帳票のヘッダーは出荷Noと伝票Noを分けて出し累計台数の欄は伝票Noにまとめる()
    {
        var kekka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-02-03"));

        var komoku = TanniryoPrint.GetHeaderKomoku(kekka).ToDictionary(k => k.Mei, k => k.Atai);

        Assert.Equal("001-02", komoku["出荷No"]);
        Assert.Equal("3", komoku["伝票No"]);
        // 累計台数は伝票No と同じ値なので、別の欄には出さない。当日伝票累計台数も帳票には出さない
        Assert.DoesNotContain("累計台数", komoku.Keys);
        Assert.DoesNotContain(komoku.Keys, k => k.Contains("当日", StringComparison.Ordinal));
    }

    [Fact]
    public void 出荷指示配合値はT_YOTEI_SHIJIから読み行がないビンは配合計画値()
    {
        // 12/01 の予定 001-01（伝票 001-01-01）は水 173.0、細骨材① 335 を指示している
        var kekka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-01-01"));
        Assert.Equal(173.0m, kekka.ShukkaShijiChi[TestData.RETSU_MIZU]);
        Assert.Equal(335m, kekka.ShukkaShijiChi[TestData.RETSU_SAI1]);
        Assert.Equal(302m, kekka.ShukkaShijiChi[TestData.RETSU_CEMENT]);

        // 指示のない予定（12/02 の 002-01）は配合計画値のまま
        var hoka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-02", "002-01-02"));
        Assert.Equal(hoka.HaigoKeikakuChi, hoka.ShukkaShijiChi);
    }

    [Fact]
    public void 全部のサンプルの伝票で計算した設定値は動荷重の設定値と同じ()
    {
        // サンプルの設定値は順算と同じ計算で作ってある（帳票の「設定値」の行と〔A〕のもとの値が食い違わない）
        foreach (DenpyoKey key in TanniryoCalc.GetDenpyoList("2026-01-01", "2026-12-31", null, null))
        {
            var kekka = TanniryoCalc.Sakusei(key);
            foreach (var b in kekka.SetteiChi)
            {
                Assert.Equal(b.Atai, kekka.JunsanSetteiChi.Single(j => j.BatchNo == b.BatchNo).Atai);
            }
        }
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
        var kekka = TanniryoCalc.Sakusei(TestData.Dk("2026-12-01", "001-01-01"));

        Assert.Equal(new[]
        {
            "セメント", "混和材①", "混和材②", "水", "細骨材①", "細骨材②", "細骨材③", "細骨材計",
            "粗骨材①", "粗骨材②", "粗骨材③", "粗骨材計", "混和剤①", "混和剤②", "混和剤③",
        }, kekka.Retsu.Select(r => r.Midashi));
        // 設計書 9 の配合計画値: セメント 302、水 172.0、細骨材① 337、細骨材② 295、細骨材③ 211、粗骨材① 541、粗骨材② 443、混和剤① 3.02、混和剤② 1.51
        Assert.Equal(new decimal?[] { 302m, null, null, 172.0m, 337m, 295m, 211m, null, 541m, 443m, null, null, 3.02m, 1.51m, null },
            kekka.HaigoKeikakuChi);
        // 〔A〕: 302.4、136.72、343.1、304.0、221.2、細骨材計 868.3、544.4、448.5、粗骨材計 992.9、3.024、1.508（設定計 ÷ 製造量 ÷ 容積割増）
        Assert.Equal(new decimal?[] { 302.4m, null, null, 136.72m, 343.1m, 304.0m, 221.2m, 868.3m, 544.4m, 448.5m, null, 992.9m, 3.024m, 1.508m, null },
            kekka.TanniA);
        // 〔B〕: 301.9、135.44、341.5、304.2、217.0、細骨材計 862.7、542.5、452.4、粗骨材計 994.9、3.011、1.495（桁はビンの計量値の小数桁＋1）
        Assert.Equal(new decimal?[] { 301.9m, null, null, 135.44m, 341.5m, 304.2m, 217.0m, 862.7m, 542.5m, 452.4m, null, 994.9m, 3.011m, 1.495m, null },
            kekka.TanniB);
        // 1バッチ目の表面水率: 2.6、3.4、5.1、0.6、1.3
        Assert.Equal(new decimal?[] { null, null, null, null, 2.6m, 3.4m, 5.1m, null, 0.6m, 1.3m, null, null, null, null, null },
            kekka.HyomensuiRitsu[0].Atai);
    }

    [Fact]
    public void 伝票の一覧は条件で絞り込み出荷日と出荷No枝番伝票Noの順()
    {
        static string[] Bangou(IEnumerable<DenpyoKey> list) => list.Select(k => k.ShukkaBi + " " + k.Bangou).ToArray();

        var all = TanniryoCalc.GetDenpyoList("2026-12-01", "2026-12-01", null, null);
        Assert.Equal(new[]
        {
            "2026-12-01 001-01-01", "2026-12-01 001-01-02", "2026-12-01 001-02-01", "2026-12-01 001-02-02",
            "2026-12-01 001-02-03", "2026-12-01 002-01-01", "2026-12-01 002-01-02",
        }, Bangou(all));

        // 出荷No の範囲は出荷日ごとにあてはめる。001-02 は 001-02-01〜001-02-03、002 は 002-01・002-02 の伝票を全部含む
        var hani = TanniryoCalc.GetDenpyoList("2026-12-03", "2026-12-04", "001-02", "002");
        Assert.Equal(new[]
        {
            "2026-12-03 002-01-01", "2026-12-03 002-01-02", "2026-12-03 002-02-01", "2026-12-03 002-02-02",
            "2026-12-04 002-01-01", "2026-12-04 002-01-02", "2026-12-04 002-01-03",
        }, Bangou(hani));

        var ippon = TanniryoCalc.GetDenpyoList("2026-12-01", "2026-12-31", "001-01-02", "001-01-02");
        Assert.Equal(new[] { "2026-12-01 001-01-02", "2026-12-02 001-01-02", "2026-12-03 001-01-02", "2026-12-04 001-01-02", "2026-12-07 001-01-02" },
            Bangou(ippon));
    }

    [Fact]
    public void 存在しない伝票は例外()
    {
        Assert.Throws<InvalidOperationException>(() => TanniryoCalc.Yomikomi(TestData.Dk("2026-12-01", "009-01-01")));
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
        // 動荷重はキーの移行で伝票（X-01 → 2026-01-05 の 001-01-01）に付け直す
        MaeNoDb.CreateYoteiToJisseki("2026-01-05", "X-01");

        DbInit.Init();

        var dt = DbAccess.Query("SELECT " + MaeNoDb.DENPYO_NO + " AS DENPYO_NO, KEIRYO_JIKOKU, SETTEI_CHI FROM T_DOKAJU");
        Assert.Single(dt.Rows);
        Assert.Equal("001-01-01", dt.Rows[0]["DENPYO_NO"]);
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
        // キーの移行で X-01〜X-04 は 2026-01-05 の 001-01-01〜001-01-04 になる
        MaeNoDb.CreateYoteiToJisseki("2026-01-05", "X-01", "X-02", "X-03", "X-04");

        DbInit.Init();
        // もう一度起動しても振り直さない
        DbInit.Init();

        var dt = DbAccess.Query(
            "SELECT DISTINCT " + MaeNoDb.DENPYO_NO + " AS DENPYO_NO, BATCH_NO, RUIKEI_BATCH_NO, SETTEI_CHI FROM T_DOKAJU WHERE BIN_NO = 8 " +
            "ORDER BY DENPYO_NO, BATCH_NO");
        var gyo = dt.Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["DENPYO_NO"]) + " " + DbAccess.ToStr(r["BATCH_NO"]) + " " + DbAccess.ToStr(r["RUIKEI_BATCH_NO"]) +
                         " " + DbAccess.ToDecimal(r["SETTEI_CHI"]))
            .ToArray();
        // 「伝票 バッチ数 当日累計 設定値（元の番号×100＋ビン）」。値は元のバッチのまま
        Assert.Equal(new[]
        {
            "001-01-01 1 1 108", "001-01-01 2 2 208", "001-01-02 1 3 308", "001-01-02 2 4 408",
            "001-01-03 1 6 608", "001-01-03 2 9 908", "001-01-04 1 2 208", "001-01-04 2 3 308",
        }, gyo);
        Assert.Equal(16L, DbAccess.Scalar("SELECT COUNT(*) FROM T_DOKAJU"));
        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_DOKAJU') WHERE name = 'RUIKEI_BATCH_NO'"));
    }

    /// <summary>当日伝票累計台数の列がない前の版の T_JISSEKI（キーは今のもの）を作り、伝票を入れる</summary>
    private static void MakeTojitsuNashiJisseki(params (string Bi, int No, int Eda, int Daisu, string? Jikoku)[] denpyo)
    {
        DbAccess.Execute(
            "CREATE TABLE T_JISSEKI (SHUKKA_BI TEXT NOT NULL, SHUKKA_NO INTEGER NOT NULL, EDABAN INTEGER NOT NULL, RUIKEI_DAISU INTEGER NOT NULL, " +
            "KEIYAKU_CD TEXT, HAIGO_NO TEXT, SHA_BAN TEXT, SEIZO_RYO TEXT, HATSU_JIKOKU TEXT, PRIMARY KEY (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU))");
        foreach (var d in denpyo)
        {
            DbAccess.Execute(
                "INSERT INTO T_JISSEKI (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, SHA_BAN, SEIZO_RYO, HATSU_JIKOKU) " +
                "VALUES (@BI, @NO, @EDA, @DAISU, '1', '3.00', @JIKOKU)",
                DbAccess.P("@BI", d.Bi), DbAccess.P("@NO", d.No), DbAccess.P("@EDA", d.Eda), DbAccess.P("@DAISU", d.Daisu),
                DbAccess.P("@JIKOKU", d.Jikoku));
        }
    }

    /// <summary>伝票ごとの「出荷日 出荷No-枝番-累計台数 当日伝票累計台数」（出荷日・当日伝票累計台数の順）</summary>
    private static string[] GetTojitsu()
    {
        return DbAccess.Query("SELECT SHUKKA_BI, " + MaeNoDb.DENPYO_NO + " AS DENPYO_NO, TOJITSU_RUIKEI_DAISU FROM T_JISSEKI " +
                "ORDER BY SHUKKA_BI, TOJITSU_RUIKEI_DAISU").Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["SHUKKA_BI"]) + " " + DbAccess.ToStr(r["DENPYO_NO"]) + " " + DbAccess.ToStr(r["TOJITSU_RUIKEI_DAISU"]))
            .ToArray();
    }

    [Fact]
    public void 当日伝票累計台数の列がない前の版のDBは列を足し出荷日ごとに発時刻順で1から振る()
    {
        // 入れる順は発時刻の順ではない。002-01-01 と 001-01-02 は同じ時刻（出荷No・枝番・累計台数の順）。発時刻が空欄の伝票は先頭
        MakeTojitsuNashiJisseki(
            ("2026-01-05", 2, 1, 1, "09:00"), ("2026-01-05", 1, 1, 1, "08:00"), ("2026-01-05", 1, 1, 2, "09:00"),
            ("2026-01-05", 1, 2, 1, null), ("2026-01-06", 1, 1, 1, "13:00"), ("2026-01-06", 1, 1, 2, "08:30"));

        DbInit.Init();
        // もう一度起動しても振り直さない（発時刻を直しても番号は変えない）
        DbAccess.Execute("UPDATE T_JISSEKI SET HATSU_JIKOKU = '23:59' WHERE " + TestData.DkWhere("2026-01-05", "001-01-01"));
        DbInit.Init();

        Assert.Equal(new[]
        {
            "2026-01-05 001-02-01 1", "2026-01-05 001-01-01 2", "2026-01-05 001-01-02 3", "2026-01-05 002-01-01 4",
            "2026-01-06 001-01-02 1", "2026-01-06 001-01-01 2",
        }, GetTojitsu());
    }

    [Fact]
    public void 当日伝票累計台数が空欄の伝票は起動時にその出荷日の最大の次から振る()
    {
        // 列を足す前の版の画面で登録した伝票（当日伝票累計台数が空欄）。振ってある番号は変えない
        DbInit.Init();
        DbAccess.Execute(
            "INSERT INTO T_JISSEKI (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, SHA_BAN, SEIZO_RYO, HATSU_JIKOKU) " +
            "VALUES ('2026-12-01', 1, 1, 3, '1', '3.00', '07:00')");

        DbInit.Init();

        // 12/01 は7件（1〜7）なので 8。発時刻が早くても前の伝票の番号は変えない
        Assert.Equal(8, DbAccess.ToInt(DbAccess.Scalar("SELECT TOJITSU_RUIKEI_DAISU FROM T_JISSEKI WHERE " + TestData.DkWhere("2026-12-01", "001-01-03"))));
        Assert.Equal(1, DbAccess.ToInt(DbAccess.Scalar("SELECT TOJITSU_RUIKEI_DAISU FROM T_JISSEKI WHERE " + TestData.DkWhere("2026-12-01", "001-01-01"))));
    }

    [Fact]
    public void 新しく作るDBの動荷重には当日累計の列があり振り直しはしない()
    {
        DbInit.Init();

        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM pragma_table_info('T_DOKAJU') WHERE name = 'RUIKEI_BATCH_NO'"));
        Assert.Equal(0L, DbAccess.Scalar("SELECT COUNT(*) FROM T_DOKAJU WHERE RUIKEI_BATCH_NO IS NULL"));
        // 12/01 の 001-01-01 はバッチ数 1、2（当日累計 1、2）
        Assert.Equal(2L, DbAccess.Scalar("SELECT COUNT(DISTINCT BATCH_NO) FROM T_DOKAJU WHERE " + TestData.DkWhere("2026-12-01", "001-01-01") +
            " AND BATCH_NO = RUIKEI_BATCH_NO"));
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
        // 使用材料名の列とビンの比率の列はなくしたので足さない（単位量の小数桁の列は前の版のまま残して読まない）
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
        Assert.False(ichiran.Columns.Contains("TANNI_KETA"));
        // 単位量の小数桁（NOT NULL の列）が残っていても、新しいビンを追加できる（列の既定値が入る）
        LegacyShukka.Master.FrmBin.SaveBin(new LegacyShukka.Master.FrmBin.BinData
        {
            BinNo = 2, ZairyoKbn = 5, ZairyoMei = "砕石1505", KeiryoKeta = 0, IsShiyo = true, BinKigo = "G2",
        }, true);
        Assert.Equal(1L, DbAccess.Scalar("SELECT TANNI_KETA FROM M_BIN WHERE BIN_NO = 2"));
        LegacyShukka.Master.FrmBin.SaveBin(new LegacyShukka.Master.FrmBin.BinData
        {
            BinNo = 1, ZairyoKbn = 5, ZairyoMei = "砕石2005", KeiryoKeta = 0, IsShiyo = true, BinKigo = "G1",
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
    public void 新しく作るDBのビンには記号と実際の材料名が入る()
    {
        DbInit.Init();

        var dt = DbAccess.Query("SELECT BIN_NO, BIN_KIGO, ZAIRYO_MEI FROM M_BIN ORDER BY BIN_NO");
        var kigo = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["BIN_KIGO"])).ToArray();
        Assert.Equal(new[] { "G1", "G2", "G3", "S1", "S2", "S3", "W1", "C1", "F1", "F2", "AE1", "AE2", "AE3" }, kigo);
        Assert.Equal("陸砂", DbAccess.ToStr(dt.Rows[3]["ZAIRYO_MEI"]));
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
