using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// DB の初期化。DB ファイルがなければ、テーブルを作ってサンプルデータを入れる
/// </summary>
public static class DbInit
{
    /// <summary>
    /// 起動時に呼ぶ。DB ファイルがなければ作る。すでにあれば何もしない（テーブルがなければ作る）
    /// </summary>
    public static void Init()
    {
        bool isNew = !File.Exists(DbAccess.DbPath);
        try
        {
            DbAccess.RunInTransaction((cn, tran) =>
            {
                CreateTables(cn, tran);
                if (isNew)
                {
                    InsertSampleData(cn, tran);
                }
            });
        }
        catch
        {
            // 作りかけの DB ファイルを残すと、次の起動でサンプルデータが入らないので消す
            if (isNew && File.Exists(DbAccess.DbPath))
            {
                File.Delete(DbAccess.DbPath);
            }
            throw;
        }
    }

    // ============================================================
    // テーブル作成
    // ============================================================

    private static readonly string[] CreateSql =
    {
        // 契約マスタ（現場情報）
        @"CREATE TABLE IF NOT EXISTS M_KEIYAKU (
            KEIYAKU_CD   TEXT NOT NULL PRIMARY KEY,
            SEKOSHA_MEI  TEXT,
            GENBA_MEI    TEXT,
            GENBA_JUSHO  TEXT,
            TEL          TEXT,
            BIKO         TEXT
        )",
        // 配合情報
        @"CREATE TABLE IF NOT EXISTS M_HAIGO (
            HAIGO_NO          TEXT NOT NULL PRIMARY KEY,
            YOBIKATA          TEXT,
            YOBI_KYODO        INTEGER,
            SLUMP             INTEGER,
            SAIDAI_SUNPO      INTEGER,
            CEMENT_SHURUI     TEXT,
            YOSEKI_WARIMASHI  REAL,
            BIKO              TEXT,
            SAIKOTSUZAI_RITSU REAL
        )",
        // 計量ビンマスタ
        @"CREATE TABLE IF NOT EXISTS M_BIN (
            BIN_NO       INTEGER NOT NULL PRIMARY KEY,
            ZAIRYO_KBN   INTEGER NOT NULL,
            ZAIRYO_MEI   TEXT,
            KEIRYO_KETA  INTEGER NOT NULL DEFAULT 0,
            TANNI_KETA   INTEGER NOT NULL DEFAULT 1,
            SHIYO_FLG    INTEGER NOT NULL DEFAULT 1
        )",
        // 配合表単位量マスタ
        @"CREATE TABLE IF NOT EXISTS M_HAIGO_TANNI (
            HAIGO_NO       TEXT NOT NULL,
            BIN_NO         INTEGER NOT NULL,
            TANNI_RYO      REAL,
            KONGO_HIRITSU  REAL,
            PRIMARY KEY (HAIGO_NO, BIN_NO)
        )",
        // 出荷予定
        @"CREATE TABLE IF NOT EXISTS T_YOTEI (
            YOTEI_NO       INTEGER PRIMARY KEY AUTOINCREMENT,
            SHUKKA_BI      TEXT,
            KEIYAKU_CD     TEXT,
            HAIGO_NO       TEXT,
            YOTEI_SURYO    REAL,
            KAISHI_JIKOKU  TEXT,
            BIKO           TEXT
        )",
        // 出荷実績
        @"CREATE TABLE IF NOT EXISTS T_JISSEKI (
            SHUKKA_NO     TEXT NOT NULL PRIMARY KEY,
            SHUKKA_BI     TEXT,
            YOTEI_NO      INTEGER,
            KEIYAKU_CD    TEXT,
            HAIGO_NO      TEXT,
            SHA_BAN       TEXT,
            SEIZO_RYO     REAL,
            RUIKEI_DAISU  INTEGER,
            HATSU_JIKOKU  TEXT
        )",
        // 動荷重（表面水含む）。BATCH_NO はその出荷日の累計計量回数（1日の通し番号）。
        // KEIRYO_JIKOKU と NERI_RYO はバッチ単位の値（同じバッチのビンの行にはすべて同じ値を入れる）
        @"CREATE TABLE IF NOT EXISTS T_DOKAJU (
            SHUKKA_NO        TEXT NOT NULL,
            BATCH_NO         INTEGER NOT NULL,
            BIN_NO           INTEGER NOT NULL,
            KEIRYO_JIKOKU    TEXT,
            NERI_RYO         REAL,
            SETTEI_CHI       REAL,
            KEIRYO_CHI       REAL,
            HYOMENSUI_RITSU  REAL,
            PRIMARY KEY (SHUKKA_NO, BATCH_NO, BIN_NO)
        )",
        // 設定
        @"CREATE TABLE IF NOT EXISTS M_SETTEI (
            SETTEI_KEY  TEXT NOT NULL PRIMARY KEY,
            SETTEI_CHI  TEXT,
            BIKO        TEXT
        )",
    };

    private static void CreateTables(SqliteConnection cn, SqliteTransaction tran)
    {
        foreach (string sql in CreateSql)
        {
            DbAccess.Execute(cn, tran, sql);
        }
        AddRetsuIfNashi(cn, tran, "T_DOKAJU", "KEIRYO_JIKOKU", "TEXT");
        AddRetsuIfNashi(cn, tran, "M_HAIGO", "SAIKOTSUZAI_RITSU", "REAL");
        AddSetteiIfNashi(cn, tran, Settei.KEY_KOJO_MEI, KOJO_MEI_SHOKICHI, "帳票（納入書）の工場名");
    }

    /// <summary>工場名（KOJO_MEI）の初期値（設計書 7-2）</summary>
    private const string KOJO_MEI_SHOKICHI = "架空工場";

    /// <summary>
    /// 前の版で作った DB ファイルに、後から足した設定がなければ初期値で足す。
    /// すでにある設定（空欄にしてあるものも）は変えない
    /// </summary>
    private static void AddSetteiIfNashi(SqliteConnection cn, SqliteTransaction tran, string key, string shokichi, string biko)
    {
        DbAccess.Execute(cn, tran,
            "INSERT OR IGNORE INTO M_SETTEI (SETTEI_KEY, SETTEI_CHI, BIKO) VALUES (@KEY, @CHI, @BIKO)",
            DbAccess.P("@KEY", key), DbAccess.P("@CHI", shokichi), DbAccess.P("@BIKO", biko));
    }

    /// <summary>
    /// 前の版で作った DB ファイルに、後から足した列がなければ足す（値は空欄のまま）。
    /// テーブル名・列名・型はこのクラスの中の固定の文字列だけを渡すこと（利用者の入力は渡さない）
    /// </summary>
    private static void AddRetsuIfNashi(SqliteConnection cn, SqliteTransaction tran, string table, string retsu, string kata)
    {
        object? count = DbAccess.Scalar(cn, tran,
            "SELECT COUNT(*) FROM pragma_table_info(@TABLE) WHERE name = @RETSU",
            DbAccess.P("@TABLE", table), DbAccess.P("@RETSU", retsu));
        if (Convert.ToInt64(count, System.Globalization.CultureInfo.InvariantCulture) > 0)
        {
            return;
        }
        // ALTER TABLE はテーブル名・列名をパラメータにできない（固定の文字列なので連結してよい）
        DbAccess.Execute(cn, tran, "ALTER TABLE " + table + " ADD COLUMN " + retsu + " " + kata);
    }

    // ============================================================
    // サンプルデータ（すべて架空）
    // ============================================================

    private static void InsertSampleData(SqliteConnection cn, SqliteTransaction tran)
    {
        InsertSettei(cn, tran);
        InsertBin(cn, tran);
        InsertKeiyaku(cn, tran);
        InsertHaigo(cn, tran);
        InsertYotei(cn, tran);
        InsertJisseki(cn, tran);
        InsertDokaju(cn, tran);
    }

    private static void InsertSettei(SqliteConnection cn, SqliteTransaction tran)
    {
        var rows = new (string Key, string Chi, string Biko)[]
        {
            ("KAISHA_MEI", "架空生コンクリート株式会社", "帳票の会社名"),
            (Settei.KEY_KOJO_MEI, KOJO_MEI_SHOKICHI, "帳票（納入書）の工場名"),
            ("HANTEI_KIJUN_1", "1", "セメントの合否判定基準（±%）"),
            ("HANTEI_KIJUN_2", "2", "混和材の合否判定基準（±%）"),
            ("HANTEI_KIJUN_3", "1", "水の合否判定基準（±%）"),
            ("HANTEI_KIJUN_4", "3", "細骨材の合否判定基準（±%）"),
            ("HANTEI_KIJUN_5", "3", "粗骨材の合否判定基準（±%）"),
            ("HANTEI_KIJUN_6", "3", "混和剤の合否判定基準（±%）"),
            ("GOSA_INJI_KETA", "0", "差（%）の小数桁"),
        };
        foreach (var r in rows)
        {
            // 起動時の AddSetteiIfNashi が先に足した設定も、新しく作る DB ではこの値にする
            DbAccess.Execute(cn, tran,
                "INSERT OR REPLACE INTO M_SETTEI (SETTEI_KEY, SETTEI_CHI, BIKO) VALUES (@KEY, @CHI, @BIKO)",
                DbAccess.P("@KEY", r.Key), DbAccess.P("@CHI", r.Chi), DbAccess.P("@BIKO", r.Biko));
        }
    }

    private static void InsertBin(SqliteConnection cn, SqliteTransaction tran)
    {
        // ビン番号は貯蔵ビンの並び（配合表の順とは別）。帳票の列は材料区分で決まる
        var rows = new (int No, string Mei, int Kbn, int KeiryoKeta, int TanniKeta)[]
        {
            (1, "粗骨材①", 5, 0, 1),
            (2, "粗骨材②", 5, 0, 1),
            (3, "粗骨材③", 5, 0, 1),
            (4, "細骨材①", 4, 0, 1),
            (5, "細骨材②", 4, 0, 1),
            (6, "細骨材③", 4, 0, 1),
            (7, "水", 3, 0, 1),
            (8, "セメント", 1, 0, 1),
            (9, "混和材①", 2, 0, 1),
            (10, "混和材②", 2, 0, 1),
            (11, "混和剤①", 6, 3, 4),
            (12, "混和剤②", 6, 3, 4),
            (13, "混和剤③", 6, 3, 4),
        };
        foreach (var r in rows)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_BIN (BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, TANNI_KETA, SHIYO_FLG) " +
                "VALUES (@BIN_NO, @ZAIRYO_KBN, @ZAIRYO_MEI, @KEIRYO_KETA, @TANNI_KETA, 1)",
                DbAccess.P("@BIN_NO", r.No), DbAccess.P("@ZAIRYO_KBN", r.Kbn), DbAccess.P("@ZAIRYO_MEI", r.Mei),
                DbAccess.P("@KEIRYO_KETA", r.KeiryoKeta), DbAccess.P("@TANNI_KETA", r.TanniKeta));
        }
    }

    private static void InsertKeiyaku(SqliteConnection cn, SqliteTransaction tran)
    {
        var rows = new (string Cd, string Sekosha, string Genba, string Jusho, string Tel, string Biko)[]
        {
            ("K001", "架空開発株式会社", "架空中央倉庫新築工事", "架空県架空市港町5-6-7", "000-777-8888", ""),
            ("K002", "見本工務店", "見本橋梁補修工事", "架空県見本町大字見本45", "000-333-4444", "午前のみ受入"),
            ("K003", "試験土木株式会社", "試験川護岸工事", "架空県試験市川端7-8", "000-555-6666", ""),
        };
        foreach (var r in rows)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_KEIYAKU (KEIYAKU_CD, SEKOSHA_MEI, GENBA_MEI, GENBA_JUSHO, TEL, BIKO) " +
                "VALUES (@CD, @SEKOSHA, @GENBA, @JUSHO, @TEL, @BIKO)",
                DbAccess.P("@CD", r.Cd), DbAccess.P("@SEKOSHA", r.Sekosha), DbAccess.P("@GENBA", r.Genba),
                DbAccess.P("@JUSHO", r.Jusho), DbAccess.P("@TEL", r.Tel), DbAccess.P("@BIKO", r.Biko));
        }
    }

    private static void InsertHaigo(SqliteConnection cn, SqliteTransaction tran)
    {
        var haigo = new (string No, string Yobikata, int Kyodo, int Slump, int Sunpo, string Cement, decimal Warimashi, decimal SaikotsuzaiRitsu)[]
        {
            ("A04163", "普通 21-15-20 N", 21, 15, 20, "普通ポルトランドセメント", 1.018m, 47.0m),
            ("A05301", "普通 30-15-20 N", 30, 15, 20, "普通ポルトランドセメント", 1.010m, 44.5m),
            ("B02418", "早強 24-12-20 H", 24, 12, 20, "早強ポルトランドセメント", 1.020m, 46.0m),
        };
        foreach (var h in haigo)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOBI_KYODO, SLUMP, SAIDAI_SUNPO, CEMENT_SHURUI, YOSEKI_WARIMASHI, BIKO, SAIKOTSUZAI_RITSU) " +
                "VALUES (@NO, @YOBIKATA, @KYODO, @SLUMP, @SUNPO, @CEMENT, @WARIMASHI, '', @SAIKOTSUZAI_RITSU)",
                DbAccess.P("@NO", h.No), DbAccess.P("@YOBIKATA", h.Yobikata), DbAccess.P("@KYODO", h.Kyodo),
                DbAccess.P("@SLUMP", h.Slump), DbAccess.P("@SUNPO", h.Sunpo), DbAccess.P("@CEMENT", h.Cement),
                DbAccess.P("@WARIMASHI", h.Warimashi), DbAccess.P("@SAIKOTSUZAI_RITSU", h.SaikotsuzaiRitsu));
        }

        // 配合計画値（単位量）と骨材の混合比率（配合表の順に並べている。ビン番号は M_BIN の並び）
        var tanni = new (string No, int Bin, decimal Ryo, decimal? Hiritsu)[]
        {
            ("A04163", 8, 302m, null), ("A04163", 7, 172m, null),
            ("A04163", 4, 337m, 40m), ("A04163", 5, 295m, 35m), ("A04163", 6, 211m, 25m),
            ("A04163", 1, 541m, 55m), ("A04163", 2, 443m, 45m),
            ("A04163", 11, 3.020m, null), ("A04163", 12, 1.510m, null),

            ("A05301", 8, 360m, null), ("A05301", 7, 172m, null),
            ("A05301", 4, 290m, 35m), ("A05301", 5, 290m, 35m), ("A05301", 6, 250m, 30m),
            ("A05301", 1, 470m, 50m), ("A05301", 2, 470m, 50m),
            ("A05301", 11, 3.240m, null), ("A05301", 12, 2.160m, null),

            ("B02418", 8, 380m, null), ("B02418", 9, 30m, null), ("B02418", 7, 175m, null),
            ("B02418", 4, 400m, 51m), ("B02418", 5, 380m, 49m),
            ("B02418", 1, 480m, 50m), ("B02418", 2, 480m, 50m),
            ("B02418", 11, 3.800m, null),
        };
        foreach (var t in tanni)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES (@NO, @BIN, @RYO, @HIRITSU)",
                DbAccess.P("@NO", t.No), DbAccess.P("@BIN", t.Bin), DbAccess.P("@RYO", t.Ryo), DbAccess.P("@HIRITSU", t.Hiritsu));
        }
    }

    private static void InsertYotei(SqliteConnection cn, SqliteTransaction tran)
    {
        var rows = new (string Bi, string Keiyaku, string Haigo, decimal Suryo, string Jikoku, string Biko)[]
        {
            ("2026-12-01", "K001", "A04163", 7.25m, "08:20", "基礎"),
            ("2026-12-02", "K002", "A05301", 3.00m, "09:00", ""),
            ("2026-12-02", "K003", "B02418", 2.00m, "10:00", "護岸基礎"),
            ("2026-12-04", "K001", "A04163", 10.50m, "08:00", "1階床"),
        };
        foreach (var r in rows)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_YOTEI (SHUKKA_BI, KEIYAKU_CD, HAIGO_NO, YOTEI_SURYO, KAISHI_JIKOKU, BIKO) " +
                "VALUES (@BI, @KEIYAKU, @HAIGO, @SURYO, @JIKOKU, @BIKO)",
                DbAccess.P("@BI", r.Bi), DbAccess.P("@KEIYAKU", r.Keiyaku), DbAccess.P("@HAIGO", r.Haigo),
                DbAccess.P("@SURYO", r.Suryo), DbAccess.P("@JIKOKU", r.Jikoku), DbAccess.P("@BIKO", r.Biko));
        }
    }

    private static void InsertJisseki(SqliteConnection cn, SqliteTransaction tran)
    {
        var rows = new (string No, string Bi, int Yotei, string Keiyaku, string Haigo, string ShaBan, decimal Seizo, int Daisu, string Jikoku)[]
        {
            ("901-02", "2026-12-01", 1, "K001", "A04163", "318", 3.75m, 1, "08:20"),
            ("901-03", "2026-12-01", 1, "K001", "A04163", "526", 3.50m, 2, "08:42"),
            ("902-01", "2026-12-02", 2, "K002", "A05301", "615", 3.00m, 1, "09:10"),
            ("903-01", "2026-12-02", 3, "K003", "B02418", "208", 2.00m, 1, "10:05"),
        };
        foreach (var r in rows)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_JISSEKI (SHUKKA_NO, SHUKKA_BI, YOTEI_NO, KEIYAKU_CD, HAIGO_NO, SHA_BAN, SEIZO_RYO, RUIKEI_DAISU, HATSU_JIKOKU) " +
                "VALUES (@NO, @BI, @YOTEI, @KEIYAKU, @HAIGO, @SHABAN, @SEIZO, @DAISU, @JIKOKU)",
                DbAccess.P("@NO", r.No), DbAccess.P("@BI", r.Bi), DbAccess.P("@YOTEI", r.Yotei),
                DbAccess.P("@KEIYAKU", r.Keiyaku), DbAccess.P("@HAIGO", r.Haigo), DbAccess.P("@SHABAN", r.ShaBan),
                DbAccess.P("@SEIZO", r.Seizo), DbAccess.P("@DAISU", r.Daisu), DbAccess.P("@JIKOKU", r.Jikoku));
        }
    }

    private static void InsertDokaju(SqliteConnection cn, SqliteTransaction tran)
    {
        // 値は配合表の順（セメント、水、細骨材①②③、粗骨材①②、混和剤①②）。bins1 はそれぞれのビン番号。
        // バッチ番号は出荷日ごとの通し番号（12/01: 901-02 が 1、2、901-03 が 3、4。12/02: 902-01 が 1、2、903-01 が 3）
        // 901-02（設計書の1件目。テストの期待値に使う。変えないこと）
        int[] bins1 = { 8, 7, 4, 5, 6, 1, 2, 11, 12 };
        InsertBatch(cn, tran, "901-02", 1, "08:12", 2.00m, bins1,
            new[] { 615m, 272m, 704m, 621m, 452m, 1108m, 914m, 6.150m, 3.074m },
            new[] { 616m, 271m, 695m, 618m, 444m, 1105m, 921m, 6.100m, 3.040m },
            new decimal?[] { null, null, 2.6m, 3.4m, 5.1m, 0.6m, 1.3m, null, null });
        InsertBatch(cn, tran, "901-02", 2, "08:16", 1.75m, bins1,
            new[] { 538m, 246m, 614m, 541m, 394m, 970m, 797m, 5.380m, 2.690m },
            new[] { 537m, 246m, 609m, 545m, 386m, 966m, 806m, 5.400m, 2.660m },
            new decimal?[] { null, null, 2.2m, 3.0m, 4.7m, 0.6m, 1.0m, null, null });

        // 901-03（すべて合格）
        InsertBatch(cn, tran, "901-03", 3, "08:33", 2.00m, bins1,
            new[] { 615m, 273m, 703m, 620m, 451m, 1109m, 913m, 6.149m, 3.074m },
            new[] { 614m, 274m, 700m, 622m, 448m, 1112m, 910m, 6.140m, 3.080m },
            new decimal?[] { null, null, 2.5m, 3.3m, 5.0m, 0.7m, 1.2m, null, null });
        InsertBatch(cn, tran, "901-03", 4, "08:37", 1.50m, bins1,
            new[] { 461m, 208m, 526m, 464m, 338m, 832m, 684m, 4.612m, 2.306m },
            new[] { 462m, 207m, 528m, 462m, 340m, 830m, 687m, 4.620m, 2.300m },
            new decimal?[] { null, null, 2.3m, 3.1m, 4.8m, 0.7m, 1.1m, null, null });

        // 902-01（水を計り過ぎて不合格になる）
        InsertBatch(cn, tran, "902-01", 1, "09:01", 1.50m, bins1,
            new[] { 545m, 220m, 452m, 452m, 395m, 716m, 716m, 4.910m, 3.270m },
            new[] { 546m, 226m, 450m, 455m, 392m, 712m, 720m, 4.900m, 3.280m },
            new decimal?[] { null, null, 2.5m, 3.0m, 4.0m, 1.0m, 1.2m, null, null });
        InsertBatch(cn, tran, "902-01", 2, "09:05", 1.50m, bins1,
            new[] { 545m, 220m, 452m, 452m, 395m, 716m, 716m, 4.910m, 3.270m },
            new[] { 544m, 227m, 455m, 449m, 398m, 718m, 714m, 4.920m, 3.260m },
            new decimal?[] { null, null, 2.5m, 3.0m, 4.0m, 1.0m, 1.2m, null, null });

        // 903-01（混和材①を使う配合。1バッチ。すべて合格）
        // 値はセメント、混和材①、水、細骨材①②、粗骨材①②、混和剤①の順
        int[] bins3 = { 8, 9, 7, 4, 5, 1, 2, 11 };
        InsertBatch(cn, tran, "903-01", 3, "09:58", 2.00m, bins3,
            new[] { 775m, 61m, 300m, 840m, 790m, 985m, 985m, 7.750m },
            new[] { 776m, 61m, 301m, 838m, 792m, 980m, 990m, 7.760m },
            new decimal?[] { null, null, null, 3.5m, 3.0m, 1.0m, 1.0m, null });
    }

    /// <summary>
    /// 1バッチ分を入れる。batchNo はその出荷日の通し番号（同じ日の2件目の伝票は 3 から）、
    /// keiryoJikoku はそのバッチの計量時刻（伝票の発時刻より前）
    /// </summary>
    private static void InsertBatch(SqliteConnection cn, SqliteTransaction tran, string shukkaNo, int batchNo, string keiryoJikoku,
        decimal neriRyo, int[] bins, decimal[] settei, decimal[] keiryo, decimal?[] hyomensui)
    {
        for (int i = 0; i < bins.Length; i++)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, KEIRYO_JIKOKU, NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU) " +
                "VALUES (@NO, @BATCH, @BIN, @JIKOKU, @NERI, @SETTEI, @KEIRYO, @HYOMENSUI)",
                DbAccess.P("@NO", shukkaNo), DbAccess.P("@BATCH", batchNo), DbAccess.P("@BIN", bins[i]),
                DbAccess.P("@JIKOKU", keiryoJikoku), DbAccess.P("@NERI", neriRyo), DbAccess.P("@SETTEI", settei[i]), DbAccess.P("@KEIRYO", keiryo[i]),
                DbAccess.P("@HYOMENSUI", hyomensui[i]));
        }
    }
}
