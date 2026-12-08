using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// サンプルデータ（すべて架空）。新しく DB ファイルを作ったときだけ入れる。
/// 出荷日は 2026-12-01〜12-04、12-07 の5日（平日）。出荷予定は1日3件、予定ごとに伝票2〜3件、伝票ごとに1〜2バッチ。
/// 12/01 と 12/03 は、同じ契約で配合の違う予定がある（12/01 の K001 は 001-01 と 001-02、12/03 の K003 は 002-01 と 002-02）。
/// 値は表で持つ（乱数は使わないので、毎回同じ DB になる）。
/// 設定値は計量印字記録の順算と同じ計算: 丸め（出荷指示配合値 × 容積割増（1.015））を、骨材は表面水の分を足し、水は骨材の表面水の合計を引き、
/// 練量を掛けて丸めたもの（帳票の「設定値」の行と動荷重の設定値が一致する）。出荷指示配合値は 12/01 の予定 001-01 の水と細骨材①だけ配合計画値と違う。
/// 計量値は設定値から少しずらしてある
/// </summary>
public static partial class DbInit
{
    /// <summary>容積割増の初期値（新規入力の初期値とサンプルデータの全配合）</summary>
    public const decimal YOSEKI_WARIMASHI_SHOKICHI = 1.015m;

    /// <summary>動荷重のビンの並び（A04163: C1、W1、S1、S2、S3、G1、G2、AE1、AE2）</summary>
    private static readonly int[] BINS_A04163 = { 8, 7, 4, 5, 6, 1, 2, 11, 12 };

    /// <summary>動荷重のビンの並び（A05301: C1、W1、S1、S3、G1、AE1、AE2）</summary>
    private static readonly int[] BINS_A05301 = { 8, 7, 4, 6, 1, 11, 12 };

    /// <summary>動荷重のビンの並び（B02418: C1、F1、W1、S1、S2、G2、AE1）</summary>
    private static readonly int[] BINS_B02418 = { 8, 9, 7, 4, 5, 2, 11 };

    /// <summary>動荷重のビンの並び（A02418: C1、W1、S1、S2、S3、G1、G3、AE1、AE2）</summary>
    private static readonly int[] BINS_A02418 = { 8, 7, 4, 5, 6, 1, 3, 11, 12 };

    /// <summary>動荷重のビンの並び（A01808: C1、W1、S2、S3、G2、G3、AE1）</summary>
    private static readonly int[] BINS_A01808 = { 8, 7, 5, 6, 2, 3, 11 };

    private static void InsertSampleData(SqliteConnection cn, SqliteTransaction tran)
    {
        InsertSettei(cn, tran);
        InsertBin(cn, tran);
        InsertKeiyaku(cn, tran);
        InsertHaigo(cn, tran);
        InsertYotei(cn, tran);
        InsertYoteiShiji(cn, tran);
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
        // ビン番号は貯蔵ビンの並び（配合表の順とは別）。帳票の列は材料区分と、配合で使うビンで決まる。
        // 材料名はそのビンに入れている実際の材料名（架空・一般名）。「粗骨材①」などの配合表の列の名前は、
        // 配合ごとに、材料区分の中で使うビンをビン番号の順に①②③へ詰めて決める（TanniryoCalc.GetBinRetsu）。
        // 比率はビンには持たない（配合情報で配合ごと・ビンごとに入力する）。
        // 計量値の小数桁（設定値・計量値・配合表単位量と、帳票の丸めの行・逆算した配合値の桁）は水 1桁、混和剤 2桁、ほかは 0桁
        // （帳票の〔A〕〔B〕はこれより1桁多い）
        var rows = new (int No, string Mei, int Kbn, int KeiryoKeta, string Kigo)[]
        {
            (1, "砕石2005", 5, 0, "G1"),
            (2, "砕石1505", 5, 0, "G2"),
            (3, "砕石4005", 5, 0, "G3"),
            (4, "陸砂", 4, 0, "S1"),
            (5, "砕砂", 4, 0, "S2"),
            (6, "山砂", 4, 0, "S3"),
            (7, "上水道水", 3, 1, "W1"),
            (8, "普通ポルトランド", 1, 0, "C1"),
            (9, "フライアッシュ", 2, 0, "F1"),
            (10, "高炉スラグ微粉末", 2, 0, "F2"),
            (11, "AE減水剤", 6, 2, "AE1"),
            (12, "AE剤", 6, 2, "AE2"),
            (13, "高性能AE減水剤", 6, 2, "AE3"),
        };
        foreach (var r in rows)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_BIN (BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI, KEIRYO_KETA, SHIYO_FLG, BIN_KIGO) " +
                "VALUES (@BIN_NO, @ZAIRYO_KBN, @ZAIRYO_MEI, @KEIRYO_KETA, 1, @BIN_KIGO)",
                DbAccess.P("@BIN_NO", r.No), DbAccess.P("@ZAIRYO_KBN", r.Kbn), DbAccess.P("@ZAIRYO_MEI", r.Mei),
                DbAccess.P("@KEIRYO_KETA", r.KeiryoKeta), DbAccess.P("@BIN_KIGO", r.Kigo));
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

        // 配合情報で入力した単位量（HAIGO_RYO）と比率（KONGO_HIRITSU。配合ごと・ビンごと）と、「配合表単位量に反映」した結果（TANNI_RYO）。
        // 比率のある区分は、先頭のビンに材料の合計を入れ、比率で分けている（最後のビンは合計から残りを引いた値）。
        // 比率のない区分は、ビンごとに入れた単位量をそのまま写している。配合で使わないビンの行はない。
        // 配合表の順に並べている。ビン番号は M_BIN の並び
        var tanni = new (string No, int Bin, decimal? HaigoRyo, decimal Ryo, decimal? Hiritsu)[]
        {
            // A04163: 細骨材 S1・S2・S3（比率 40・35・25）、粗骨材 G1・G2（比率 55・45）
            ("A04163", 8, 302m, 302m, null), ("A04163", 7, 172.0m, 172.0m, null), ("A04163", 4, 843m, 337m, 40m),
            ("A04163", 5, null, 295m, 35m), ("A04163", 6, null, 211m, 25m), ("A04163", 1, 984m, 541m, 55m),
            ("A04163", 2, null, 443m, 45m), ("A04163", 11, 3.02m, 3.02m, null), ("A04163", 12, 1.51m, 1.51m, null),

            // A05301: 細骨材 S1・S3（比率 60・40）、粗骨材 G1 だけ（比率なし）
            ("A05301", 8, 360m, 360m, null), ("A05301", 7, 171.5m, 171.5m, null), ("A05301", 4, 840m, 504m, 60m),
            ("A05301", 6, null, 336m, 40m), ("A05301", 1, 940m, 940m, null), ("A05301", 11, 3.24m, 3.24m, null),
            ("A05301", 12, 2.16m, 2.16m, null),

            // B02418: 細骨材 S1・S2（比率 55・45）、粗骨材 G2 だけ（比率なし）、混和材 F1
            ("B02418", 8, 380m, 380m, null), ("B02418", 9, 30m, 30m, null), ("B02418", 7, 175.0m, 175.0m, null),
            ("B02418", 4, 780m, 429m, 55m), ("B02418", 5, null, 351m, 45m), ("B02418", 2, 960m, 960m, null),
            ("B02418", 11, 3.80m, 3.80m, null),

            // A02418: 細骨材 S1・S2・S3、粗骨材 G1・G3（どちらも比率なし。ビンごとに手入力）
            ("A02418", 8, 330m, 330m, null), ("A02418", 7, 180.5m, 180.5m, null), ("A02418", 4, 330m, 330m, null),
            ("A02418", 5, 290m, 290m, null), ("A02418", 6, 200m, 200m, null), ("A02418", 1, 600m, 600m, null),
            ("A02418", 3, 320m, 320m, null), ("A02418", 11, 3.30m, 3.30m, null), ("A02418", 12, 1.65m, 1.65m, null),

            // A01808: 細骨材 S2・S3（比率なし。手入力）、粗骨材 G2・G3（比率 60・40）
            ("A01808", 8, 270m, 270m, null), ("A01808", 7, 165.0m, 165.0m, null), ("A01808", 5, 500m, 500m, null),
            ("A01808", 6, 380m, 380m, null), ("A01808", 2, 1010m, 606m, 60m), ("A01808", 3, null, 404m, 40m),
            ("A01808", 11, 2.70m, 2.70m, null),
        };
        foreach (var t in tanni)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, HAIGO_RYO, TANNI_RYO, KONGO_HIRITSU) VALUES (@NO, @BIN, @HAIGO_RYO, @RYO, @HIRITSU)",
                DbAccess.P("@NO", t.No), DbAccess.P("@BIN", t.Bin), DbAccess.P("@HAIGO_RYO", t.HaigoRyo), DbAccess.P("@RYO", t.Ryo),
                DbAccess.P("@HIRITSU", t.Hiritsu));
        }
    }

    /// <summary>
    /// 出荷予定。出荷No は出荷日ごとに、契約を最初に出た順に 001 から振っている。
    /// 同じ出荷日・同じ契約で配合が違う予定は枝番を 01、02 にしている（12/01 の K001、12/03 の K003）
    /// </summary>
    private static void InsertYotei(SqliteConnection cn, SqliteTransaction tran)
    {
        var rows = new (string Bi, int No, int Eda, string Keiyaku, string Haigo, decimal Suryo, string Jikoku, string Biko)[]
        {
            ("2026-12-01", 1, 1, "K001", "A04163", 7.25m, "08:20", "基礎"),
            ("2026-12-01", 1, 2, "K001", "A02418", 9.50m, "09:00", "基礎"),
            ("2026-12-01", 2, 1, "K005", "A01808", 7.00m, "09:45", "土間"),
            ("2026-12-02", 1, 1, "K006", "A02418", 11.25m, "08:00", "機械基礎"),
            ("2026-12-02", 2, 1, "K002", "A05301", 6.00m, "09:00", ""),
            ("2026-12-02", 3, 1, "K003", "B02418", 4.00m, "10:00", "護岸基礎"),
            ("2026-12-03", 1, 1, "K001", "A04163", 11.00m, "08:00", "1階柱"),
            ("2026-12-03", 2, 1, "K003", "B02418", 5.00m, "08:30", "護岸天端"),
            ("2026-12-03", 2, 2, "K003", "A01808", 7.50m, "13:00", "管理道路"),
            ("2026-12-04", 1, 1, "K001", "A04163", 10.50m, "08:00", "1階床"),
            ("2026-12-04", 2, 1, "K004", "A02418", 9.75m, "09:30", "1階床"),
            ("2026-12-04", 3, 1, "K006", "A05301", 6.50m, "13:00", "ポンプ室"),
            ("2026-12-07", 1, 1, "K002", "A05301", 6.00m, "08:30", "床版"),
            ("2026-12-07", 2, 1, "K004", "A02418", 9.75m, "09:00", "1階壁"),
            ("2026-12-07", 3, 1, "K005", "A01808", 7.50m, "10:00", "外構"),
        };
        foreach (var r in rows)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_YOTEI (SHUKKA_BI, SHUKKA_NO, EDABAN, KEIYAKU_CD, HAIGO_NO, YOTEI_SURYO, KAISHI_JIKOKU, BIKO) " +
                "VALUES (@SHUKKA_BI, @SHUKKA_NO, @EDABAN, @KEIYAKU, @HAIGO, @SURYO, @JIKOKU, @BIKO)",
                new YoteiKey(r.Bi, r.No, r.Eda).P(DbAccess.P("@KEIYAKU", r.Keiyaku), DbAccess.P("@HAIGO", r.Haigo),
                    DbAccess.P("@SURYO", r.Suryo), DbAccess.P("@JIKOKU", r.Jikoku), DbAccess.P("@BIKO", r.Biko)));
        }
    }

    /// <summary>
    /// 出荷指示配合値。12/01 の予定 001-01（K001、A04163）だけ、水（計画 172.0）と細骨材①（ビン4、計画 337）を変えている。
    /// ほかの予定・ビンは行がない（配合計画値のまま）
    /// </summary>
    private static void InsertYoteiShiji(SqliteConnection cn, SqliteTransaction tran)
    {
        var key = new YoteiKey("2026-12-01", 1, 1);
        var rows = new (int Bin, decimal Ryo)[]
        {
            (7, 173.0m),
            (4, 335m),
        };
        foreach (var r in rows)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_YOTEI_SHIJI (SHUKKA_BI, SHUKKA_NO, EDABAN, BIN_NO, SHIJI_RYO) VALUES (@SHUKKA_BI, @SHUKKA_NO, @EDABAN, @BIN, @RYO)",
                key.P(DbAccess.P("@BIN", r.Bin), DbAccess.P("@RYO", r.Ryo)));
        }
    }

    /// <summary>
    /// 出荷実績（伝票）。No はキーの文字「出荷No-枝番-累計台数」（累計台数はその予定の何台目かで、画面・帳票の伝票No）。発時刻の順に並べている。
    /// Tojitsu は当日伝票累計台数（その日の伝票の通し番号。発時刻の順に 1 から）。契約・配合は予定から写す（INSERT … SELECT）
    /// </summary>
    private static void InsertJisseki(SqliteConnection cn, SqliteTransaction tran)
    {
        var rows = new (string Bi, string No, int Tojitsu, string ShaBan, decimal Seizo, string Jikoku)[]
        {
            ("2026-12-01", "001-01-01", 1, "318", 3.75m, "08:20"),
            ("2026-12-01", "001-01-02", 2, "526", 3.50m, "08:42"),
            ("2026-12-01", "001-02-01", 3, "431", 4.00m, "09:00"),
            ("2026-12-01", "001-02-02", 4, "702", 3.50m, "09:30"),
            ("2026-12-01", "002-01-01", 5, "157", 4.00m, "09:45"),
            ("2026-12-01", "001-02-03", 6, "318", 2.00m, "10:00"),
            ("2026-12-01", "002-01-02", 7, "526", 3.00m, "10:15"),
            ("2026-12-02", "001-01-01", 1, "889", 4.00m, "08:00"),
            ("2026-12-02", "001-01-02", 2, "263", 3.75m, "08:30"),
            ("2026-12-02", "002-01-01", 3, "615", 3.00m, "09:10"),
            ("2026-12-02", "001-01-03", 4, "540", 3.50m, "09:22"),
            ("2026-12-02", "002-01-02", 5, "889", 3.00m, "09:40"),
            ("2026-12-02", "003-01-01", 6, "208", 2.00m, "10:05"),
            ("2026-12-02", "003-01-02", 7, "263", 2.00m, "10:35"),
            ("2026-12-03", "001-01-01", 1, "318", 3.75m, "08:00"),
            ("2026-12-03", "002-01-01", 2, "208", 2.00m, "08:30"),
            ("2026-12-03", "001-01-02", 3, "526", 3.75m, "08:45"),
            ("2026-12-03", "002-01-02", 4, "615", 3.00m, "09:05"),
            ("2026-12-03", "001-01-03", 5, "431", 3.50m, "09:20"),
            ("2026-12-03", "002-02-01", 6, "157", 4.00m, "13:00"),
            ("2026-12-03", "002-02-02", 7, "702", 3.50m, "13:30"),
            ("2026-12-04", "001-01-01", 1, "318", 3.75m, "08:00"),
            ("2026-12-04", "001-01-02", 2, "526", 3.75m, "08:25"),
            ("2026-12-04", "001-01-03", 3, "431", 3.00m, "08:50"),
            ("2026-12-04", "002-01-01", 4, "889", 4.00m, "09:30"),
            ("2026-12-04", "002-01-02", 5, "263", 3.75m, "09:55"),
            ("2026-12-04", "002-01-03", 6, "540", 2.00m, "10:20"),
            ("2026-12-04", "003-01-01", 7, "157", 3.50m, "13:00"),
            ("2026-12-04", "003-01-02", 8, "702", 3.00m, "13:25"),
            ("2026-12-07", "001-01-01", 1, "615", 3.00m, "08:30"),
            ("2026-12-07", "002-01-01", 2, "208", 4.00m, "09:00"),
            ("2026-12-07", "001-01-02", 3, "889", 3.00m, "09:10"),
            ("2026-12-07", "002-01-02", 4, "263", 3.75m, "09:30"),
            ("2026-12-07", "003-01-01", 5, "157", 4.00m, "10:00"),
            ("2026-12-07", "002-01-03", 6, "540", 2.00m, "10:15"),
            ("2026-12-07", "003-01-02", 7, "702", 3.50m, "10:30"),
        };
        foreach (var r in rows)
        {
            DenpyoKey key = DenpyoKey.Parse(r.Bi, r.No) ?? throw new ArgumentException("伝票のキーの形が違います: " + r.No);
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_JISSEKI (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, KEIYAKU_CD, HAIGO_NO, SHA_BAN, SEIZO_RYO, HATSU_JIKOKU, " +
                "TOJITSU_RUIKEI_DAISU) " +
                "SELECT Y.SHUKKA_BI, Y.SHUKKA_NO, Y.EDABAN, @RUIKEI_DAISU, Y.KEIYAKU_CD, Y.HAIGO_NO, @SHABAN, @SEIZO, @JIKOKU, @TOJITSU " +
                "FROM T_YOTEI Y WHERE " + YoteiKey.Where("Y"),
                key.P(DbAccess.P("@SHABAN", r.ShaBan), DbAccess.P("@SEIZO", r.Seizo), DbAccess.P("@JIKOKU", r.Jikoku),
                    DbAccess.P("@TOJITSU", r.Tojitsu)));
        }
    }

    /// <summary>
    /// 動荷重（12/01、12/02、12/03）。伝票は計量時刻の順に並べている。ビンの並びは配合ごと（その配合で使うビンだけ）。
    /// 引数は 出荷日、伝票のキーの文字（出荷No-枝番-累計台数）、バッチ数（伝票の中の番号）、当日累計バッチ数（その日の製造順の通し番号）、計量時刻、練量、ビンの並び、設定値、計量値、表面水率
    /// </summary>
    private static void InsertDokaju1(SqliteConnection cn, SqliteTransaction tran)
    {
        // ---- 2026-12-01 ----
        // 001-01-01（12/01 発 08:20、A04163） 設計書の1件目（テストの期待値に使う）
        InsertBatch(cn, tran, "2026-12-01", "001-01-01", 1, 1, "08:12", 2.00m, BINS_A04163,
            new[] { 614m, 273.1m, 698m, 618m, 450m, 1105m, 912m, 6.14m, 3.06m },
            new[] { 614m, 269.7m, 693m, 616m, 442m, 1102m, 918m, 6.08m, 3.04m },
            new decimal?[] { null, null, 2.6m, 3.4m, 5.1m, 0.6m, 1.3m, null, null });
        InsertBatch(cn, tran, "2026-12-01", "001-01-01", 2, 2, "08:16", 1.75m, BINS_A04163,
            new[] { 537m, 247.3m, 608m, 539m, 392m, 967m, 795m, 5.37m, 2.68m },
            new[] { 535m, 245.8m, 607m, 542m, 384m, 963m, 804m, 5.38m, 2.65m },
            new decimal?[] { null, null, 2.2m, 3.0m, 4.7m, 0.6m, 1.0m, null, null });
        // 001-01-02（12/01 発 08:42、A04163）
        InsertBatch(cn, tran, "2026-12-01", "001-01-02", 1, 3, "08:33", 2.00m, BINS_A04163,
            new[] { 614m, 274.6m, 697m, 618m, 449m, 1106m, 911m, 6.14m, 3.06m },
            new[] { 612m, 273.7m, 698m, 621m, 447m, 1109m, 907m, 6.12m, 3.08m },
            new decimal?[] { null, null, 2.5m, 3.3m, 5.0m, 0.7m, 1.2m, null, null });
        InsertBatch(cn, tran, "2026-12-01", "001-01-02", 2, 4, "08:37", 1.50m, BINS_A04163,
            new[] { 461m, 209.2m, 522m, 462m, 336m, 829m, 682m, 4.61m, 2.30m },
            new[] { 461m, 206.8m, 527m, 461m, 339m, 827m, 685m, 4.61m, 2.29m },
            new decimal?[] { null, null, 2.3m, 3.1m, 4.8m, 0.7m, 1.1m, null, null });
        // 001-02-01（12/01 発 09:00、A02418）
        InsertBatch(cn, tran, "2026-12-01", "001-02-01", 1, 5, "08:51", 2.00m, BINS_A02418,
            new[] { 670m, 297.8m, 687m, 608m, 426m, 1224m, 656m, 6.70m, 3.34m },
            new[] { 669m, 298.3m, 683m, 611m, 423m, 1226m, 648m, 6.70m, 3.37m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 0.9m, null, null });
        InsertBatch(cn, tran, "2026-12-01", "001-02-01", 2, 6, "08:55", 2.00m, BINS_A02418,
            new[] { 670m, 293.6m, 688m, 609m, 424m, 1227m, 657m, 6.70m, 3.34m },
            new[] { 670m, 294.5m, 687m, 615m, 422m, 1234m, 653m, 6.72m, 3.33m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.1m, null, null });
        // 001-02-02（12/01 発 09:30、A02418）
        InsertBatch(cn, tran, "2026-12-01", "001-02-02", 1, 7, "09:21", 2.00m, BINS_A02418,
            new[] { 670m, 294.2m, 689m, 606m, 424m, 1228m, 658m, 6.70m, 3.34m },
            new[] { 672m, 294.0m, 695m, 604m, 427m, 1221m, 660m, 6.67m, 3.35m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.2m, null, null });
        InsertBatch(cn, tran, "2026-12-01", "001-02-02", 2, 8, "09:25", 1.50m, BINS_A02418,
            new[] { 503m, 222.3m, 514m, 455m, 319m, 923m, 491m, 5.03m, 2.51m },
            new[] { 501m, 222.4m, 509m, 456m, 322m, 921m, 495m, 5.01m, 2.52m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 0.7m, null, null });
        // 002-01-01（12/01 発 09:45、A01808）
        InsertBatch(cn, tran, "2026-12-01", "002-01-01", 1, 9, "09:36", 2.00m, BINS_A01808,
            new[] { 548m, 246.8m, 1050m, 809m, 1241m, 827m, 5.48m },
            new[] { 548m, 246.1m, 1048m, 816m, 1239m, 834m, 5.47m },
            new decimal?[] { null, null, 3.3m, 4.8m, 0.9m, 0.8m, null });
        InsertBatch(cn, tran, "2026-12-01", "002-01-01", 2, 10, "09:40", 2.00m, BINS_A01808,
            new[] { 548m, 239.1m, 1052m, 811m, 1244m, 828m, 5.48m },
            new[] { 549m, 238.7m, 1055m, 804m, 1246m, 820m, 5.48m },
            new decimal?[] { null, null, 3.5m, 5.0m, 1.1m, 1.0m, null });
        // 001-02-03（12/01 発 10:00、A02418）
        InsertBatch(cn, tran, "2026-12-01", "001-02-03", 1, 11, "09:54", 2.00m, BINS_A02418,
            new[] { 670m, 293.6m, 688m, 609m, 424m, 1227m, 657m, 6.70m, 3.34m },
            new[] { 669m, 294.0m, 682m, 611m, 420m, 1227m, 664m, 6.69m, 3.37m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.1m, null, null });
        // 002-01-02（12/01 発 10:15、A01808）
        InsertBatch(cn, tran, "2026-12-01", "002-01-02", 1, 12, "10:06", 1.50m, BINS_A01808,
            new[] { 411m, 181.5m, 786m, 606m, 936m, 619m, 4.11m },
            new[] { 412m, 181.3m, 791m, 602m, 940m, 614m, 4.11m },
            new decimal?[] { null, null, 3.2m, 4.7m, 1.5m, 0.7m, null });
        InsertBatch(cn, tran, "2026-12-01", "002-01-02", 2, 13, "10:10", 1.50m, BINS_A01808,
            new[] { 411m, 182.2m, 788m, 607m, 932m, 621m, 4.11m },
            new[] { 410m, 182.2m, 795m, 606m, 939m, 619m, 4.12m },
            new decimal?[] { null, null, 3.4m, 4.9m, 1.0m, 0.9m, null });

        // ---- 2026-12-02 ----
        // 001-01-01（12/02 発 08:00、A02418）
        InsertBatch(cn, tran, "2026-12-02", "001-01-01", 1, 1, "07:51", 2.00m, BINS_A02418,
            new[] { 670m, 294.3m, 687m, 609m, 426m, 1225m, 657m, 6.70m, 3.34m },
            new[] { 670m, 295.2m, 686m, 614m, 424m, 1232m, 652m, 6.72m, 3.33m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.0m, null, null });
        InsertBatch(cn, tran, "2026-12-02", "001-01-01", 2, 2, "07:55", 2.00m, BINS_A02418,
            new[] { 670m, 294.2m, 689m, 606m, 424m, 1228m, 658m, 6.70m, 3.34m },
            new[] { 671m, 293.5m, 690m, 600m, 424m, 1240m, 656m, 6.73m, 3.34m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.2m, null, null });
        // 001-01-02（12/02 発 08:30、A02418）
        InsertBatch(cn, tran, "2026-12-02", "001-01-02", 1, 3, "08:21", 2.00m, BINS_A02418,
            new[] { 670m, 295.3m, 685m, 606m, 425m, 1229m, 658m, 6.70m, 3.34m },
            new[] { 668m, 295.5m, 678m, 607m, 429m, 1227m, 663m, 6.68m, 3.36m },
            new decimal?[] { null, null, 2.2m, 3.1m, 4.6m, 0.9m, 1.3m, null, null });
        InsertBatch(cn, tran, "2026-12-02", "001-01-02", 2, 4, "08:25", 1.75m, BINS_A02418,
            new[] { 586m, 256.2m, 600m, 531m, 372m, 1077m, 573m, 5.86m, 2.92m },
            new[] { 585m, 256.7m, 596m, 534m, 369m, 1079m, 567m, 5.86m, 2.95m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.8m, null, null });
        // 002-01-01（12/02 発 09:10、A05301） 水を計り過ぎて不合格（差 +3%）
        InsertBatch(cn, tran, "2026-12-02", "002-01-01", 1, 5, "09:01", 1.50m, BINS_A05301,
            new[] { 548m, 207.2m, 787m, 532m, 1445m, 4.94m, 3.29m },
            new[] { 549m, 213.3m, 785m, 529m, 1441m, 4.92m, 3.30m },
            new decimal?[] { null, null, 2.5m, 4.0m, 1.0m, null, null });
        InsertBatch(cn, tran, "2026-12-02", "002-01-01", 2, 6, "09:05", 1.50m, BINS_A05301,
            new[] { 548m, 207.2m, 787m, 532m, 1445m, 4.94m, 3.29m },
            new[] { 547m, 213.4m, 790m, 535m, 1447m, 4.94m, 3.28m },
            new decimal?[] { null, null, 2.5m, 4.0m, 1.0m, null, null });
        // 001-01-03（12/02 発 09:22、A02418）
        InsertBatch(cn, tran, "2026-12-02", "001-01-03", 1, 7, "09:13", 2.00m, BINS_A02418,
            new[] { 670m, 294.2m, 689m, 606m, 424m, 1228m, 658m, 6.70m, 3.34m },
            new[] { 670m, 294.9m, 686m, 610m, 421m, 1233m, 652m, 6.71m, 3.33m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.2m, null, null });
        InsertBatch(cn, tran, "2026-12-02", "001-01-03", 2, 8, "09:17", 1.50m, BINS_A02418,
            new[] { 503m, 222.3m, 514m, 455m, 319m, 923m, 491m, 5.03m, 2.51m },
            new[] { 502m, 221.6m, 514m, 461m, 318m, 930m, 489m, 5.04m, 2.50m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 0.7m, null, null });
        // 002-01-02（12/02 発 09:40、A05301）
        InsertBatch(cn, tran, "2026-12-02", "002-01-02", 1, 9, "09:31", 1.50m, BINS_A05301,
            new[] { 548m, 202.4m, 786m, 536m, 1447m, 4.94m, 3.29m },
            new[] { 546m, 202.4m, 794m, 535m, 1459m, 4.92m, 3.30m },
            new decimal?[] { null, null, 2.4m, 4.8m, 1.1m, null, null });
        InsertBatch(cn, tran, "2026-12-02", "002-01-02", 2, 10, "09:35", 1.50m, BINS_A05301,
            new[] { 548m, 207.0m, 788m, 537m, 1440m, 4.94m, 3.29m },
            new[] { 547m, 207.2m, 781m, 538m, 1426m, 4.93m, 3.31m },
            new decimal?[] { null, null, 2.6m, 5.0m, 0.6m, null, null });
        // 003-01-01（12/02 発 10:05、B02418）
        InsertBatch(cn, tran, "2026-12-02", "003-01-01", 1, 11, "09:58", 2.00m, BINS_B02418,
            new[] { 772m, 60m, 283.9m, 900m, 733m, 1967m, 7.72m },
            new[] { 772m, 61m, 284.7m, 899m, 736m, 1973m, 7.72m },
            new decimal?[] { null, null, null, 3.5m, 3.0m, 1.0m, null });
        // 003-01-02（12/02 発 10:35、B02418）
        InsertBatch(cn, tran, "2026-12-02", "003-01-02", 1, 12, "10:28", 2.00m, BINS_B02418,
            new[] { 772m, 60m, 283.2m, 890m, 735m, 1977m, 7.72m },
            new[] { 770m, 61m, 282.7m, 895m, 729m, 1982m, 7.66m },
            new decimal?[] { null, null, null, 2.3m, 3.2m, 1.5m, null });

        // ---- 2026-12-03 ----
        // 001-01-01（12/03 発 08:00、A04163）
        InsertBatch(cn, tran, "2026-12-03", "001-01-01", 1, 1, "07:51", 2.00m, BINS_A04163,
            new[] { 614m, 272.6m, 702m, 619m, 449m, 1105m, 910m, 6.14m, 3.06m },
            new[] { 615m, 272.3m, 708m, 618m, 453m, 1098m, 913m, 6.10m, 3.07m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        InsertBatch(cn, tran, "2026-12-03", "001-01-01", 2, 2, "07:55", 1.75m, BINS_A04163,
            new[] { 537m, 238.3m, 615m, 539m, 391m, 968m, 798m, 5.37m, 2.68m },
            new[] { 535m, 238.4m, 609m, 540m, 396m, 967m, 803m, 5.35m, 2.69m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        // 002-01-01（12/03 発 08:30、B02418）
        InsertBatch(cn, tran, "2026-12-03", "002-01-01", 1, 3, "08:24", 2.00m, BINS_B02418,
            new[] { 772m, 60m, 286.7m, 889m, 734m, 1975m, 7.72m },
            new[] { 771m, 61m, 286.7m, 899m, 734m, 1992m, 7.69m },
            new decimal?[] { null, null, null, 2.2m, 3.1m, 1.4m, null });
        // 001-01-02（12/03 発 08:45、A04163） セメントを計り過ぎて不合格（差 +2%）
        InsertBatch(cn, tran, "2026-12-03", "001-01-02", 1, 4, "08:36", 2.00m, BINS_A04163,
            new[] { 614m, 276.3m, 701m, 618m, 449m, 1103m, 909m, 6.14m, 3.06m },
            new[] { 625m, 276.5m, 695m, 620m, 445m, 1104m, 917m, 6.12m, 3.08m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null, null });
        InsertBatch(cn, tran, "2026-12-03", "001-01-02", 2, 5, "08:40", 1.75m, BINS_A04163,
            new[] { 537m, 237.9m, 615m, 542m, 391m, 967m, 797m, 5.37m, 2.68m },
            new[] { 547m, 238.4m, 613m, 546m, 389m, 972m, 790m, 5.37m, 2.66m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null, null });
        // 002-01-02（12/03 発 09:05、B02418） 混和材①を計り過ぎて不合格（〔A〕29.6、〔B〕30.5、差 +3%。基準 ±2%）
        InsertBatch(cn, tran, "2026-12-03", "002-01-02", 1, 6, "08:56", 1.50m, BINS_B02418,
            new[] { 579m, 45m, 213.1m, 671m, 550m, 1480m, 5.79m },
            new[] { 580m, 46m, 213.5m, 667m, 552m, 1469m, 5.80m },
            new decimal?[] { null, null, null, 2.8m, 3.0m, 1.3m, null });
        InsertBatch(cn, tran, "2026-12-03", "002-01-02", 2, 7, "09:00", 1.50m, BINS_B02418,
            new[] { 579m, 45m, 212.4m, 668m, 551m, 1483m, 5.79m },
            new[] { 577m, 47m, 213.0m, 667m, 555m, 1478m, 5.81m },
            new decimal?[] { null, null, null, 2.3m, 3.2m, 1.5m, null });
        // 001-01-03（12/03 発 09:20、A04163）
        InsertBatch(cn, tran, "2026-12-03", "001-01-03", 1, 8, "09:11", 2.00m, BINS_A04163,
            new[] { 614m, 272.3m, 700m, 618m, 449m, 1110m, 908m, 6.14m, 3.06m },
            new[] { 613m, 273.0m, 700m, 624m, 447m, 1117m, 902m, 6.14m, 3.06m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        InsertBatch(cn, tran, "2026-12-03", "001-01-03", 2, 9, "09:15", 1.50m, BINS_A04163,
            new[] { 461m, 204.4m, 526m, 464m, 337m, 828m, 682m, 4.61m, 2.30m },
            new[] { 461m, 203.9m, 527m, 460m, 337m, 837m, 681m, 4.62m, 2.29m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        // 002-02-01（12/03 発 13:00、A01808） セメントの差がちょうど +1%（境界。合格）
        InsertBatch(cn, tran, "2026-12-03", "002-02-01", 1, 10, "12:51", 2.00m, BINS_A01808,
            new[] { 548m, 240.7m, 1053m, 806m, 1245m, 829m, 5.48m },
            new[] { 553m, 240.8m, 1041m, 805m, 1257m, 827m, 5.51m },
            new decimal?[] { null, null, 3.6m, 4.4m, 1.2m, 1.1m, null });
        InsertBatch(cn, tran, "2026-12-03", "002-02-01", 2, 11, "12:55", 2.00m, BINS_A01808,
            new[] { 548m, 240.1m, 1047m, 808m, 1247m, 831m, 5.48m },
            new[] { 554m, 240.5m, 1040m, 810m, 1237m, 833m, 5.45m },
            new decimal?[] { null, null, 3.1m, 4.6m, 1.4m, 1.3m, null });
        // 002-02-02（12/03 発 13:30、A01808）
        InsertBatch(cn, tran, "2026-12-03", "002-02-02", 1, 12, "13:21", 2.00m, BINS_A01808,
            new[] { 548m, 242.0m, 1049m, 808m, 1248m, 826m, 5.48m },
            new[] { 549m, 241.6m, 1051m, 802m, 1251m, 818m, 5.48m },
            new decimal?[] { null, null, 3.2m, 4.7m, 1.5m, 0.7m, null });
        InsertBatch(cn, tran, "2026-12-03", "002-02-02", 2, 13, "13:25", 1.50m, BINS_A01808,
            new[] { 411m, 182.2m, 788m, 607m, 932m, 621m, 4.11m },
            new[] { 412m, 182.1m, 793m, 605m, 938m, 617m, 4.12m },
            new decimal?[] { null, null, 3.4m, 4.9m, 1.0m, 0.9m, null });
    }

    /// <summary>
    /// 動荷重（12/04、12/07）。伝票は計量時刻の順に並べている。ビンの並びは配合ごと（その配合で使うビンだけ）。
    /// 引数は 出荷日、伝票のキーの文字（出荷No-枝番-累計台数）、バッチ数（伝票の中の番号）、当日累計バッチ数（その日の製造順の通し番号）、計量時刻、練量、ビンの並び、設定値、計量値、表面水率
    /// </summary>
    private static void InsertDokaju2(SqliteConnection cn, SqliteTransaction tran)
    {
        // ---- 2026-12-04 ----
        // 001-01-01（12/04 発 08:00、A04163）
        InsertBatch(cn, tran, "2026-12-04", "001-01-01", 1, 1, "07:51", 2.00m, BINS_A04163,
            new[] { 614m, 272.6m, 702m, 619m, 449m, 1105m, 910m, 6.14m, 3.06m },
            new[] { 613m, 273.2m, 699m, 624m, 447m, 1109m, 902m, 6.14m, 3.05m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.1m, null, null });
        InsertBatch(cn, tran, "2026-12-04", "001-01-01", 2, 2, "07:55", 1.75m, BINS_A04163,
            new[] { 537m, 238.3m, 615m, 539m, 391m, 968m, 798m, 5.37m, 2.68m },
            new[] { 536m, 237.6m, 615m, 545m, 391m, 977m, 794m, 5.38m, 2.67m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.3m, null, null });
        // 001-01-02（12/04 発 08:25、A04163）
        InsertBatch(cn, tran, "2026-12-04", "001-01-02", 1, 3, "08:16", 2.00m, BINS_A04163,
            new[] { 614m, 273.4m, 699m, 617m, 448m, 1108m, 913m, 6.14m, 3.06m },
            new[] { 611m, 273.4m, 706m, 616m, 452m, 1104m, 917m, 6.11m, 3.08m },
            new decimal?[] { null, null, 2.2m, 3.1m, 4.6m, 0.9m, 1.4m, null, null });
        InsertBatch(cn, tran, "2026-12-04", "001-01-02", 2, 4, "08:20", 1.75m, BINS_A04163,
            new[] { 537m, 238.3m, 613m, 541m, 392m, 971m, 795m, 5.37m, 2.68m },
            new[] { 535m, 238.5m, 608m, 542m, 389m, 972m, 802m, 5.35m, 2.69m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.9m, null, null });
        // 001-01-03（12/04 発 08:50、A04163）
        InsertBatch(cn, tran, "2026-12-04", "001-01-03", 1, 5, "08:41", 1.50m, BINS_A04163,
            new[] { 461m, 207.2m, 526m, 464m, 337m, 828m, 682m, 4.61m, 2.30m },
            new[] { 461m, 206.7m, 527m, 459m, 337m, 836m, 680m, 4.62m, 2.29m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 1.0m, null, null });
        InsertBatch(cn, tran, "2026-12-04", "001-01-03", 2, 6, "08:45", 1.50m, BINS_A04163,
            new[] { 461m, 203.9m, 527m, 465m, 335m, 829m, 683m, 4.61m, 2.30m },
            new[] { 461m, 203.7m, 530m, 462m, 336m, 822m, 684m, 4.57m, 2.30m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.2m, null, null });
        // 002-01-01（12/04 発 09:30、A02418）
        InsertBatch(cn, tran, "2026-12-04", "002-01-01", 1, 7, "09:21", 2.00m, BINS_A02418,
            new[] { 670m, 294.2m, 689m, 606m, 424m, 1228m, 658m, 6.70m, 3.34m },
            new[] { 669m, 294.7m, 685m, 608m, 421m, 1230m, 650m, 6.70m, 3.37m },
            new decimal?[] { null, null, 2.8m, 3.0m, 4.5m, 0.8m, 1.2m, null, null });
        InsertBatch(cn, tran, "2026-12-04", "002-01-01", 2, 8, "09:25", 2.00m, BINS_A02418,
            new[] { 670m, 296.4m, 685m, 607m, 425m, 1230m, 655m, 6.70m, 3.34m },
            new[] { 670m, 297.3m, 684m, 613m, 423m, 1237m, 650m, 6.72m, 3.33m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 0.7m, null, null });
        // 002-01-02（12/04 発 09:55、A02418）
        InsertBatch(cn, tran, "2026-12-04", "002-01-02", 1, 9, "09:46", 2.00m, BINS_A02418,
            new[] { 670m, 292.8m, 686m, 607m, 425m, 1231m, 655m, 6.70m, 3.34m },
            new[] { 672m, 292.6m, 691m, 606m, 428m, 1224m, 658m, 6.67m, 3.35m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.8m, null, null });
        InsertBatch(cn, tran, "2026-12-04", "002-01-02", 2, 10, "09:50", 1.75m, BINS_A02418,
            new[] { 586m, 257.5m, 601m, 533m, 373m, 1072m, 574m, 5.86m, 2.92m },
            new[] { 585m, 257.7m, 595m, 533m, 377m, 1070m, 579m, 5.85m, 2.94m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.0m, null, null });
        // 002-01-03（12/04 発 10:20、A02418）
        InsertBatch(cn, tran, "2026-12-04", "002-01-03", 1, 11, "10:14", 2.00m, BINS_A02418,
            new[] { 670m, 293.6m, 688m, 609m, 424m, 1227m, 657m, 6.70m, 3.34m },
            new[] { 670m, 292.7m, 688m, 616m, 423m, 1237m, 654m, 6.72m, 3.34m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.1m, null, null });
        // 003-01-01（12/04 発 13:00、A05301） 混和剤②が足りず不合格（差 -4%）
        InsertBatch(cn, tran, "2026-12-04", "003-01-01", 1, 12, "12:51", 2.00m, BINS_A05301,
            new[] { 730m, 273.5m, 1048m, 714m, 1927m, 6.58m, 4.38m },
            new[] { 730m, 273.8m, 1039m, 715m, 1908m, 6.58m, 4.21m },
            new decimal?[] { null, null, 2.3m, 4.7m, 1.0m, null, null });
        InsertBatch(cn, tran, "2026-12-04", "003-01-01", 2, 13, "12:55", 1.50m, BINS_A05301,
            new[] { 548m, 209.7m, 787m, 537m, 1438m, 4.94m, 3.29m },
            new[] { 548m, 210.2m, 784m, 540m, 1429m, 4.94m, 3.16m },
            new decimal?[] { null, null, 2.5m, 4.9m, 0.5m, null, null });
        // 003-01-02（12/04 発 13:25、A05301）
        InsertBatch(cn, tran, "2026-12-04", "003-01-02", 1, 14, "13:16", 1.50m, BINS_A05301,
            new[] { 548m, 207.0m, 788m, 537m, 1440m, 4.94m, 3.29m },
            new[] { 549m, 206.8m, 792m, 534m, 1446m, 4.91m, 3.29m },
            new decimal?[] { null, null, 2.6m, 5.0m, 0.6m, null, null });
        InsertBatch(cn, tran, "2026-12-04", "003-01-02", 2, 15, "13:20", 1.50m, BINS_A05301,
            new[] { 548m, 205.2m, 790m, 535m, 1442m, 4.94m, 3.29m },
            new[] { 546m, 205.2m, 797m, 534m, 1455m, 4.92m, 3.30m },
            new decimal?[] { null, null, 2.8m, 4.5m, 0.8m, null, null });

        // ---- 2026-12-07 ----
        // 001-01-01（12/07 発 08:30、A05301）
        InsertBatch(cn, tran, "2026-12-07", "001-01-01", 1, 1, "08:21", 1.50m, BINS_A05301,
            new[] { 548m, 207.8m, 785m, 535m, 1444m, 4.94m, 3.29m },
            new[] { 548m, 208.4m, 782m, 539m, 1438m, 4.95m, 3.28m },
            new decimal?[] { null, null, 2.2m, 4.6m, 0.9m, null, null });
        InsertBatch(cn, tran, "2026-12-07", "001-01-01", 2, 2, "08:25", 1.50m, BINS_A05301,
            new[] { 548m, 202.4m, 786m, 536m, 1447m, 4.94m, 3.29m },
            new[] { 549m, 201.9m, 788m, 531m, 1447m, 4.96m, 3.29m },
            new decimal?[] { null, null, 2.4m, 4.8m, 1.1m, null, null });
        // 002-01-01（12/07 発 09:00、A02418）
        InsertBatch(cn, tran, "2026-12-07", "002-01-01", 1, 3, "08:51", 2.00m, BINS_A02418,
            new[] { 670m, 297.8m, 687m, 608m, 426m, 1224m, 656m, 6.70m, 3.34m },
            new[] { 668m, 298.0m, 680m, 609m, 430m, 1222m, 660m, 6.68m, 3.36m },
            new decimal?[] { null, null, 2.5m, 3.4m, 4.9m, 0.5m, 0.9m, null, null });
        InsertBatch(cn, tran, "2026-12-07", "002-01-01", 2, 4, "08:55", 2.00m, BINS_A02418,
            new[] { 670m, 293.6m, 688m, 609m, 424m, 1227m, 657m, 6.70m, 3.34m },
            new[] { 669m, 294.1m, 684m, 612m, 421m, 1229m, 650m, 6.70m, 3.37m },
            new decimal?[] { null, null, 2.7m, 3.6m, 4.4m, 0.7m, 1.1m, null, null });
        // 001-01-02（12/07 発 09:10、A05301）
        InsertBatch(cn, tran, "2026-12-07", "001-01-02", 1, 5, "09:01", 1.50m, BINS_A05301,
            new[] { 548m, 205.2m, 790m, 535m, 1442m, 4.94m, 3.29m },
            new[] { 549m, 204.8m, 792m, 531m, 1446m, 4.90m, 3.29m },
            new decimal?[] { null, null, 2.8m, 4.5m, 0.8m, null, null });
        InsertBatch(cn, tran, "2026-12-07", "001-01-02", 2, 6, "09:05", 1.50m, BINS_A05301,
            new[] { 548m, 205.1m, 786m, 536m, 1445m, 4.94m, 3.29m },
            new[] { 550m, 205.0m, 791m, 534m, 1454m, 4.91m, 3.30m },
            new decimal?[] { null, null, 2.3m, 4.7m, 1.0m, null, null });
        // 002-01-02（12/07 発 09:30、A02418）
        InsertBatch(cn, tran, "2026-12-07", "002-01-02", 1, 7, "09:21", 2.00m, BINS_A02418,
            new[] { 670m, 292.8m, 686m, 607m, 425m, 1231m, 655m, 6.70m, 3.34m },
            new[] { 670m, 293.5m, 683m, 612m, 422m, 1236m, 650m, 6.71m, 3.33m },
            new decimal?[] { null, null, 2.4m, 3.3m, 4.8m, 1.1m, 0.8m, null, null });
        InsertBatch(cn, tran, "2026-12-07", "002-01-02", 2, 8, "09:25", 1.75m, BINS_A02418,
            new[] { 586m, 257.5m, 601m, 533m, 373m, 1072m, 574m, 5.86m, 2.92m },
            new[] { 586m, 256.7m, 601m, 538m, 372m, 1081m, 572m, 5.88m, 2.92m },
            new decimal?[] { null, null, 2.6m, 3.5m, 5.0m, 0.6m, 1.0m, null, null });
        // 003-01-01（12/07 発 10:00、A01808）
        InsertBatch(cn, tran, "2026-12-07", "003-01-01", 1, 9, "09:51", 2.00m, BINS_A01808,
            new[] { 548m, 240.7m, 1053m, 806m, 1245m, 829m, 5.48m },
            new[] { 546m, 240.7m, 1063m, 803m, 1255m, 826m, 5.50m },
            new decimal?[] { null, null, 3.6m, 4.4m, 1.2m, 1.1m, null });
        InsertBatch(cn, tran, "2026-12-07", "003-01-01", 2, 10, "09:55", 2.00m, BINS_A01808,
            new[] { 548m, 240.1m, 1047m, 808m, 1247m, 831m, 5.48m },
            new[] { 547m, 240.4m, 1038m, 809m, 1235m, 831m, 5.51m },
            new decimal?[] { null, null, 3.1m, 4.6m, 1.4m, 1.3m, null });
        // 002-01-03（12/07 発 10:15、A02418）
        InsertBatch(cn, tran, "2026-12-07", "002-01-03", 1, 11, "10:09", 2.00m, BINS_A02418,
            new[] { 670m, 296.4m, 685m, 607m, 425m, 1230m, 655m, 6.70m, 3.34m },
            new[] { 671m, 295.7m, 686m, 602m, 425m, 1242m, 653m, 6.73m, 3.34m },
            new decimal?[] { null, null, 2.3m, 3.2m, 4.7m, 1.0m, 0.7m, null, null });
        // 003-01-02（12/07 発 10:30、A01808）
        InsertBatch(cn, tran, "2026-12-07", "003-01-02", 1, 12, "10:21", 2.00m, BINS_A01808,
            new[] { 548m, 239.1m, 1052m, 811m, 1244m, 828m, 5.48m },
            new[] { 547m, 239.5m, 1045m, 813m, 1234m, 830m, 5.45m },
            new decimal?[] { null, null, 3.5m, 5.0m, 1.1m, 1.0m, null });
        InsertBatch(cn, tran, "2026-12-07", "003-01-02", 2, 13, "10:25", 1.50m, BINS_A01808,
            new[] { 411m, 183.0m, 785m, 605m, 934m, 622m, 4.11m },
            new[] { 411m, 183.5m, 782m, 610m, 931m, 626m, 4.10m },
            new decimal?[] { null, null, 3.0m, 4.5m, 1.3m, 1.2m, null });
    }
    /// <summary>
    /// 1バッチ分を入れる。batchNo はバッチ数（その伝票の中の番号。1、2）、ruikeiBatchNo は当日累計バッチ数（その出荷日の製造順の通し番号）、
    /// keiryoJikoku はそのバッチの計量時刻（伝票の発時刻より前）
    /// </summary>
    private static void InsertBatch(SqliteConnection cn, SqliteTransaction tran, string shukkaBi, string denpyoNo, int batchNo, int ruikeiBatchNo,
        string keiryoJikoku, decimal neriRyo, int[] bins, decimal[] settei, decimal[] keiryo, decimal?[] hyomensui)
    {
        DenpyoKey key = DenpyoKey.Parse(shukkaBi, denpyoNo) ?? throw new ArgumentException("伝票のキーの形が違います: " + denpyoNo);
        for (int i = 0; i < bins.Length; i++)
        {
            DbAccess.Execute(cn, tran,
                "INSERT INTO T_DOKAJU (SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU, BATCH_NO, BIN_NO, RUIKEI_BATCH_NO, KEIRYO_JIKOKU, " +
                "NERI_RYO, SETTEI_CHI, KEIRYO_CHI, HYOMENSUI_RITSU) " +
                "VALUES (@SHUKKA_BI, @SHUKKA_NO, @EDABAN, @RUIKEI_DAISU, @BATCH, @BIN, @RUIKEI, @JIKOKU, @NERI, @SETTEI, @KEIRYO, @HYOMENSUI)",
                key.P(DbAccess.P("@BATCH", batchNo), DbAccess.P("@BIN", bins[i]), DbAccess.P("@RUIKEI", ruikeiBatchNo),
                    DbAccess.P("@JIKOKU", keiryoJikoku), DbAccess.P("@NERI", neriRyo), DbAccess.P("@SETTEI", settei[i]),
                    DbAccess.P("@KEIRYO", keiryo[i]), DbAccess.P("@HYOMENSUI", hyomensui[i])));
        }
    }
}
