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
            "SELECT J.SHUKKA_BI, J.HATSU_JIKOKU, " + DenpyoKey.BangouSql("D") + " AS DENPYO_NO, D.BATCH_NO, " +
            "MIN(D.RUIKEI_BATCH_NO) AS RUIKEI_MIN, MAX(D.RUIKEI_BATCH_NO) AS RUIKEI_MAX, " +
            "MIN(D.KEIRYO_JIKOKU) AS JIKOKU_MIN, MAX(D.KEIRYO_JIKOKU) AS JIKOKU_MAX, MIN(CAST(D.NERI_RYO AS NUMERIC)) AS NERI_RYO " +
            "FROM T_DOKAJU D JOIN T_JISSEKI J ON " + DenpyoKey.On("J", "D") + " " +
            "GROUP BY J.SHUKKA_BI, J.HATSU_JIKOKU, D.SHUKKA_NO, D.EDABAN, D.RUIKEI_DAISU, D.BATCH_NO " +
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
            "SELECT J.SHUKKA_BI, COUNT(DISTINCT " + DenpyoKey.BangouSql("J") + ") AS DENPYO, " +
            "COUNT(DISTINCT " + DenpyoKey.BangouSql("D") + " || '-' || D.BATCH_NO) AS BATCH " +
            "FROM T_JISSEKI J LEFT JOIN T_DOKAJU D ON " + DenpyoKey.On("J", "D") + " GROUP BY J.SHUKKA_BI ORDER BY J.SHUKKA_BI");
        var kensu = dt.Rows.Cast<DataRow>()
            .Select(r => DbAccess.ToStr(r["SHUKKA_BI"]) + " " + DbAccess.ToStr(r["DENPYO"]) + "/" + DbAccess.ToStr(r["BATCH"])).ToArray();

        Assert.Equal(new[] { "2026-12-01 7/13", "2026-12-02 7/12", "2026-12-03 7/13", "2026-12-04 8/15", "2026-12-07 7/13" }, kensu);
    }

    [Fact]
    public void 予定ごとに伝票は2から3件で伝票ごとにバッチは1から2で予定と同じ日と配合()
    {
        var denpyo = DbAccess.Query(
            "SELECT Y.SHUKKA_BI, Y.SHUKKA_NO, Y.EDABAN, COUNT(*) AS KENSU, SUM(CASE WHEN J.HAIGO_NO = Y.HAIGO_NO " +
            "AND J.KEIYAKU_CD = Y.KEIYAKU_CD THEN 1 ELSE 0 END) AS ONAJI, MAX(J.RUIKEI_DAISU) AS RUIKEI_MAX " +
            "FROM T_YOTEI Y JOIN T_JISSEKI J ON " + YoteiKey.On("Y", "J") + " GROUP BY Y.SHUKKA_BI, Y.SHUKKA_NO, Y.EDABAN");
        var batch = DbAccess.Query(
            "SELECT COUNT(DISTINCT BATCH_NO) AS KENSU FROM T_DOKAJU GROUP BY SHUKKA_BI, SHUKKA_NO, EDABAN, RUIKEI_DAISU");

        Assert.Equal(15, denpyo.Rows.Count);
        Assert.All(denpyo.Rows.Cast<DataRow>(), r =>
        {
            Assert.InRange(DbAccess.ToInt(r["KENSU"]) ?? 0, 2, 3);
            Assert.Equal(r["KENSU"], r["ONAJI"]);
            // 累計台数は予定の中で 1 からの通し番号
            Assert.Equal(r["KENSU"], r["RUIKEI_MAX"]);
        });
        Assert.Equal(36, batch.Rows.Count);
        Assert.All(batch.Rows.Cast<DataRow>(), r => Assert.InRange(DbAccess.ToInt(r["KENSU"]) ?? 0, 1, 2));
        Assert.Equal(66, batch.Rows.Cast<DataRow>().Sum(r => DbAccess.ToInt(r["KENSU"]) ?? 0));
    }

    [Fact]
    public void 当日伝票累計台数は出荷日ごとに発時刻順の1からの通し番号()
    {
        var denpyo = DbAccess.Query("SELECT SHUKKA_BI, TOJITSU_RUIKEI_DAISU FROM T_JISSEKI ORDER BY SHUKKA_BI, HATSU_JIKOKU, SHUKKA_NO, EDABAN, RUIKEI_DAISU")
            .Rows.Cast<DataRow>().ToList();

        Assert.All(denpyo, r => Assert.NotEqual(DBNull.Value, r["TOJITSU_RUIKEI_DAISU"]));
        foreach (var hi in denpyo.GroupBy(r => DbAccess.ToStr(r["SHUKKA_BI"])))
        {
            Assert.Equal(Enumerable.Range(1, hi.Count()).Select(n => (int?)n), hi.Select(r => DbAccess.ToInt(r["TOJITSU_RUIKEI_DAISU"])));
        }
    }

    [Fact]
    public void 出荷Noは出荷日ごとに契約ごとの001からの通し番号で枝番は同じ契約の配合違い()
    {
        var yotei = DbAccess.Query("SELECT SHUKKA_BI, SHUKKA_NO, EDABAN, KEIYAKU_CD, HAIGO_NO FROM T_YOTEI ORDER BY SHUKKA_BI, SHUKKA_NO, EDABAN")
            .Rows.Cast<DataRow>().ToList();

        foreach (var hi in yotei.GroupBy(r => DbAccess.ToStr(r["SHUKKA_BI"])))
        {
            var no = hi.GroupBy(r => DbAccess.ToInt(r["SHUKKA_NO"]) ?? 0).ToList();
            Assert.Equal(Enumerable.Range(1, no.Count).ToArray(), no.Select(g => g.Key).ToArray());
            // 出荷No ごとに契約は1つで、ほかの出荷No と同じ契約はない
            Assert.All(no, g => Assert.Single(g.Select(r => DbAccess.ToStr(r["KEIYAKU_CD"])).Distinct()));
            Assert.Equal(no.Count, no.Select(g => DbAccess.ToStr(g.First()["KEIYAKU_CD"])).Distinct().Count());
            // 枝番は 01 からの通し番号で、同じ出荷No の中で配合が違う
            Assert.All(no, g => Assert.Equal(Enumerable.Range(1, g.Count()).ToArray(), g.Select(r => DbAccess.ToInt(r["EDABAN"]) ?? 0).ToArray()));
            Assert.All(no, g => Assert.Equal(g.Count(), g.Select(r => DbAccess.ToStr(r["HAIGO_NO"])).Distinct().Count()));
        }
        // 同じ契約で配合違い（枝番 02）の予定がある日は 2日以上（12/01 の K001、12/03 の K003）
        var edaban2 = yotei.Where(r => DbAccess.ToInt(r["EDABAN"]) == 2)
            .Select(r => DbAccess.ToStr(r["SHUKKA_BI"]) + " " + DbAccess.ToStr(r["KEIYAKU_CD"])).ToArray();
        Assert.Equal(new[] { "2026-12-01 K001", "2026-12-03 K003" }, edaban2);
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
        foreach (var denpyo in GetBatch().GroupBy(r => DbAccess.ToStr(r["SHUKKA_BI"]) + " " + DbAccess.ToStr(r["DENPYO_NO"])))
        {
            var batchNo = denpyo.Select(r => DbAccess.ToInt(r["BATCH_NO"]) ?? 0).ToArray();
            Assert.Equal(Enumerable.Range(1, batchNo.Length).ToArray(), batchNo);
        }
        // 設計書 9 の例: 12-01 の 2件目の伝票 001-01-02 はバッチ数 1、2 で、当日累計は 3、4
        var rei = GetBatch().Where(r => DbAccess.ToStr(r["SHUKKA_BI"]) == "2026-12-01" && DbAccess.ToStr(r["DENPYO_NO"]) == "001-01-02")
            .Select(r => DbAccess.ToStr(r["BATCH_NO"]) + ":" + DbAccess.ToStr(r["RUIKEI_MIN"])).ToArray();
        Assert.Equal(new[] { "1:3", "2:4" }, rei);
    }

    [Fact]
    public void 計量時刻は伝票の発時刻より前で製造量は練量の合計()
    {
        Assert.All(GetBatch(), r => Assert.True(
            string.CompareOrdinal(DbAccess.ToStr(r["JIKOKU_MIN"]), DbAccess.ToStr(r["HATSU_JIKOKU"])) < 0,
            r["SHUKKA_BI"] + " " + r["DENPYO_NO"] + " " + r["JIKOKU_MIN"] + " " + r["HATSU_JIKOKU"]));
        var seizo = DbAccess.Query(
            "SELECT J.SEIZO_RYO, (SELECT SUM(CAST(B.NERI_RYO AS NUMERIC)) FROM (SELECT DISTINCT BATCH_NO, NERI_RYO FROM T_DOKAJU D " +
            "WHERE " + DenpyoKey.On("D", "J") + ") B) AS NERI_KEI FROM T_JISSEKI J");
        Assert.All(seizo.Rows.Cast<DataRow>(), r =>
            Assert.Equal(DbAccess.ToDecimal(r["SEIZO_RYO"]), DbAccess.ToDecimal(r["NERI_KEI"])));
    }

    [Fact]
    public void 不合格は4件で伝票と材料と差が設計書どおり()
    {
        var fugokaku = new List<string>();
        foreach (DenpyoKey key in TanniryoCalc.GetDenpyoList("2000-01-01", "2099-12-31", null, null))
        {
            var k = TanniryoCalc.Sakusei(key);
            string no = key.ShukkaBi + " " + key.Bangou;
            for (int i = 0; i < k.Gohi.Count; i++)
            {
                if (k.Gohi[i] == false)
                {
                    fugokaku.Add(no + " " + k.Retsu[i].BinNo + " " + k.Sa[i]!.Value.ToString("+0;-0", CultureInfo.InvariantCulture));
                }
            }
        }

        // 12/02 002-01-01 水（ビン 7）+3%、12/03 001-01-02 セメント（ビン 8）+2%、12/03 002-01-02 混和材①（ビン 9）+3%、
        // 12/04 003-01-01 混和剤②（ビン 12）-4%（12/03 002-01-02 は〔A〕29.6・〔B〕30.5。混和材の基準は ±2% なので +3% で不合格）
        Assert.Equal(new[]
        {
            "2026-12-02 002-01-01 7 +3", "2026-12-03 001-01-02 8 +2", "2026-12-03 002-01-02 9 +3", "2026-12-04 003-01-01 12 -4",
        }, fugokaku);
    }

    [Fact]
    public void 不合格の12月3日002_01_02は混和材1の差が3パーセント()
    {
        var k = TanniryoCalc.Sakusei(TestData.Dk("2026-12-03", "002-01-02"));
        int i = k.Retsu.Single(r => r.BinNo == 9).Index;

        // 混和材の桁は 0、〔A〕〔B〕は 1桁。〔A〕29.6、〔B〕30.5 → 差 3.04% → 丸めて +3%
        Assert.Equal(29.6m, k.TanniA[i]);
        Assert.Equal(30.5m, k.TanniB[i]);
        Assert.Equal(3m, k.Sa[i]);
        Assert.Equal(2m, k.HanteiKijun[i]);
        Assert.False(k.Gohi[i]);
    }

    [Fact]
    public void 境目の12月3日002_02_01はセメントの差がちょうど1パーセントで合格()
    {
        var k = TanniryoCalc.Sakusei(TestData.Dk("2026-12-03", "002-02-01"));
        int i = k.Retsu.Single(r => r.BinNo == 8).Index;

        // セメントの桁は 0、〔A〕〔B〕は 1桁。〔A〕270.0、〔B〕272.7 → 差 1.00% → 丸めて +1%（基準 ±1% ちょうど）で合格
        Assert.Equal(270.0m, k.TanniA[i]);
        Assert.Equal(272.7m, k.TanniB[i]);
        Assert.Equal(1m, k.Sa[i]);
        Assert.Equal(1m, k.HanteiKijun[i]);
        Assert.True(k.Gohi[i]);
        Assert.DoesNotContain(k.Gohi, g => g == false);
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
        Assert.Equal(new[] { "B02418" }, konwazai);
    }

    [Theory]
    [InlineData("A04163")]
    [InlineData("A05301")]
    [InlineData("B02418")]
    [InlineData("A02418")]
    [InlineData("A01808")]
    public void 配合の入力した単位量と比率を反映すると登録済みの配合表単位量になる(string haigoNo)
    {
        var rows = FrmHaigo.GetMeisai(haigoNo).Rows.Cast<DataRow>().ToList();
        var nyuryoku = rows.Select(r => new HaigoHanei.HaneiNyuryoku(
            DbAccess.ToInt(r["BIN_NO"]) ?? 0, DbAccess.ToInt(r["ZAIRYO_KBN"]) ?? 0, DbAccess.ToInt(r["KEIRYO_KETA"]) ?? 0,
            DbAccess.ToDecimal(r["KONGO_HIRITSU"]), DbAccess.ToDecimal(r["HAIGO_RYO"]))).ToList();

        Assert.Null(HaigoHanei.Hanei(nyuryoku, out var kekka));
        Assert.Equal(rows.Select(r => DbAccess.ToDecimal(r["TANNI_RYO"])).ToArray(), kekka.Select(k => k.TanniRyo).ToArray());
    }
}
