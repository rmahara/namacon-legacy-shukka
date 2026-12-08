using LegacyShukka.Common;
using LegacyShukka.Report;

namespace LegacyShukka.Tests;

/// <summary>
/// テスト用の入力データを組み立てる
/// </summary>
internal static class TestData
{
    // M_BIN の初期データのビン番号（プラントの貯蔵ビンの並び。配合表の順とは違う）
    public const int BIN_SO1 = 1;
    public const int BIN_SO2 = 2;
    public const int BIN_SO3 = 3;
    public const int BIN_SAI1 = 4;
    public const int BIN_SAI2 = 5;
    public const int BIN_SAI3 = 6;
    public const int BIN_MIZU = 7;
    public const int BIN_CEMENT = 8;
    public const int BIN_ZAI1 = 9;
    public const int BIN_ZAI2 = 10;
    public const int BIN_EKI1 = 11;
    public const int BIN_EKI2 = 12;
    public const int BIN_EKI3 = 13;

    // 帳票の列（配合表の順。設計書の対応表）
    public const int RETSU_CEMENT = 0;
    public const int RETSU_ZAI1 = 1;
    public const int RETSU_ZAI2 = 2;
    public const int RETSU_MIZU = 3;
    public const int RETSU_SAI1 = 4;
    public const int RETSU_SAI2 = 5;
    public const int RETSU_SAI3 = 6;
    public const int RETSU_SO1 = 8;
    public const int RETSU_SO2 = 9;
    public const int RETSU_SO3 = 10;
    public const int RETSU_EKI1 = 12;
    public const int RETSU_EKI2 = 13;
    public const int RETSU_EKI3 = 14;

    /// <summary>M_BIN の初期データと同じ13ビン（計量値の小数桁は水 1、混和剤 2、ほか 0）</summary>
    public static IReadOnlyList<BinJoho> HyojunBins(params int[] mishiyoBinNo)
    {
        var defs = new (int No, string Mei, int Kbn, int KeiryoKeta, string Kigo)[]
        {
            (BIN_SO1, "粗骨材①", 5, 0, "G1"),
            (BIN_SO2, "粗骨材②", 5, 0, "G2"),
            (BIN_SO3, "粗骨材③", 5, 0, "G3"),
            (BIN_SAI1, "細骨材①", 4, 0, "S1"),
            (BIN_SAI2, "細骨材②", 4, 0, "S2"),
            (BIN_SAI3, "細骨材③", 4, 0, "S3"),
            (BIN_MIZU, "水", 3, 1, "W1"),
            (BIN_CEMENT, "セメント", 1, 0, "C1"),
            (BIN_ZAI1, "混和材①", 2, 0, "F1"),
            (BIN_ZAI2, "混和材②", 2, 0, "F2"),
            (BIN_EKI1, "混和剤①", 6, 2, "AE1"),
            (BIN_EKI2, "混和剤②", 6, 2, "AE2"),
            (BIN_EKI3, "混和剤③", 6, 2, "AE3"),
        };
        return defs
            .Select(d => new BinJoho(d.No, d.Kbn, d.Mei, d.KeiryoKeta, !mishiyoBinNo.Contains(d.No), d.Kigo))
            .ToList();
    }

    /// <summary>M_SETTEI の初期値と同じ合否判定基準</summary>
    public static IReadOnlyDictionary<int, decimal> HyojunKijun() => new Dictionary<int, decimal>
    {
        [1] = 1m, [2] = 2m, [3] = 1m, [4] = 3m, [5] = 3m, [6] = 3m,
    };

    public static TanniryoHeader Header(decimal? seizoRyo, decimal? yosekiWarimashi) => new(
        ShukkaBi: "2026-12-01",
        ShukkaNo: "TEST-01",
        SekoshaMei: "テスト施工",
        GenbaMei: "テスト現場",
        HaigoNo: "T00001",
        Yobikata: "普通 21-15-20 N",
        ShaBan: "100",
        SeizoRyo: seizoRyo,
        RuikeiDaisu: 1,
        HatsuJikoku: "08:00",
        YosekiWarimashi: yosekiWarimashi);

    /// <summary>
    /// 設計書9の1件目（12/01 の伝票No 001-01-01）の入力。
    /// 出荷指示配合値は水（172.0 → 173.0）と細骨材①（337 → 335）だけ配合計画値と違う
    /// </summary>
    public static TanniryoNyuryoku Shukka1201_001_01_01()
    {
        // 材料の並び: セメント、水、細①、細②、細③、粗①、粗②、混和剤①、混和剤②
        int[] bins = { BIN_CEMENT, BIN_MIZU, BIN_SAI1, BIN_SAI2, BIN_SAI3, BIN_SO1, BIN_SO2, BIN_EKI1, BIN_EKI2 };
        decimal[] keikaku = { 302m, 172.0m, 337m, 295m, 211m, 541m, 443m, 3.02m, 1.51m };
        decimal[] shiji = { 302m, 173.0m, 335m, 295m, 211m, 541m, 443m, 3.02m, 1.51m };
        decimal[] settei1 = { 614m, 273.1m, 698m, 618m, 450m, 1105m, 912m, 6.14m, 3.06m };
        decimal[] settei2 = { 537m, 247.3m, 608m, 539m, 392m, 967m, 795m, 5.37m, 2.68m };
        decimal[] keiryo1 = { 614m, 269.7m, 693m, 616m, 442m, 1102m, 918m, 6.08m, 3.04m };
        decimal[] keiryo2 = { 535m, 245.8m, 607m, 542m, 384m, 963m, 804m, 5.38m, 2.65m };
        decimal?[] sui1 = { null, null, 2.6m, 3.4m, 5.1m, 0.6m, 1.3m, null, null };
        decimal?[] sui2 = { null, null, 2.2m, 3.0m, 4.7m, 0.6m, 1.0m, null, null };

        var haigo = new List<HaigoTanniJoho>();
        var dokaju = new List<DokajuJoho>();
        for (int i = 0; i < bins.Length; i++)
        {
            haigo.Add(new HaigoTanniJoho(bins[i], keikaku[i], shiji[i]));
            dokaju.Add(new DokajuJoho(1, bins[i], 2.00m, settei1[i], keiryo1[i], sui1[i], "08:12"));
            dokaju.Add(new DokajuJoho(2, bins[i], 1.75m, settei2[i], keiryo2[i], sui2[i], "08:16"));
        }

        var header = Header(3.75m, 1.015m) with
        {
            ShukkaNo = "001-01",
            HaigoNo = "A04163",
            ShaBan = "318",
            HatsuJikoku = "08:20",
        };
        return new TanniryoNyuryoku(header, HyojunBins(), haigo, dokaju, HyojunKijun(), 0);
    }

    /// <summary>
    /// 製造量 1、容積割増 1、1バッチの入力を作る（設定値・計量値がそのまま A・B になる）
    /// </summary>
    public static TanniryoNyuryoku Tanjun(
        IEnumerable<DokajuJoho> dokaju,
        int gosaInjiKeta = 0,
        IReadOnlyList<BinJoho>? bins = null,
        IReadOnlyDictionary<int, decimal>? kijun = null)
    {
        return new TanniryoNyuryoku(
            Header(1m, 1m),
            bins ?? HyojunBins(),
            new List<HaigoTanniJoho>(),
            dokaju.ToList(),
            kijun ?? HyojunKijun(),
            gosaInjiKeta);
    }

    /// <summary>計算結果の列の中から、ビン番号の列の位置を返す</summary>
    public static int RetsuOf(TanniryoKekka kekka, int binNo)
    {
        return kekka.Retsu.Single(r => !r.IsKei && r.BinNo == binNo).Index;
    }

    /// <summary>伝票のキー（出荷日と出荷No-枝番-累計台数の文字。例: "2026-12-01", "001-01-02"）</summary>
    public static DenpyoKey Dk(string shukkaBi, string denpyoNo)
        => DenpyoKey.Parse(shukkaBi, denpyoNo) ?? throw new ArgumentException(denpyoNo);

    /// <summary>予定のキー（出荷日と出荷No-枝番。例: "2026-12-01", "001-01"）</summary>
    public static YoteiKey Yk(string shukkaBi, string yoteiNo)
        => YoteiKey.Parse(shukkaBi, yoteiNo) ?? throw new ArgumentException(yoteiNo);

    /// <summary>テストの SQL に書く、伝票のキーの条件（例: SHUKKA_BI = '2026-12-01' AND SHUKKA_NO = 1 AND EDABAN = 1 AND RUIKEI_DAISU = 2）</summary>
    public static string DkWhere(string shukkaBi, string denpyoNo)
    {
        DenpyoKey k = Dk(shukkaBi, denpyoNo);
        return "SHUKKA_BI = '" + k.ShukkaBi + "' AND SHUKKA_NO = " + k.ShukkaNo + " AND EDABAN = " + k.Edaban + " AND RUIKEI_DAISU = " + k.RuikeiDaisu;
    }

    /// <summary>1バッチ目のデータ1行</summary>
    public static DokajuJoho D(int binNo, decimal? settei, decimal? keiryo, decimal? hyomensui = null)
        => new(1, binNo, 1m, settei, keiryo, hyomensui);
}
