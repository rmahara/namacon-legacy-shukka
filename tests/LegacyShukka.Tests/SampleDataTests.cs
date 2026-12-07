using System.Data;
using System.Globalization;
using LegacyShukka.Common;
using LegacyShukka.Master;
using LegacyShukka.Report;

namespace LegacyShukka.Tests;

/// <summary>
/// サンプルデータ（設計書 9）の決まり。
/// 平日5日・1日3件の出荷予定、予定ごとに伝票2〜3件、伝票ごとに1〜2バッチ。不合格は4件、ちょうど境目の合格が1件
/// </summary>
[Collection("DB")]
public sealed class SampleDataTests : GamenTestBase
{
    private static readonly string[] SHUKKA_BI = { "2026-12-01", "2026-12-02", "2026-12-03", "2026-12-04", "2026-12-07" };

    /// <summary>バッチごとに1行（同じバッチのビンの行は同じ値なので1つにまとめる）</summary>
    private static List<DataRow> GetBatch()
    {
        return DbAccess.Query(
            "SELECT J.SHUKKA_BI, J.HATSU_JIKOKU, D.SHUKKA_NO, D.BATCH_NO, " +
            "MIN(D.RUIKEI_BATCH_NO) AS RUIKEI_MIN, MAX(D.RUIKEI_BATCH_NO) AS RUIKEI_MAX, " +
            "MIN(D.KEIRYO_JIKOKU) AS JIKOKU_MIN, MAX(D.KEIRYO_JIKOKU) AS JIKOKU_MAX, MIN(D.NERI_RYO) AS NERI_RYO " +
            "FROM T_DOKAJU D JOIN T_JISSEKI J ON J.SHUKKA_NO = D.SHUKKA_NO " +
            "GROUP BY J.SHUKKA_BI, J.HATSU_JIKOKU, D.SHUKKA_NO, D.BATCH_NO " +
            "ORDER BY J.SHUKKA_BI, MIN(D.KEIRYO_JIKOKU)").Rows.Cast<DataRow>().ToList();
    }

    [Fact]
    public void 出荷予定は平日5日で1日3件()
    {
        var kensu = DbAccess.Query("SELECT SHUKKA_BI, COUNT(*) AS KENSU FROM T_YOTEI GROUP BY SHUKKA_BI ORDER BY SHUKKA_BI")
            .Rows.Cast<DataRow>().ToDictionary(r => DbAccess.ToStr(r["SHUKKA_BI"]), r => DbAccess.ToInt(r["KENSU"]) ?? 0);

        Assert.Equal(SHUKKA_BI, kensu.Keys.ToArray());
        Assert.All(kensu.Values, k => Assert.Equal(3, k));
        Assert.All(kensu.Keys, hi => Assert.DoesNotContain(
            DateTime.ParseExact(hi, "yyyy-MM-dd", CultureInfo.InvariantCulture).DayOfWeek, new[] { DayOfWeek.Saturday, DayOfWeek.Sunday }));
    }

    [Fact]
    public void 出荷日ごとの伝票とバッチの件数()
    {
        var dt = DbAccess.Query(
            "SELECT J.SHUKKA_BI, COUNT(DISTINCT J.SHUKKA_NO) AS DENPYO, COUNT(DISTINCT D.SHUKKA_NO || '-' || D.BATCH_NO) AS BATCH " +
            "FROM T_JISSEKI J LEFT JOIN T_DOKAJU D ON D.SHUKKA_NO = J.SHUKKA_NO GROUP BY J.SHUKKA_BI ORDER BY J.SHUKKA_BI");
        var kensu = dt.Rows.Cast<DataRow>()
            .Select(r => DbAccess.ToStr(r["SHUKKA_BI"]) + " " + DbAccess.ToStr(r["DENPYO"]) + "/" + DbAccess.ToStr(r["BATCH"])).ToArray();

        Assert.Equal(new[] { "2026-12-01 7/13", "2026-12-02 7/12", "2026-12-03 7/13", "2026-12-04 8/15", "2026-12-07 7/13" }, kensu);
    }

    [Fact]
    public void 予定ごとに伝票は2から3件で伝票ごとにバッチは1から2で予定と同じ日と配合()
    {
        var denpyo = DbAccess.Query(
            "SELECT Y.YOTEI_NO, COUNT(*) AS KENSU, SUM(CASE WHEN J.SHUKKA_BI = Y.SHUKKA_BI AND J.HAIGO_NO = Y.HAIGO_NO " +
            "AND J.KEIYAKU_CD = Y.KEIYAKU_CD THEN 1 ELSE 0 END) AS ONAJI " +
            "FROM T_YOTEI Y JOIN T_JISSEKI J ON J.YOTEI_NO = Y.YOTEI_NO GROUP BY Y.YOTEI_NO");
        var batch = DbAccess.Query("SELECT SHUKKA_NO, COUNT(DISTINCT BATCH_NO) AS KENSU FROM T_DOKAJU GROUP BY SHUKKA_NO");

        Assert.Equal(15, denpyo.Rows.Count);
        Assert.All(denpyo.Rows.Cast<DataRow>(), r =>
        {
            Assert.InRange(DbAccess.ToInt(r["KENSU"]) ?? 0, 2, 3);
            Assert.Equal(r["KENSU"], r["ONAJI"]);
        });
        Assert.Equal(36, batch.Rows.Count);
        Assert.All(batch.Rows.Cast<DataRow>(), r => Assert.InRange(DbAccess.ToInt(r["KENSU"]) ?? 0, 1, 2));
        Assert.Equal(66, batch.Rows.Cast<DataRow>().Sum(r => DbAccess.ToInt(r["KENSU"]) ?? 0));
    }

    [Fact]
    public void 当日累計バッチ数は出荷日ごとに計量時刻の順で1からの通し番号()
    {
        foreach (var hi in GetBatch().GroupBy(r => DbAccess.ToStr(r["SHUKKA_BI"])))
        {
            var batch = hi.ToList();
            // 当日累計・計量時刻はバッチ単位の値（同じバッチのビンの行はすべて同じ値）
            Assert.All(batch, r => Assert.Equal(r["RUIKEI_MIN"], r["RUIKEI_MAX"]));
            Assert.All(batch, r => Assert.Equal(r["JIKOKU_MIN"], r["JIKOKU_MAX"]));
            Assert.Equal(Enumerable.Range(1, batch.Count).ToArray(), batch.Select(r => DbAccess.ToInt(r["RUIKEI_MIN"]) ?? 0).ToArray());
            var jikoku = batch.Select(r => DbAccess.ToStr(r["JIKOKU_MIN"])).ToList();
            Assert.All(jikoku.Zip(jikoku.Skip(1)), p => Assert.True(string.CompareOrdinal(p.First, p.Second) < 0, hi.Key + " " + p.First + " → " + p.Second));
        }
    }

    [Fact]
    public void バッチ数は伝票ごとに計量時刻の順で1からの通し番号()
    {
        foreach (var denpyo in GetBatch().GroupBy(r => DbAccess.ToStr(r["SHUKKA_NO"])))
        {
            var batchNo = denpyo.Select(r => DbAccess.ToInt(r["BATCH_NO"]) ?? 0).ToArray();
            Assert.Equal(Enumerable.Range(1, batchNo.Length).ToArray(), batchNo);
        }
        // 設計書 9 の例: 12-01 の 2件目の伝票 901-03 はバッチ数 1、2 で、当日累計は 3、4
        var rei = GetBatch().Where(r => DbAccess.ToStr(r["SHUKKA_NO"]) == "901-03")
            .Select(r => DbAccess.ToStr(r["BATCH_NO"]) + ":" + DbAccess.ToStr(r["RUIKEI_MIN"])).ToArray();
        Assert.Equal(new[] { "1:3", "2:4" }, rei);
    }

    [Fact]
    public void 計量時刻は伝票の発時刻より前で製造量は練量の合計()
    {
        Assert.All(GetBatch(), r => Assert.True(
            string.CompareOrdinal(DbAccess.ToStr(r["JIKOKU_MIN"]), DbAccess.ToStr(r["HATSU_JIKOKU"])) < 0,
            r["SHUKKA_NO"] + " " + r["JIKOKU_MIN"] + " " + r["HATSU_JIKOKU"]));
        var seizo = DbAccess.Query(
            "SELECT J.SHUKKA_NO, J.SEIZO_RYO, (SELECT SUM(B.NERI_RYO) FROM (SELECT DISTINCT BATCH_NO, NERI_RYO FROM T_DOKAJU " +
            "WHERE SHUKKA_NO = J.SHUKKA_NO) B) AS NERI_KEI FROM T_JISSEKI J");
        Assert.All(seizo.Rows.Cast<DataRow>(), r =>
            Assert.Equal(DbAccess.ToDecimal(r["SEIZO_RYO"]), DbAccess.ToDecimal(r["NERI_KEI"])));
    }

    [Fact]
    public void 不合格は4件で伝票と材料と差が設計書どおり()
    {
        var fugokaku = new List<string>();
        foreach (string no in TanniryoCalc.GetShukkaNoList("2000-01-01", "2099-12-31", null, null))
        {
            var k = TanniryoCalc.Sakusei(no);
            for (int i = 0; i < k.Gohi.Count; i++)
            {
                if (k.Gohi[i] == false)
                {
                    fugokaku.Add(no + " " + k.Retsu[i].BinNo + " " + k.Sa[i]!.Value.ToString("+0;-0", CultureInfo.InvariantCulture));
                }
            }
        }

        // 902-01 水（ビン 7）+3%、908-02 セメント（ビン 8）+2%、909-02 混和材①（ビン 9）+4%、912-01 混和剤②（ビン 12）-4%
        Assert.Equal(new[] { "902-01 7 +3", "908-02 8 +2", "909-02 9 +4", "912-01 12 -4" }, fugokaku);
    }

    [Fact]
    public void 境目の910_01はセメントの差がちょうど1パーセントで合格()
    {
        var k = TanniryoCalc.Sakusei("910-01");
        int i = k.Retsu.Single(r => r.BinNo == 8).Index;

        Assert.Equal(270.0m, k.TanniA[i]);
        Assert.Equal(272.7m, k.TanniB[i]);
        Assert.Equal(1m, k.Sa[i]);
        Assert.Equal(1m, k.HanteiKijun[i]);
        Assert.True(k.Gohi[i]);
        Assert.False(k.HasFugokaku);
    }

    [Fact]
    public void 配合の容積割増はすべて初期値で混和材はB02418だけが使う()
    {
        var warimashi = DbAccess.Query("SELECT DISTINCT YOSEKI_WARIMASHI FROM M_HAIGO").Rows.Cast<DataRow>()
            .Select(r => DbAccess.ToDecimal(r["YOSEKI_WARIMASHI"])).ToArray();
        var konwazai = DbAccess.Query(
            "SELECT DISTINCT T.HAIGO_NO FROM M_HAIGO_TANNI T JOIN M_BIN B ON B.BIN_NO = T.BIN_NO WHERE B.ZAIRYO_KBN = @KBN",
            DbAccess.P("@KBN", ZairyoKbn.KONWAZAI)).Rows.Cast<DataRow>().Select(r => DbAccess.ToStr(r["HAIGO_NO"])).ToArray();

        Assert.Equal(new decimal?[] { DbInit.YOSEKI_WARIMASHI_SHOKICHI }, warimashi);
        Assert.Equal(1.015m, DbInit.YOSEKI_WARIMASHI_SHOKICHI);
        Assert.Equal(new[] { "B02418" }, konwazai);
    }

    [Theory]
    [InlineData("A04163")]
    [InlineData("A05301")]
    [InlineData("B02418")]
    [InlineData("A02418")]
    [InlineData("A01808")]
    public void 配合の入力した単位量を反映すると登録済みの配合表単位量と使った比率になる(string haigoNo)
    {
        var rows = FrmHaigo.GetMeisai(haigoNo).Rows.Cast<DataRow>().ToList();
        var nyuryoku = rows.Select(r => new HaigoHanei.HaneiNyuryoku(
            DbAccess.ToInt(r["BIN_NO"]) ?? 0, DbAccess.ToInt(r["ZAIRYO_KBN"]) ?? 0, DbAccess.ToInt(r["KEIRYO_KETA"]) ?? 0,
            DbAccess.ToDecimal(r["HIRITSU"]), DbAccess.ToDecimal(r["HAIGO_RYO"]))).ToList();

        Assert.Null(HaigoHanei.Hanei(nyuryoku, out var kekka));
        Assert.Equal(rows.Select(r => DbAccess.ToDecimal(r["TANNI_RYO"])).ToArray(), kekka.Select(k => k.TanniRyo).ToArray());
        Assert.Equal(rows.Select(r => DbAccess.ToDecimal(r["KONGO_HIRITSU"])).ToArray(), kekka.Select(k => k.KongoHiritsu).ToArray());
    }
}
