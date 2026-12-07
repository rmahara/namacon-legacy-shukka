using System.Data;
using LegacyShukka.Common;
using LegacyShukka.Report;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// サンプルデータの配合ごとの骨材の組み合わせ（設計書 9）が、帳票・納入書の列に詰めて出ること。
/// あわせて、サンプルデータの値の小数桁がビンの計量値の小数桁に合っていること
/// </summary>
[Collection("DB")]
public sealed class SampleRetsuTests : GamenTestBase
{
    private const int SAI_KEI = TanniryoCalc.RETSU_SAIKOTSUZAI_KEI;
    private const int SO_KEI = TanniryoCalc.RETSU_SOKOTSUZAI_KEI;

    [Fact]
    public void 細骨材がS1とS3の伝票はS3を細骨材2に詰め細骨材3は空欄()
    {
        // 12/02 の 002-01-02 は配合 A05301（細骨材 S1・S3 比率 60・40、粗骨材 G1 だけ）
        var kekka = TanniryoCalc.Sakusei(Dk("2026-12-02", "002-01-02"));

        Assert.Equal(BIN_SAI1, kekka.Retsu[RETSU_SAI1].BinNo);
        Assert.Equal(BIN_SAI3, kekka.Retsu[RETSU_SAI2].BinNo);
        Assert.Null(kekka.Retsu[RETSU_SAI3].BinNo);
        Assert.Equal(BIN_SO1, kekka.Retsu[RETSU_SO1].BinNo);
        Assert.Null(kekka.Retsu[RETSU_SO2].BinNo);
        // 見出しは列の名前のまま
        Assert.Equal("細骨材②", kekka.Retsu[RETSU_SAI2].Midashi);
        Assert.Equal("細骨材③", kekka.Retsu[RETSU_SAI3].Midashi);
        // 配合計画値と出荷指示配合値は詰めた位置に出る
        Assert.Equal(504m, kekka.ShukkaShijiChi[RETSU_SAI1]);
        Assert.Null(kekka.ShukkaShijiChi[RETSU_SAI3]);
        Assert.Equal(504m, kekka.HaigoKeikakuChi[RETSU_SAI1]);
        Assert.Equal(336m, kekka.HaigoKeikakuChi[RETSU_SAI2]);
        Assert.Equal(940m, kekka.HaigoKeikakuChi[RETSU_SO1]);
        // 空いた列は値も空欄。計の列は詰めた列の合計
        Assert.Null(kekka.TanniA[RETSU_SAI3]);
        Assert.Equal(kekka.TanniA[RETSU_SAI1] + kekka.TanniA[RETSU_SAI2], kekka.TanniA[SAI_KEI]);
        Assert.Equal(kekka.TanniB[RETSU_SO1], kekka.TanniB[SO_KEI]);
        Assert.Empty(kekka.Keikoku);
        // バッチごとの行も同じ詰め方
        Assert.All(kekka.SetteiChi, g => Assert.NotNull(g.Atai[RETSU_SAI2]));
        Assert.All(kekka.SetteiChi, g => Assert.Null(g.Atai[RETSU_SAI3]));
    }

    [Fact]
    public void 粗骨材がG2だけの伝票はG2を粗骨材1に詰める()
    {
        // 12/02 の 003-01-02 は配合 B02418（細骨材 S1・S2 比率 55・45、粗骨材 G2 だけ、混和材 F1）
        var kekka = TanniryoCalc.Sakusei(Dk("2026-12-02", "003-01-02"));

        Assert.Equal(BIN_SO2, kekka.Retsu[RETSU_SO1].BinNo);
        Assert.Null(kekka.Retsu[RETSU_SO2].BinNo);
        Assert.Null(kekka.Retsu[RETSU_SO3].BinNo);
        Assert.Equal(BIN_ZAI1, kekka.Retsu[RETSU_ZAI1].BinNo);
        Assert.Equal("粗骨材①", kekka.Retsu[RETSU_SO1].Midashi);
        Assert.Equal(960m, kekka.HaigoKeikakuChi[RETSU_SO1]);
        Assert.Null(kekka.HaigoKeikakuChi[RETSU_SO2]);
        Assert.Equal(new[] { "セメント", "混和材①", "水", "細骨材①", "細骨材②", "粗骨材①", "混和剤①" }, kekka.HyojiRetsu.Select(r => r.Midashi));
        Assert.Equal(new[] { "C1", "F1", "W1", "S1", "S2", "G2", "AE1" }, kekka.HyojiRetsu.Select(r => r.BinKigo));
        Assert.Equal(kekka.TanniA[RETSU_SO1], kekka.TanniA[SO_KEI]);
        Assert.Empty(kekka.Keikoku);
    }

    [Fact]
    public void 納入書の配合表も同じ詰め方で出す()
    {
        var s1s3 = NonyushoData.Sakusei(Dk("2026-12-02", "002-01-02")).HaigoRetsu.Select(r => r.Atai).ToArray();
        var g2 = NonyushoData.Sakusei(Dk("2026-12-02", "003-01-02")).HaigoRetsu.Select(r => r.Atai).ToArray();

        // 列: セメント、混和材①②、水、細骨材①②③、粗骨材①②③、混和剤①②③
        Assert.Equal(new[] { "360", "", "", "171.5", "504", "336", "", "940", "", "", "3.24", "2.16", "" }, s1s3);
        Assert.Equal(new[] { "380", "30", "", "175.0", "429", "351", "", "960", "", "", "3.80", "", "" }, g2);
    }

    [Fact]
    public void サンプルの配合表単位量と動荷重の値はビンの計量値の小数桁に収まる()
    {
        // 水 1桁、混和剤 2桁、ほか 0桁（設計書 9）
        var tanni = DbAccess.Query(
            "SELECT B.KEIRYO_KETA AS KETA, T.HAIGO_RYO AS V1, T.TANNI_RYO AS V2 FROM M_HAIGO_TANNI T JOIN M_BIN B ON B.BIN_NO = T.BIN_NO");
        var dokaju = DbAccess.Query(
            "SELECT B.KEIRYO_KETA AS KETA, D.SETTEI_CHI AS V1, D.KEIRYO_CHI AS V2 FROM T_DOKAJU D JOIN M_BIN B ON B.BIN_NO = D.BIN_NO");

        foreach (DataRow r in tanni.Rows.Cast<DataRow>().Concat(dokaju.Rows.Cast<DataRow>()))
        {
            int keta = DbAccess.ToInt(r["KETA"]) ?? 0;
            foreach (string col in new[] { "V1", "V2" })
            {
                if (DbAccess.ToDecimal(r[col]) is decimal v)
                {
                    Assert.True(Math.Round(v, keta) == v, $"{v} が小数 {keta} 桁に収まらない");
                }
            }
        }
        // 水と混和剤は小数のある値も入れてある
        Assert.Equal(1L, DbAccess.Scalar("SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE HAIGO_NO = 'A05301' AND BIN_NO = 7 AND CAST(TANNI_RYO AS NUMERIC) = 171.5"));
        Assert.True(Convert.ToInt64(DbAccess.Scalar("SELECT COUNT(*) FROM T_DOKAJU WHERE BIN_NO = 7 AND CAST(SETTEI_CHI AS NUMERIC) <> ROUND(CAST(SETTEI_CHI AS NUMERIC))")) > 0);
        Assert.True(Convert.ToInt64(DbAccess.Scalar("SELECT COUNT(*) FROM T_DOKAJU WHERE BIN_NO = 11 AND ROUND(CAST(SETTEI_CHI AS NUMERIC) * 10, 6) <> ROUND(CAST(SETTEI_CHI AS NUMERIC) * 10)")) > 0);
    }
}
