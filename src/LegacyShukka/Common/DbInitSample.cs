using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// サンプルデータ（すべて架空）。新しく DB ファイルを作ったときだけ入れる。
/// 出荷日は 2026-12-01〜12-04、12-07 の5日（平日）。出荷予定は1日3件、予定ごとに伝票2〜3件、伝票ごとに1〜2バッチ。
/// 値は表で持つ（乱数は使わないので、毎回同じ DB になる）。
/// 設定値 ＝ 単位量 × 練量 × 容積割増（1.015）、骨材は表面水の分を足し、水はその分を引いたもの。計量値は設定値から少しずらしてある
/// </summary>
public static partial class DbInit
{
    /// <summary>容積割増の初期値（新規入力の初期値とサンプルデータの全配合）</summary>
    public const decimal YOSEKI_WARIMASHI_SHOKICHI = 1.015m;

    /// <summary>動荷重のビンの並び（セメント、水、細骨材①②③、粗骨材①②、混和剤①②）</summary>
    private static readonly int[] BINS_KONWAZAI2 = { 8, 7, 4, 5, 6, 1, 2, 11, 12 };

    /// <summary>動荷重のビンの並び（セメント、混和材①、水、細骨材①②③、粗骨材①②、混和剤①）</summary>
    private static readonly int[] BINS_KONWAZAI_ZAI = { 8, 9, 7, 4, 5, 6, 1, 2, 11 };

    /// <summary>動荷重のビンの並び（セメント、水、細骨材①②③、粗骨材①②、混和剤①）</summary>
    private static readonly int[] BINS_KONWAZAI1 = { 8, 7, 4, 5, 6, 1, 2, 11 };

    private static void InsertSampleData(SqliteConnection cn, SqliteTransaction tran)
    {
        InsertSettei(cn, tran);
        InsertBin(cn, tran);
        InsertKeiyaku(cn, tran);
        InsertHaigo(cn, tran);
        InsertYotei(cn, tran);
        InsertJisseki(cn, tran);
        InsertDokaju1(cn, tran);
        InsertDokaju2(cn, tran);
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
        // ビン番号は貯蔵ビンの並び（配合表の順とは別）。帳票の列は材料区分で決まる。
        // 材料名はそのビンに入れている実際の材料名（架空・一般名）。「粗骨材①」などの配合表の列の名前は、
        // 材料区分と区分の中のビン番号の順番から作る（TanniryoCalc.GetRetsuMei）。
        // 比率は配合情報で「配合表単位量に反映」するときに、その材料区分の合計を分ける割合（空欄の区分は入力値をそのまま写す）。
        // 粗骨材③（砕石4005）は比率が空欄なので、比率のある区分では使わないビンになる
        var rows = new (int No, string Mei, int Kbn, int KeiryoKeta, int TanniKeta, string Kigo, decimal? Hiritsu)[]
        {
            (1, "砕石2005", 5, 0, 1, "G1", 55m),
            (2, "砕石1505", 5, 0, 1, "G2", 45m),
            (3, "砕石4005", 5, 0, 1, "G3", null),
            (4, "陸砂", 4, 0, 1, "S1", 40m),
            (5, "砕砂", 4, 0, 1, "S2", 35m),
            (6, "山砂", 4, 0, 1, "S3", 25m),
            (7, "上水道水", 3, 0, 1, "W1", null),
            (8, "普通ポルトランド", 1, 0, 1, "C1", null),
            (9, "フライアッシュ", 2, 0, 1, "F1", null),
            (10, "高炉スラグ微粉末", 2, 0, 1, "F2", null),
            (11, "AE減水剤", 6, 3, 4, "AE1", null),
            (12, "AE剤", 6, 3, 4, "AE2", null),
            (13, "高性能AE減水剤", 6, 3, 4, "AE3", null),
        };
        foreach (var r in rows)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_BIN (BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, TANNI_KETA, SHIYO_FLG, BIN_KIGO, HIRITSU) " +
                "VALUES (@BIN_NO, @ZAIRYO_KBN, @ZAIRYO_MEI, @KEIRYO_KETA, @TANNI_KETA, 1, @BIN_KIGO, @HIRITSU)",
                DbAccess.P("@BIN_NO", r.No), DbAccess.P("@ZAIRYO_KBN", r.Kbn), DbAccess.P("@ZAIRYO_MEI", r.Mei),
                DbAccess.P("@KEIRYO_KETA", r.KeiryoKeta), DbAccess.P("@TANNI_KETA", r.TanniKeta), DbAccess.P("@BIN_KIGO", r.Kigo),
                DbAccess.P("@HIRITSU", r.Hiritsu));
        }
    }

    private static void InsertKeiyaku(SqliteConnection cn, SqliteTransaction tran)
    {
        var rows = new (string Cd, string Sekosha, string Genba, string Jusho, string Tel, string Biko)[]
        {
            ("K001", "架空開発株式会社", "架空中央倉庫新築工事", "架空県架空市港町5-6-7", "000-777-8888", ""),
            ("K002", "見本工務店", "見本橋梁補修工事", "架空県見本町大字見本45", "000-333-4444", "午前のみ受入"),
            ("K003", "試験土木株式会社", "試験川護岸工事", "架空県試験市川端7-8", "000-555-6666", ""),
            ("K004", "架空建設株式会社", "架空小学校体育館改築工事", "架空県架空市緑町2-3-4", "000-222-1111", "ポンプ車打設"),
            ("K005", "見本ハウス株式会社", "見本町集合住宅新築工事", "架空県見本町本郷12-1", "000-444-9999", ""),
            ("K006", "試験設備工業株式会社", "試験市浄水場機械基礎工事", "架空県試験市水口3-21", "000-666-2222", "場内速度10km/h"),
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
        // 容積割増はすべて初期値（YOSEKI_WARIMASHI_SHOKICHI ＝ 1.015）
        var haigo = new (string No, string Yobikata, int Kyodo, int Slump, int Sunpo, string Cement, decimal SaikotsuzaiRitsu)[]
        {
            ("A04163", "普通 21-15-20 N", 21, 15, 20, "普通ポルトランドセメント", 47.0m),
            ("A05301", "普通 30-15-20 N", 30, 15, 20, "普通ポルトランドセメント", 44.5m),
            ("B02418", "早強 24-12-20 H", 24, 12, 20, "早強ポルトランドセメント", 46.0m),
            ("A02418", "普通 24-18-20 N", 24, 18, 20, "普通ポルトランドセメント", 47.5m),
            ("A01808", "普通 18-8-20 N", 18, 8, 20, "普通ポルトランドセメント", 46.5m),
        };
        foreach (var h in haigo)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOBI_KYODO, SLUMP, SAIDAI_SUNPO, CEMENT_SHURUI, YOSEKI_WARIMASHI, BIKO, SAIKOTSUZAI_RITSU) " +
                "VALUES (@NO, @YOBIKATA, @KYODO, @SLUMP, @SUNPO, @CEMENT, @WARIMASHI, '', @SAIKOTSUZAI_RITSU)",
                DbAccess.P("@NO", h.No), DbAccess.P("@YOBIKATA", h.Yobikata), DbAccess.P("@KYODO", h.Kyodo),
                DbAccess.P("@SLUMP", h.Slump), DbAccess.P("@SUNPO", h.Sunpo), DbAccess.P("@CEMENT", h.Cement),
                DbAccess.P("@WARIMASHI", YOSEKI_WARIMASHI_SHOKICHI), DbAccess.P("@SAIKOTSUZAI_RITSU", h.SaikotsuzaiRitsu));
        }

        // 配合情報で入力した単位量（HAIGO_RYO）と、「配合表単位量に反映」した結果（TANNI_RYO）と、そのとき使った比率（KONGO_HIRITSU）。
        // 骨材は先頭のビン（G1、S1）に材料の合計を入れ、ビンの比率で分けている（最後のビンは合計から残りを引いた値）。
        // 配合表の順に並べている。ビン番号は M_BIN の並び
        var tanni = new (string No, int Bin, decimal? HaigoRyo, decimal Ryo, decimal? Hiritsu)[]
        {
            ("A04163", 8, 302m, 302m, null), ("A04163", 7, 172m, 172m, null), ("A04163", 4, 843m, 337m, 40m),
            ("A04163", 5, null, 295m, 35m), ("A04163", 6, null, 211m, 25m), ("A04163", 1, 984m, 541m, 55m),
            ("A04163", 2, null, 443m, 45m), ("A04163", 11, 3.020m, 3.020m, null), ("A04163", 12, 1.510m, 1.510m, null),

            ("A05301", 8, 360m, 360m, null), ("A05301", 7, 172m, 172m, null), ("A05301", 4, 840m, 336m, 40m),
            ("A05301", 5, null, 294m, 35m), ("A05301", 6, null, 210m, 25m), ("A05301", 1, 940m, 517m, 55m),
            ("A05301", 2, null, 423m, 45m), ("A05301", 11, 3.240m, 3.240m, null), ("A05301", 12, 2.160m, 2.160m, null),

            ("B02418", 8, 380m, 380m, null), ("B02418", 9, 30m, 30m, null), ("B02418", 7, 175m, 175m, null),
            ("B02418", 4, 780m, 312m, 40m), ("B02418", 5, null, 273m, 35m), ("B02418", 6, null, 195m, 25m),
            ("B02418", 1, 960m, 528m, 55m), ("B02418", 2, null, 432m, 45m), ("B02418", 11, 3.800m, 3.800m, null),

            ("A02418", 8, 330m, 330m, null), ("A02418", 7, 180m, 180m, null), ("A02418", 4, 820m, 328m, 40m),
            ("A02418", 5, null, 287m, 35m), ("A02418", 6, null, 205m, 25m), ("A02418", 1, 920m, 506m, 55m),
            ("A02418", 2, null, 414m, 45m), ("A02418", 11, 3.300m, 3.300m, null), ("A02418", 12, 1.650m, 1.650m, null),

            ("A01808", 8, 270m, 270m, null), ("A01808", 7, 165m, 165m, null), ("A01808", 4, 880m, 352m, 40m),
            ("A01808", 5, null, 308m, 35m), ("A01808", 6, null, 220m, 25m), ("A01808", 1, 1010m, 556m, 55m),
            ("A01808", 2, null, 454m, 45m), ("A01808", 11, 2.700m, 2.700m, null),
        };
        foreach (var t in tanni)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, HAIGO_RYO, TANNI_RYO, KONGO_HIRITSU) VALUES (@NO, @BIN, @HAIGO_RYO, @RYO, @HIRITSU)",
                DbAccess.P("@NO", t.No), DbAccess.P("@BIN", t.Bin), DbAccess.P("@HAIGO_RYO", t.HaigoRyo), DbAccess.P("@RYO", t.Ryo),
                DbAccess.P("@HIRITSU", t.Hiritsu));
        }
    }

    private static void InsertYotei(SqliteConnection cn, SqliteTransaction tran)
    {
        // 予定番号は並び順に 1 から振られる。1〜4 は前の版のサンプルと同じ番号（出荷No の 901〜904 が予定番号を表す）
        var rows = new (string Bi, string Keiyaku, string Haigo, decimal Suryo, string Jikoku, string Biko)[]
        {
            ("2026-12-01", "K001", "A04163", 7.25m, "08:20", "基礎"),
            ("2026-12-02", "K002", "A05301", 6.00m, "09:00", ""),
            ("2026-12-02", "K003", "B02418", 4.00m, "10:00", "護岸基礎"),
            ("2026-12-04", "K001", "A04163", 10.50m, "08:00", "1階床"),
            ("2026-12-01", "K004", "A02418", 9.50m, "09:00", "基礎"),
            ("2026-12-01", "K005", "A01808", 7.00m, "09:45", "土間"),
            ("2026-12-02", "K006", "A02418", 11.25m, "08:00", "機械基礎"),
            ("2026-12-03", "K001", "A04163", 11.00m, "08:00", "1階柱"),
            ("2026-12-03", "K003", "B02418", 5.00m, "08:30", "護岸天端"),
            ("2026-12-03", "K005", "A01808", 7.50m, "13:00", "外構"),
            ("2026-12-04", "K004", "A02418", 9.75m, "09:30", "1階床"),
            ("2026-12-04", "K006", "A05301", 6.50m, "13:00", "ポンプ室"),
            ("2026-12-07", "K002", "A05301", 6.00m, "08:30", "床版"),
            ("2026-12-07", "K004", "A02418", 9.75m, "09:00", "1階壁"),
            ("2026-12-07", "K005", "A01808", 7.50m, "10:00", "外構"),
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
        // 出荷No は「9 ＋ 予定番号2桁 － 連番」。累計台数はその予定の何台目か
        var rows = new (string No, string Bi, int Yotei, string Keiyaku, string Haigo, string ShaBan, decimal Seizo, int Daisu, string Jikoku)[]
        {
            ("901-02", "2026-12-01", 1, "K001", "A04163", "318", 3.75m, 1, "08:20"),
            ("901-03", "2026-12-01", 1, "K001", "A04163", "526", 3.50m, 2, "08:42"),
            ("905-01", "2026-12-01", 5, "K004", "A02418", "431", 4.00m, 1, "09:00"),
            ("905-02", "2026-12-01", 5, "K004", "A02418", "702", 3.50m, 2, "09:30"),
            ("906-01", "2026-12-01", 6, "K005", "A01808", "157", 4.00m, 1, "09:45"),
            ("905-03", "2026-12-01", 5, "K004", "A02418", "318", 2.00m, 3, "10:00"),
            ("906-02", "2026-12-01", 6, "K005", "A01808", "526", 3.00m, 2, "10:15"),
            ("907-01", "2026-12-02", 7, "K006", "A02418", "889", 4.00m, 1, "08:00"),
            ("907-02", "2026-12-02", 7, "K006", "A02418", "263", 3.75m, 2, "08:30"),
            ("902-01", "2026-12-02", 2, "K002", "A05301", "615", 3.00m, 1, "09:10"),
            ("907-03", "2026-12-02", 7, "K006", "A02418", "540", 3.50m, 3, "09:22"),
            ("902-02", "2026-12-02", 2, "K002", "A05301", "889", 3.00m, 2, "09:40"),
            ("903-01", "2026-12-02", 3, "K003", "B02418", "208", 2.00m, 1, "10:05"),
            ("903-02", "2026-12-02", 3, "K003", "B02418", "263", 2.00m, 2, "10:35"),
            ("908-01", "2026-12-03", 8, "K001", "A04163", "318", 3.75m, 1, "08:00"),
            ("909-01", "2026-12-03", 9, "K003", "B02418", "208", 2.00m, 1, "08:30"),
            ("908-02", "2026-12-03", 8, "K001", "A04163", "526", 3.75m, 2, "08:45"),
            ("909-02", "2026-12-03", 9, "K003", "B02418", "615", 3.00m, 2, "09:05"),
            ("908-03", "2026-12-03", 8, "K001", "A04163", "431", 3.50m, 3, "09:20"),
            ("910-01", "2026-12-03", 10, "K005", "A01808", "157", 4.00m, 1, "13:00"),
            ("910-02", "2026-12-03", 10, "K005", "A01808", "702", 3.50m, 2, "13:30"),
            ("904-01", "2026-12-04", 4, "K001", "A04163", "318", 3.75m, 1, "08:00"),
            ("904-02", "2026-12-04", 4, "K001", "A04163", "526", 3.75m, 2, "08:25"),
            ("904-03", "2026-12-04", 4, "K001", "A04163", "431", 3.00m, 3, "08:50"),
            ("911-01", "2026-12-04", 11, "K004", "A02418", "889", 4.00m, 1, "09:30"),
            ("911-02", "2026-12-04", 11, "K004", "A02418", "263", 3.75m, 2, "09:55"),
            ("911-03", "2026-12-04", 11, "K004", "A02418", "540", 2.00m, 3, "10:20"),
            ("912-01", "2026-12-04", 12, "K006", "A05301", "157", 3.50m, 1, "13:00"),
            ("912-02", "2026-12-04", 12, "K006", "A05301", "702", 3.00m, 2, "13:25"),
            ("913-01", "2026-12-07", 13, "K002", "A05301", "615", 3.00m, 1, "08:30"),
            ("914-01", "2026-12-07", 14, "K004", "A02418", "208", 4.00m, 1, "09:00"),
            ("913-02", "2026-12-07", 13, "K002", "A05301", "889", 3.00m, 2, "09:10"),
            ("914-02", "2026-12-07", 14, "K004", "A02418", "263", 3.75m, 2, "09:30"),
            ("915-01", "2026-12-07", 15, "K005", "A01808", "157", 4.00m, 1, "10:00"),
            ("914-03", "2026-12-07", 14, "K004", "A02418", "540", 2.00m, 3, "10:15"),
            ("915-02", "2026-12-07", 15, "K005", "A01808", "702", 3.50m, 2, "10:30"),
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

    /// <summary>
    /// 動荷重（12/01、12/02、12/03）。伝票は計量時刻の順に並べている。
    /// 引数は 出荷No、バッチ数（伝票の中の番号）、当日累計バッチ数（その日の製造順の通し番号）、計量時刻、練量、ビンの並び、設定値、計量値、表面水率
    /// </summary>
    private static void InsertDokaju1(SqliteConnection cn, SqliteTransaction tran)
    {
        // ---- 2026-12-01 ----
        // 901-02（12/01 発 08:20、A04163） 設計書の1件目（テストの期待値に使う。変えないこと）
        InsertBatch(cn, tran, "901-02", 1, 1, "08:12", 2.00m, BINS_KONWAZAI2,
            new[] { 613m, 271m, 702m, 619m, 450m, 1105m, 911m, 6.131m, 3.065m },
            new[] { 614m, 270m, 693m, 616m, 442m, 1102m, 918m, 6.081m, 3.031m },
            new decimal?[] { null, null, 2.6m, 3.4m, 5.1m, 0.6m, 1.3m, null, null });
        InsertBatch(cn, tran, "901-02", 2, 2, "08:16", 1.75m, BINS_KONWAZAI2,
            new[] { 536m, 245m, 612m, 540m, 392m, 967m, 795m, 5.364m, 2.682m },
            new[] { 535m, 245m, 607m, 542m, 384m, 963m, 804m, 5.384m, 2.652m },
            new decimal?[] { null, null, 2.2m, 3.0m, 4.7m, 0.6m, 1.0m, null, null });
        // 901-03（12/01 発 08:42、A04163）
        InsertBatch(cn, tran, "901-03", 1, 3, "08:33", 2.00m, BINS_KONWAZAI2,
            new[] { 613m, 272m, 701m, 619m, 450m, 1106m, 910m, 6.131m, 3.065m },
            new[] { 612m, 273m, 698m, 621m, 447m, 1109m, 907m, 6.122m, 3.071m },
            new decimal?[] { null, null, 2.5m, 3.3m, 5.0m, 0.7m, 1.2m, null, null });
        InsertBatch(cn, tran, "901-03", 2, 4, "08:37", 1.50m, BINS_KONWAZAI2,
            new[] { 460m, 208m, 525m, 463m, 337m, 829m, 682m, 4.598m, 2.299m },
            new[] { 461m, 207m, 527m, 461m, 339m, 827m, 685m, 4.606m, 2.293m },
            new decimal?[] { null, null, 2.3m, 3.1m, 4.8m, 0.7m, 1.1m, null, null });
        // 905-01（12/01 発 09:00、A02418）
        InsertBatch(cn, tran, "905-01", 1, 5, "08:51", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 295m, 682m, 602m, 437m, 1032m, 849m, 6.699m, 3.350m },
            new[] { 669m, 296m, 678m, 604m, 434m, 1034m, 841m, 6.699m, 3.370m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null, null });
        InsertBatch(cn, tran, "905-01", 2, 6, "08:55", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 684m, 604m, 434m, 1034m, 851m, 6.699m, 3.350m },
            new[] { 670m, 292m, 683m, 609m, 432m, 1040m, 846m, 6.715m, 3.334m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null, null });
        // 905-02（12/01 発 09:30、A02418）
        InsertBatch(cn, tran, "905-02", 1, 7, "09:21", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 684m, 600m, 435m, 1035m, 851m, 6.699m, 3.350m },
            new[] { 672m, 291m, 689m, 598m, 438m, 1029m, 854m, 6.667m, 3.354m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        InsertBatch(cn, tran, "905-02", 2, 8, "09:25", 1.50m, BINS_KONWAZAI2,
            new[] { 502m, 217m, 511m, 451m, 327m, 778m, 640m, 5.024m, 2.512m },
            new[] { 501m, 217m, 506m, 451m, 330m, 776m, 645m, 5.012m, 2.521m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null, null });
        // 906-01（12/01 発 09:45、A01808）
        InsertBatch(cn, tran, "906-01", 1, 9, "09:36", 2.00m, BINS_KONWAZAI1,
            new[] { 548m, 255m, 732m, 646m, 468m, 1141m, 930m, 5.481m },
            new[] { 548m, 254m, 732m, 652m, 467m, 1150m, 926m, 5.501m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null });
        InsertBatch(cn, tran, "906-01", 2, 10, "09:40", 2.00m, BINS_KONWAZAI1,
            new[] { 548m, 255m, 733m, 647m, 469m, 1135m, 932m, 5.481m },
            new[] { 549m, 255m, 736m, 642m, 470m, 1124m, 932m, 5.514m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null });
        // 905-03（12/01 発 10:00、A02418）
        InsertBatch(cn, tran, "905-03", 1, 11, "09:54", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 684m, 604m, 434m, 1034m, 851m, 6.699m, 3.350m },
            new[] { 669m, 291m, 679m, 605m, 430m, 1034m, 860m, 6.691m, 3.366m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null, null });
        // 906-02（12/01 発 10:15、A01808）
        InsertBatch(cn, tran, "906-02", 1, 12, "10:06", 1.50m, BINS_KONWAZAI1,
            new[] { 411m, 189m, 548m, 484m, 351m, 855m, 702m, 4.111m },
            new[] { 412m, 189m, 551m, 481m, 352m, 848m, 703m, 4.086m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null });
        InsertBatch(cn, tran, "906-02", 2, 13, "10:10", 1.50m, BINS_KONWAZAI1,
            new[] { 411m, 194m, 549m, 485m, 351m, 851m, 698m, 4.111m },
            new[] { 410m, 194m, 554m, 484m, 354m, 848m, 702m, 4.096m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null });

        // ---- 2026-12-02 ----
        // 907-01（12/02 発 08:00、A02418）
        InsertBatch(cn, tran, "907-01", 1, 1, "07:51", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 683m, 603m, 437m, 1033m, 850m, 6.699m, 3.350m },
            new[] { 670m, 292m, 682m, 608m, 435m, 1039m, 845m, 6.715m, 3.334m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        InsertBatch(cn, tran, "907-01", 2, 2, "07:55", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 684m, 600m, 435m, 1035m, 851m, 6.699m, 3.350m },
            new[] { 671m, 290m, 685m, 594m, 435m, 1045m, 849m, 6.731m, 3.342m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        // 907-02（12/02 発 08:30、A02418）
        InsertBatch(cn, tran, "907-02", 1, 3, "08:21", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 293m, 680m, 601m, 435m, 1036m, 852m, 6.699m, 3.350m },
            new[] { 668m, 293m, 673m, 601m, 439m, 1034m, 859m, 6.683m, 3.362m },
            new decimal?[] { null, null, 2.2m, 3.1m, 4.6m, 0.9m, 1.4m, null, null });
        InsertBatch(cn, tran, "907-02", 2, 4, "08:25", 1.75m, BINS_KONWAZAI2,
            new[] { 586m, 255m, 597m, 527m, 382m, 909m, 742m, 5.862m, 2.931m },
            new[] { 585m, 255m, 593m, 529m, 379m, 911m, 735m, 5.862m, 2.949m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        // 902-01（12/02 発 09:10、A05301） 水を計り過ぎて不合格（差 +3%）
        InsertBatch(cn, tran, "902-01", 1, 5, "09:01", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 207m, 524m, 461m, 333m, 795m, 652m, 4.933m, 3.289m },
            new[] { 549m, 213m, 522m, 464m, 330m, 791m, 656m, 4.923m, 3.299m },
            new decimal?[] { null, null, 2.5m, 3.0m, 4.0m, 1.0m, 1.2m, null, null });
        InsertBatch(cn, tran, "902-01", 2, 6, "09:05", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 207m, 524m, 461m, 333m, 795m, 652m, 4.933m, 3.289m },
            new[] { 547m, 213m, 527m, 458m, 336m, 797m, 650m, 4.943m, 3.279m },
            new decimal?[] { null, null, 2.5m, 3.0m, 4.0m, 1.0m, 1.2m, null, null });
        // 907-03（12/02 発 09:22、A02418）
        InsertBatch(cn, tran, "907-03", 1, 7, "09:13", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 684m, 600m, 435m, 1035m, 851m, 6.699m, 3.350m },
            new[] { 670m, 292m, 681m, 604m, 432m, 1039m, 844m, 6.707m, 3.330m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        InsertBatch(cn, tran, "907-03", 2, 8, "09:17", 1.50m, BINS_KONWAZAI2,
            new[] { 502m, 217m, 511m, 451m, 327m, 778m, 640m, 5.024m, 2.512m },
            new[] { 502m, 216m, 511m, 456m, 326m, 784m, 637m, 5.042m, 2.503m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null, null });
        // 902-02（12/02 発 09:40、A05301）
        InsertBatch(cn, tran, "902-02", 1, 9, "09:31", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 205m, 524m, 462m, 335m, 796m, 650m, 4.933m, 3.289m },
            new[] { 546m, 205m, 529m, 461m, 338m, 793m, 654m, 4.915m, 3.297m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        InsertBatch(cn, tran, "902-02", 2, 10, "09:35", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 205m, 525m, 463m, 336m, 792m, 651m, 4.933m, 3.289m },
            new[] { 547m, 205m, 521m, 464m, 333m, 792m, 658m, 4.927m, 3.305m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        // 903-01（12/02 発 10:05、B02418）
        InsertBatch(cn, tran, "903-01", 1, 11, "09:58", 2.00m, BINS_KONWAZAI_ZAI,
            new[] { 771m, 61m, 279m, 656m, 571m, 414m, 1083m, 886m, 7.714m },
            new[] { 772m, 61m, 280m, 654m, 573m, 413m, 1078m, 891m, 7.724m },
            new decimal?[] { null, null, null, 3.5m, 3.0m, 4.6m, 1.0m, 1.0m, null });
        // 903-02（12/02 発 10:35、B02418）
        InsertBatch(cn, tran, "903-02", 1, 12, "10:28", 2.00m, BINS_KONWAZAI_ZAI,
            new[] { 771m, 61m, 280m, 648m, 572m, 414m, 1083m, 890m, 7.714m },
            new[] { 770m, 61m, 279m, 651m, 567m, 415m, 1072m, 890m, 7.760m },
            new decimal?[] { null, null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null });

        // ---- 2026-12-03 ----
        // 908-01（12/03 発 08:00、A04163）
        InsertBatch(cn, tran, "908-01", 1, 1, "07:51", 2.00m, BINS_KONWAZAI2,
            new[] { 613m, 273m, 702m, 620m, 450m, 1105m, 909m, 6.131m, 3.065m },
            new[] { 615m, 273m, 708m, 618m, 453m, 1098m, 913m, 6.102m, 3.069m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        InsertBatch(cn, tran, "908-01", 2, 2, "07:55", 1.75m, BINS_KONWAZAI2,
            new[] { 536m, 238m, 615m, 540m, 392m, 969m, 797m, 5.364m, 2.682m },
            new[] { 535m, 238m, 609m, 540m, 396m, 967m, 803m, 5.351m, 2.692m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        // 909-01（12/03 発 08:30、B02418）
        InsertBatch(cn, tran, "909-01", 1, 3, "08:24", 2.00m, BINS_KONWAZAI_ZAI,
            new[] { 771m, 61m, 284m, 647m, 571m, 414m, 1081m, 889m, 7.714m },
            new[] { 771m, 61m, 284m, 653m, 570m, 417m, 1077m, 894m, 7.686m },
            new decimal?[] { null, null, null, 2.2m, 3.1m, 4.6m, 0.9m, 1.4m, null });
        // 908-02（12/03 発 08:45、A04163） セメントを計り過ぎて不合格（差 +2%）
        InsertBatch(cn, tran, "908-02", 1, 4, "08:36", 2.00m, BINS_KONWAZAI2,
            new[] { 613m, 276m, 701m, 619m, 449m, 1104m, 908m, 6.131m, 3.065m },
            new[] { 625m, 276m, 695m, 620m, 445m, 1104m, 917m, 6.124m, 3.080m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null, null });
        InsertBatch(cn, tran, "908-02", 2, 5, "08:40", 1.75m, BINS_KONWAZAI2,
            new[] { 536m, 238m, 615m, 543m, 391m, 968m, 796m, 5.364m, 2.682m },
            new[] { 547m, 239m, 613m, 546m, 389m, 972m, 790m, 5.370m, 2.666m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null, null });
        // 909-02（12/03 発 09:05、B02418） 混和材①を計り過ぎて不合格（差 +4%）
        InsertBatch(cn, tran, "909-02", 1, 6, "08:56", 1.50m, BINS_KONWAZAI_ZAI,
            new[] { 579m, 46m, 212m, 488m, 428m, 310m, 810m, 666m, 5.786m },
            new[] { 580m, 48m, 212m, 485m, 430m, 308m, 812m, 659m, 5.786m },
            new decimal?[] { null, null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null });
        InsertBatch(cn, tran, "909-02", 2, 7, "09:00", 1.50m, BINS_KONWAZAI_ZAI,
            new[] { 579m, 46m, 210m, 486m, 429m, 311m, 812m, 668m, 5.786m },
            new[] { 577m, 48m, 211m, 485m, 432m, 310m, 817m, 664m, 5.800m },
            new decimal?[] { null, null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null });
        // 908-03（12/03 発 09:20、A04163）
        InsertBatch(cn, tran, "908-03", 1, 8, "09:11", 2.00m, BINS_KONWAZAI2,
            new[] { 613m, 272m, 701m, 619m, 449m, 1110m, 907m, 6.131m, 3.065m },
            new[] { 613m, 273m, 700m, 624m, 447m, 1117m, 902m, 6.146m, 3.050m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        InsertBatch(cn, tran, "908-03", 2, 9, "09:15", 1.50m, BINS_KONWAZAI2,
            new[] { 460m, 204m, 526m, 465m, 337m, 829m, 682m, 4.598m, 2.299m },
            new[] { 461m, 204m, 527m, 460m, 337m, 837m, 681m, 4.620m, 2.293m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        // 910-01（12/03 発 13:00、A01808） セメントの差がちょうど +1%（境界。合格）
        InsertBatch(cn, tran, "910-01", 1, 10, "12:51", 2.00m, BINS_KONWAZAI1,
            new[] { 548m, 255m, 734m, 648m, 466m, 1137m, 933m, 5.481m },
            new[] { 553m, 255m, 727m, 648m, 471m, 1135m, 940m, 5.468m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null });
        InsertBatch(cn, tran, "910-01", 2, 11, "12:55", 2.00m, BINS_KONWAZAI1,
            new[] { 548m, 256m, 730m, 645m, 467m, 1139m, 935m, 5.481m },
            new[] { 554m, 256m, 726m, 648m, 463m, 1141m, 926m, 5.481m },
            new decimal?[] { null, null, 2.2m, 3.1m, 4.6m, 0.9m, 1.4m, null });
        // 910-02（12/03 発 13:30、A01808）
        InsertBatch(cn, tran, "910-02", 1, 12, "13:21", 2.00m, BINS_KONWAZAI1,
            new[] { 548m, 252m, 731m, 645m, 468m, 1140m, 935m, 5.481m },
            new[] { 549m, 252m, 734m, 640m, 469m, 1129m, 935m, 5.514m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null });
        InsertBatch(cn, tran, "910-02", 2, 13, "13:25", 1.50m, BINS_KONWAZAI1,
            new[] { 411m, 194m, 549m, 485m, 351m, 851m, 698m, 4.111m },
            new[] { 412m, 194m, 553m, 483m, 353m, 846m, 701m, 4.091m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null });
    }

    /// <summary>
    /// 動荷重（12/04、12/07）。伝票は計量時刻の順に並べている。
    /// 引数は 出荷No、バッチ数（伝票の中の番号）、当日累計バッチ数（その日の製造順の通し番号）、計量時刻、練量、ビンの並び、設定値、計量値、表面水率
    /// </summary>
    private static void InsertDokaju2(SqliteConnection cn, SqliteTransaction tran)
    {
        // ---- 2026-12-04 ----
        // 904-01（12/04 発 08:00、A04163）
        InsertBatch(cn, tran, "904-01", 1, 1, "07:51", 2.00m, BINS_KONWAZAI2,
            new[] { 613m, 273m, 702m, 620m, 450m, 1105m, 909m, 6.131m, 3.065m },
            new[] { 613m, 274m, 699m, 624m, 447m, 1109m, 902m, 6.138m, 3.047m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        InsertBatch(cn, tran, "904-01", 2, 2, "07:55", 1.75m, BINS_KONWAZAI2,
            new[] { 536m, 238m, 615m, 540m, 392m, 969m, 797m, 5.364m, 2.682m },
            new[] { 536m, 237m, 615m, 545m, 391m, 977m, 794m, 5.383m, 2.672m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        // 904-02（12/04 発 08:25、A04163）
        InsertBatch(cn, tran, "904-02", 1, 3, "08:16", 2.00m, BINS_KONWAZAI2,
            new[] { 613m, 273m, 699m, 617m, 448m, 1108m, 912m, 6.131m, 3.065m },
            new[] { 611m, 273m, 706m, 616m, 452m, 1104m, 917m, 6.109m, 3.072m },
            new decimal?[] { null, null, 2.2m, 3.1m, 4.6m, 0.9m, 1.4m, null, null });
        InsertBatch(cn, tran, "904-02", 2, 4, "08:20", 1.75m, BINS_KONWAZAI2,
            new[] { 536m, 238m, 613m, 541m, 393m, 972m, 794m, 5.364m, 2.682m },
            new[] { 535m, 238m, 608m, 542m, 389m, 972m, 802m, 5.358m, 2.695m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        // 904-03（12/04 発 08:50、A04163）
        InsertBatch(cn, tran, "904-03", 1, 5, "08:41", 1.50m, BINS_KONWAZAI2,
            new[] { 460m, 207m, 526m, 464m, 337m, 828m, 681m, 4.598m, 2.299m },
            new[] { 461m, 207m, 527m, 459m, 337m, 836m, 680m, 4.620m, 2.293m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null, null });
        InsertBatch(cn, tran, "904-03", 2, 6, "08:45", 1.50m, BINS_KONWAZAI2,
            new[] { 460m, 204m, 527m, 465m, 335m, 829m, 683m, 4.598m, 2.299m },
            new[] { 461m, 204m, 530m, 462m, 336m, 822m, 684m, 4.570m, 2.299m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null, null });
        // 911-01（12/04 発 09:30、A02418）
        InsertBatch(cn, tran, "911-01", 1, 7, "09:21", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 684m, 600m, 435m, 1035m, 851m, 6.699m, 3.350m },
            new[] { 669m, 292m, 680m, 602m, 432m, 1037m, 842m, 6.699m, 3.370m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        InsertBatch(cn, tran, "911-01", 2, 8, "09:25", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 289m, 681m, 601m, 436m, 1037m, 853m, 6.699m, 3.350m },
            new[] { 670m, 290m, 680m, 606m, 434m, 1043m, 848m, 6.715m, 3.334m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null, null });
        // 911-02（12/04 発 09:55、A02418）
        InsertBatch(cn, tran, "911-02", 1, 9, "09:46", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 682m, 602m, 436m, 1038m, 848m, 6.699m, 3.350m },
            new[] { 672m, 291m, 687m, 600m, 439m, 1032m, 851m, 6.667m, 3.354m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        InsertBatch(cn, tran, "911-02", 2, 10, "09:50", 1.75m, BINS_KONWAZAI2,
            new[] { 586m, 255m, 598m, 528m, 382m, 904m, 743m, 5.862m, 2.931m },
            new[] { 585m, 255m, 592m, 528m, 386m, 902m, 749m, 5.848m, 2.942m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        // 911-03（12/04 発 10:20、A02418）
        InsertBatch(cn, tran, "911-03", 1, 11, "10:14", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 684m, 604m, 434m, 1034m, 851m, 6.699m, 3.350m },
            new[] { 670m, 290m, 684m, 610m, 433m, 1042m, 848m, 6.723m, 3.338m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null, null });
        // 912-01（12/04 発 13:00、A05301） 混和剤②が足りず不合格（差 -4%）
        InsertBatch(cn, tran, "912-01", 1, 12, "12:51", 2.00m, BINS_KONWAZAI2,
            new[] { 731m, 271m, 698m, 616m, 446m, 1060m, 872m, 6.577m, 4.385m },
            new[] { 730m, 271m, 692m, 617m, 442m, 1060m, 881m, 6.569m, 4.213m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null, null });
        InsertBatch(cn, tran, "912-01", 2, 13, "12:55", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 208m, 524m, 463m, 335m, 791m, 650m, 4.933m, 3.289m },
            new[] { 548m, 208m, 522m, 466m, 333m, 794m, 645m, 4.939m, 3.154m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null, null });
        // 912-02（12/04 発 13:25、A05301）
        InsertBatch(cn, tran, "912-02", 1, 14, "13:16", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 205m, 525m, 463m, 336m, 792m, 651m, 4.933m, 3.289m },
            new[] { 549m, 205m, 528m, 460m, 337m, 786m, 652m, 4.903m, 3.289m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        InsertBatch(cn, tran, "912-02", 2, 15, "13:20", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 205m, 526m, 461m, 334m, 793m, 652m, 4.933m, 3.289m },
            new[] { 546m, 205m, 531m, 460m, 337m, 790m, 656m, 4.915m, 3.297m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });

        // ---- 2026-12-07 ----
        // 913-01（12/07 発 08:30、A05301）
        InsertBatch(cn, tran, "913-01", 1, 1, "08:21", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 206m, 523m, 461m, 334m, 794m, 653m, 4.933m, 3.289m },
            new[] { 548m, 207m, 522m, 465m, 333m, 799m, 649m, 4.945m, 3.273m },
            new decimal?[] { null, null, 2.2m, 3.1m, 4.6m, 0.9m, 1.4m, null, null });
        InsertBatch(cn, tran, "913-01", 2, 2, "08:25", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 205m, 524m, 462m, 335m, 796m, 650m, 4.933m, 3.289m },
            new[] { 549m, 205m, 525m, 457m, 335m, 804m, 649m, 4.957m, 3.281m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        // 914-01（12/07 発 09:00、A02418）
        InsertBatch(cn, tran, "914-01", 1, 3, "08:51", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 295m, 682m, 602m, 437m, 1032m, 849m, 6.699m, 3.350m },
            new[] { 668m, 295m, 675m, 602m, 441m, 1030m, 856m, 6.683m, 3.362m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null, null });
        InsertBatch(cn, tran, "914-01", 2, 4, "08:55", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 684m, 604m, 434m, 1034m, 851m, 6.699m, 3.350m },
            new[] { 669m, 292m, 680m, 606m, 431m, 1036m, 842m, 6.699m, 3.370m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null, null });
        // 913-02（12/07 発 09:10、A05301）
        InsertBatch(cn, tran, "913-02", 1, 5, "09:01", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 205m, 526m, 461m, 334m, 793m, 652m, 4.933m, 3.289m },
            new[] { 549m, 205m, 528m, 457m, 335m, 785m, 652m, 4.963m, 3.285m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        InsertBatch(cn, tran, "913-02", 2, 6, "09:05", 1.50m, BINS_KONWAZAI2,
            new[] { 548m, 203m, 523m, 462m, 335m, 795m, 654m, 4.933m, 3.289m },
            new[] { 550m, 203m, 527m, 460m, 337m, 790m, 657m, 4.909m, 3.293m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null, null });
        // 914-02（12/07 発 09:30、A02418）
        InsertBatch(cn, tran, "914-02", 1, 7, "09:21", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 291m, 682m, 602m, 436m, 1038m, 848m, 6.699m, 3.350m },
            new[] { 670m, 292m, 679m, 606m, 433m, 1042m, 841m, 6.707m, 3.330m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        InsertBatch(cn, tran, "914-02", 2, 8, "09:25", 1.75m, BINS_KONWAZAI2,
            new[] { 586m, 255m, 598m, 528m, 382m, 904m, 743m, 5.862m, 2.931m },
            new[] { 586m, 254m, 598m, 533m, 381m, 911m, 740m, 5.883m, 2.920m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        // 915-01（12/07 発 10:00、A01808）
        InsertBatch(cn, tran, "915-01", 1, 9, "09:51", 2.00m, BINS_KONWAZAI1,
            new[] { 548m, 255m, 734m, 648m, 466m, 1137m, 933m, 5.481m },
            new[] { 546m, 255m, 741m, 647m, 470m, 1132m, 939m, 5.461m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null });
        InsertBatch(cn, tran, "915-01", 2, 10, "09:55", 2.00m, BINS_KONWAZAI1,
            new[] { 548m, 256m, 730m, 645m, 467m, 1139m, 935m, 5.481m },
            new[] { 547m, 256m, 724m, 646m, 462m, 1139m, 944m, 5.474m },
            new decimal?[] { null, null, 2.2m, 3.1m, 4.6m, 0.9m, 1.4m, null });
        // 914-03（12/07 発 10:15、A02418）
        InsertBatch(cn, tran, "914-03", 1, 11, "10:09", 2.00m, BINS_KONWAZAI2,
            new[] { 670m, 289m, 681m, 601m, 436m, 1037m, 853m, 6.699m, 3.350m },
            new[] { 671m, 288m, 682m, 595m, 436m, 1047m, 851m, 6.731m, 3.342m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 1.5m, null, null });
        // 915-02（12/07 発 10:30、A01808）
        InsertBatch(cn, tran, "915-02", 1, 12, "10:21", 2.00m, BINS_KONWAZAI1,
            new[] { 548m, 255m, 733m, 647m, 469m, 1135m, 932m, 5.481m },
            new[] { 547m, 255m, 729m, 650m, 465m, 1137m, 923m, 5.481m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null });
        InsertBatch(cn, tran, "915-02", 2, 13, "10:25", 1.50m, BINS_KONWAZAI1,
            new[] { 411m, 191m, 551m, 483m, 350m, 853m, 700m, 4.111m },
            new[] { 411m, 192m, 550m, 487m, 349m, 858m, 696m, 4.121m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null });
    }

    /// <summary>
    /// 1バッチ分を入れる。batchNo はバッチ数（その伝票の中の番号。1、2）、ruikeiBatchNo は当日累計バッチ数（その出荷日の製造順の通し番号）、
    /// keiryoJikoku はそのバッチの計量時刻（伝票の発時刻より前）
    /// </summary>
    private static void InsertBatch(SqliteConnection cn, SqliteTransaction tran, string shukkaNo, int batchNo, int ruikeiBatchNo, string keiryoJikoku,
        decimal neriRyo, int[] bins, decimal[] settei, decimal[] keiryo, decimal?[] hyomensui)
    {
        for (int i = 0; i < bins.Length; i++)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_DOKAJU (SHUKKA_NO, BATCH_NO, BIN_NO, RUIKEI_BATCH_NO, KEIRYO_JIKOKU, NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU) " +
                "VALUES (@NO, @BATCH, @BIN, @RUIKEI, @JIKOKU, @NERI, @SETTEI, @KEIRYO, @HYOMENSUI)",
                DbAccess.P("@NO", shukkaNo), DbAccess.P("@BATCH", batchNo), DbAccess.P("@BIN", bins[i]), DbAccess.P("@RUIKEI", ruikeiBatchNo),
                DbAccess.P("@JIKOKU", keiryoJikoku), DbAccess.P("@NERI", neriRyo), DbAccess.P("@SETTEI", settei[i]), DbAccess.P("@KEIRYO", keiryo[i]),
                DbAccess.P("@HYOMENSUI", hyomensui[i]));
        }
    }
}
