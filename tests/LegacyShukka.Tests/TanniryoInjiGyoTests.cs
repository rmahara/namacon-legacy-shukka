using LegacyShukka.Report;
using Xunit;
using static LegacyShukka.Tests.TestData;
using S = LegacyShukka.Report.TanniryoGyoShubetsu;

namespace LegacyShukka.Tests;

/// <summary>
/// 計量印字記録の印字行（行の並び、列、桁、骨材のセルの結合）。12/01 の伝票No 001-01-01 で確かめる。
/// 桁は桁の決まりごとに代表の行で確かめる（計算の値は TanniryoJunsanGyakusanTests）
/// </summary>
public class TanniryoInjiGyoTests
{
    private static readonly TanniryoKekka Kekka = TanniryoCalc.Keisan(Shukka1201_001_01_01());
    private static readonly IReadOnlyList<TanniryoInjiGyo> Gyo = Kekka.ToInjiGyo();

    private static TanniryoInjiGyo Of(S shubetsu, int? batchNo = null)
        => Gyo.Single(g => g.Shubetsu == shubetsu && g.BatchNo == batchNo);

    [Fact]
    public void 行の並びは順算と判定と逆算()
    {
        var b = new[] { 1, 2 };
        var kitai = new List<(S, int?)> { (S.HaigoKeikakuChi, null), (S.ShukkaShijiChi, null) };
        foreach (S s in new[] { S.YosekiHosho, S.Marume, S.HyomensuiRitsu, S.HyomensuiHoseiChi,
                     S.HyomensuiHosei, S.YoryoHenko, S.SetteiChi, S.SetteiTanni })
        {
            kitai.AddRange(b.Select(n => (s, (int?)n)));
        }
        kitai.Add((S.TanniA, null));
        kitai.AddRange(b.Select(n => (S.KeiryoChi, (int?)n)));
        kitai.AddRange(new (S, int?)[] { (S.KeiryoKei, null), (S.TanniB, null), (S.Sa, null), (S.HanteiKijun, null), (S.Hantei, null) });
        foreach (S s in new[] { S.GyakuYoryoHenko, S.GyakuHyomensuiHoseiChi, S.GyakuHyomensuiHosei, S.GyakuMarume,
                     S.GyakuYosekiHosho, S.GyakuMarume2 })
        {
            kitai.AddRange(b.Select(n => (s, (int?)n)));
        }
        kitai.Add((S.GyakusanHaigoChi, null));

        Assert.Equal(kitai, Gyo.Select(g => (g.Shubetsu, g.BatchNo)).ToList());
        Assert.Equal(39, Gyo.Count);   // 9 ＋ 15 × バッチ数
    }

    [Fact]
    public void 列は使っている材料だけで計の列は出さない()
    {
        Assert.Equal(new[] { "セメント", "水", "細骨材①", "細骨材②", "細骨材③", "粗骨材①", "粗骨材②", "混和剤①", "混和剤②" },
            Kekka.HyojiRetsu.Select(r => r.Midashi));
        Assert.Equal(new[] { "C1", "W1", "S1", "S2", "S3", "G1", "G2", "AE1", "AE2" }, Kekka.HyojiRetsu.Select(r => r.BinKigo));
        Assert.All(Gyo, g => Assert.Equal(9, g.Atai.Count));
    }

    [Fact]
    public void 骨材は細骨材と粗骨材ごとにセルを結合する()
    {
        Assert.Equal(new[] { new TanniryoKetsugo(2, 3, TanniryoCalc.RETSU_SAIKOTSUZAI_KEI), new TanniryoKetsugo(5, 2, TanniryoCalc.RETSU_SOKOTSUZAI_KEI) },
            Kekka.KetsugoHani);
        var ketsugo = Gyo.Where(g => g.IsKetsugo).Select(g => g.Shubetsu).ToList();
        Assert.Equal(new[] { S.TanniA, S.TanniB, S.Sa, S.HanteiKijun, S.Hantei }, ketsugo);

        Assert.Equal(new[] { "302.4", "136.72", "868.3", null, null, "992.9", null, "3.024", "1.508" }, Of(S.TanniA).Atai);
        Assert.Equal(new[] { "301.9", "135.44", "862.7", null, null, "994.9", null, "3.011", "1.495" }, Of(S.TanniB).Atai);
        Assert.Equal(new[] { "0%", "-1%", "-1%", null, null, "0%", null, "0%", "-1%" }, Of(S.Sa).Atai);
        Assert.Equal(new[] { "±1%", "±1%", "±3%", null, null, "±3%", null, "±3%", "±3%" }, Of(S.HanteiKijun).Atai);
        Assert.Equal(new[] { "合格", "合格", "合格", null, null, "合格", null, "合格", "合格" }, Of(S.Hantei).Atai);
        // 計量値計は骨材も個別に出す
        Assert.Equal(new[] { "1149", "515.5", "1300", "1158", "826", "2065", "1722", "11.46", "5.69" }, Of(S.KeiryoKei).Atai);
    }

    [Fact]
    public void 順算の行の桁は途中の値が小数4桁で丸めの行は計量値の桁()
    {
        Assert.Equal(new[] { "302", "172.0", "337", "295", "211", "541", "443", "3.02", "1.51" }, Of(S.HaigoKeikakuChi).Atai);
        Assert.Equal(new[] { "306.5300", "175.5950", "340.0250", "299.4250", "214.1650", "549.1150", "449.6450", "3.0653", "1.5327" },
            Of(S.YosekiHosho, 1).Atai);
        Assert.Equal(new[] { "307", "175.6", "340", "299", "214", "549", "450", "3.07", "1.53" }, Of(S.Marume, 2).Atai);
        Assert.Equal(new[] { null, null, "2.6", "3.4", "5.1", "0.6", "1.3", null, null }, Of(S.HyomensuiRitsu, 1).Atai);
        Assert.Equal(new[] { null, "136.5360", "348.8400", "309.1660", "224.9140", "552.2940", "455.8500", null, null },
            Of(S.HyomensuiHosei, 1).Atai);
        // 設定値単位量は計量値の桁より1桁多く出す
        Assert.Equal(new[] { "302.5", "134.53", "343.8", "304.4", "221.7", "544.3", "449.3", "3.025", "1.507" }, Of(S.SetteiTanni, 1).Atai);
    }

    [Fact]
    public void 逆算の行の桁()
    {
        Assert.Equal(new[] { "307.0000", "134.8500", "346.5000", "308.0000", "221.0000", "551.0000", "459.0000", "3.0400", "1.5200" },
            Of(S.GyakuYoryoHenko, 1).Atai);
        Assert.Equal(new[] { null, "38.8091", "-8.7807", "-10.1277", "-10.7241", "-3.2863", "-5.8904", null, null },
            Of(S.GyakuHyomensuiHoseiChi, 1).Atai);
        Assert.Equal(new[] { "302", "171.1", "333", "294", "207", "540", "446", "3.00", "1.50" }, Of(S.GyakuMarume2, 1).Atai);
        Assert.Equal(new[] { "302", "171.5", "333", "295", "207", "540", "447", "3.01", "1.50" }, Of(S.GyakusanHaigoChi).Atai);
    }

    [Fact]
    public void 見出しと単位()
    {
        Assert.Equal("c 配合計画値〔単位量〕", Of(S.HaigoKeikakuChi).Daimidashi);
        Assert.Equal("kg/m3", Of(S.HaigoKeikakuChi).Tanni);
        Assert.Equal("d 出荷指示配合値", Of(S.ShukkaShijiChi).Daimidashi);
        Assert.Equal("e 容積保証（1.015）", Of(S.YosekiHosho, 1).Daimidashi);
        Assert.Equal("j 容量変更", Of(S.YoryoHenko, 1).Daimidashi);
        Assert.Equal("(2.00m3)", Of(S.YoryoHenko, 1).Shomidashi);
        Assert.Equal("(1.75m3)", Of(S.YoryoHenko, 2).Shomidashi);
        Assert.Equal("kg", Of(S.YoryoHenko, 1).Tanni);
        Assert.Equal("(1.75m3)", Of(S.GyakuYoryoHenko, 2).Shomidashi);
        Assert.Equal("設定値の単位量〔A〕", Of(S.TanniA).Daimidashi);
        Assert.Equal("p 運搬車1台分計量値計", Of(S.KeiryoKei).Daimidashi);
        Assert.Equal("運搬車1台平均単位量〔B〕", Of(S.TanniB).Daimidashi);
        Assert.Equal("差（B－A）÷A×100", Of(S.Sa).Daimidashi);
        Assert.Equal("w 逆算した配合値〔単位量〕", Of(S.GyakusanHaigoChi).Daimidashi);
        Assert.Equal("%", Of(S.HyomensuiRitsu, 1).Tanni);
        Assert.Equal("h 表面水補正値", Of(S.HyomensuiHoseiChi, 1).Daimidashi);
        Assert.Equal("kg/m3", Of(S.HyomensuiHoseiChi, 1).Tanni);
        Assert.Equal("r 表面水補正値", Of(S.GyakuHyomensuiHoseiChi, 2).Daimidashi);
    }

    [Fact]
    public void 見出しの頭の記号は行ごとに違い計算式の説明に全部ある()
    {
        // 〔A〕〔B〕と紛れないよう、記号は小文字の c から（数字の 1・0 と紛れる l・o は使わない）
        var kigo = Gyo.Where(g => g.BatchNo is null or 1)
            .Select(g => g.Daimidashi.Split(' ')[0])
            .Where(k => k.Length == 1)
            .ToList();
        Assert.Equal(new[] { "c", "d", "e", "f", "g", "h", "i", "j", "k", "m", "n", "p", "q", "r", "s", "t", "u", "v", "w" }, kigo);
        // 〔A〕〔B〕と差・合否の行は記号を付けない
        Assert.Equal("設定値の単位量〔A〕", Of(S.TanniA).Daimidashi);
        Assert.Equal("合否判定", Of(S.Hantei).Daimidashi);
        foreach (string k in kigo)
        {
            Assert.Contains(TanniryoCalc.KEISAN_SHIKI, s => s.StartsWith(k + " ", StringComparison.Ordinal));
        }
        Assert.Contains(TanniryoCalc.KEISAN_SHIKI, s => s.StartsWith("〔A〕", StringComparison.Ordinal));
        Assert.Contains(TanniryoCalc.KEISAN_SHIKI, s => s.StartsWith("〔B〕", StringComparison.Ordinal));
        Assert.Contains(TanniryoCalc.KEISAN_SHIKI, s => s.StartsWith("差", StringComparison.Ordinal));
    }
}
