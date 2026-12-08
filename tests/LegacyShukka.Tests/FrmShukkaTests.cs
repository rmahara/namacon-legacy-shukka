using LegacyShukka.Common;
using LegacyShukka.Shukka;
using static LegacyShukka.Tests.TestData;

namespace LegacyShukka.Tests;

/// <summary>
/// 出荷予定の登録・削除の処理（キーは 出荷日＋出荷No＋枝番）
/// </summary>
[Collection("DB")]
public sealed class FrmYoteiTests : GamenTestBase
{
    private static FrmYotei.YoteiData NewData(string shukkaBi, string keiyakuCd, string haigoNo) => new()
    {
        ShukkaBi = shukkaBi,
        KeiyakuCd = keiyakuCd,
        HaigoNo = haigoNo,
        YoteiSuryo = 5.5m,
        KaishiJikoku = "13:00",
        Biko = "テスト",
    };

    [Fact]
    public void 予定のない日は出荷No001から契約ごとに振り同じ契約の配合違いは枝番を次にする()
    {
        // サンプルのない日（12/10）
        Assert.Equal(Yk("2026-12-10", "001-01"), FrmYotei.SaveYotei(NewData("2026-12-10", "K002", "A05301")));
        Assert.Equal(Yk("2026-12-10", "002-01"), FrmYotei.SaveYotei(NewData("2026-12-10", "K003", "B02418")));
        Assert.Equal(Yk("2026-12-10", "001-02"), FrmYotei.SaveYotei(NewData("2026-12-10", "K002", "B02418")));

        var row = FrmYotei.GetIchiran().Select("SHUKKA_BI = '2026-12-10' AND YOTEI_BANGOU = '001-01'")[0];
        Assert.Equal("見本橋梁補修工事", row["GENBA_MEI"]);
        Assert.Equal(5.5m, DbAccess.ToDecimal(row["YOTEI_SURYO"]));
    }

    [Fact]
    public void 予定のある日は同じ契約ならその出荷Noで枝番を次にしほかの契約は次の出荷Noにする()
    {
        // 12/01 は K001 が 001-01・001-02、K005 が 002-01
        Assert.Equal(Yk("2026-12-01", "001-03"), FrmYotei.GetFuriKey("2026-12-01", "K001"));
        Assert.Equal(Yk("2026-12-01", "001-03"), FrmYotei.SaveYotei(NewData("2026-12-01", "K001", "A05301")));
        Assert.Equal(Yk("2026-12-01", "002-02"), FrmYotei.SaveYotei(NewData("2026-12-01", "K005", "A02418")));
        Assert.Equal(Yk("2026-12-01", "003-01"), FrmYotei.SaveYotei(NewData("2026-12-01", "K006", "A02418")));
        // 出荷No は日ごとに 001 から（ほかの日の番号は見ない）
        Assert.Equal(Yk("2026-12-08", "001-01"), FrmYotei.GetFuriKey("2026-12-08", "K001"));
    }

    [Fact]
    public void 同じ出荷日と契約と配合の予定があると例外で追加しない()
    {
        Assert.Equal(Yk("2026-12-01", "001-02"), FrmYotei.GetJufukuKey("2026-12-01", "K001", "A02418"));
        Assert.Null(FrmYotei.GetJufukuKey("2026-12-01", "K001", "A05301"));

        var ex = Assert.Throws<InvalidOperationException>(() => FrmYotei.SaveYotei(NewData("2026-12-01", "K001", "A02418")));

        Assert.Contains("001-02", ex.Message);
        Assert.Equal(15, FrmYotei.GetIchiran().Rows.Count);
    }

    [Fact]
    public void キーがあれば数量と開始時刻と備考だけ更新しキーの項目は変えない()
    {
        var data = NewData("2026-12-08", "K002", "A05301");
        data.Key = Yk("2026-12-04", "001-01");

        Assert.Equal(data.Key, FrmYotei.SaveYotei(data));

        Assert.Equal(15, FrmYotei.GetIchiran().Rows.Count);
        var row = FrmYotei.GetIchiran().Select("SHUKKA_BI = '2026-12-04' AND YOTEI_BANGOU = '001-01'")[0];
        Assert.Equal("13:00", row["KAISHI_JIKOKU"]);
        Assert.Equal("K001", row["KEIYAKU_CD"]);
        Assert.Equal("A04163", row["HAIGO_NO"]);
        Assert.Equal(5.5m, DbAccess.ToDecimal(row["YOTEI_SURYO"]));
    }

    [Fact]
    public void 更新で予定がなければ例外で追加しない()
    {
        var data = NewData("2026-12-10", "K002", "A05301");
        data.Key = Yk("2026-12-10", "001-01");

        Assert.Throws<InvalidOperationException>(() => FrmYotei.SaveYotei(data));

        Assert.Equal(15, FrmYotei.GetIchiran().Rows.Count);
    }

    [Fact]
    public void 出荷Noが999までうまっている日に新しい契約の予定は例外で追加しない()
    {
        DbAccess.Execute("INSERT INTO T_YOTEI (SHUKKA_BI, SHUKKA_NO, EDABAN, KEIYAKU_CD, HAIGO_NO) VALUES ('2026-12-10', 999, 1, 'K001', 'A04163')");

        var ex = Assert.Throws<InvalidOperationException>(() => FrmYotei.SaveYotei(NewData("2026-12-10", "K002", "A05301")));

        Assert.Contains("999", ex.Message);
        Assert.Equal(0L, Count("SELECT COUNT(*) FROM T_YOTEI WHERE KEIYAKU_CD = 'K002' AND SHUKKA_BI = '2026-12-10'"));
    }

    [Fact]
    public void 枝番が99までうまっている契約の配合違いは例外で追加しない()
    {
        DbAccess.Execute("INSERT INTO T_YOTEI (SHUKKA_BI, SHUKKA_NO, EDABAN, KEIYAKU_CD, HAIGO_NO) VALUES ('2026-12-10', 1, 99, 'K001', 'A04163')");
        Assert.Equal(Yk("2026-12-10", "001-99"), FrmYotei.GetJufukuKey("2026-12-10", "K001", "A04163"));

        var ex = Assert.Throws<InvalidOperationException>(() => FrmYotei.SaveYotei(NewData("2026-12-10", "K001", "A05301")));

        Assert.Contains("99", ex.Message);
        // ほかの契約はまだ振れる
        Assert.Equal(Yk("2026-12-10", "002-01"), FrmYotei.SaveYotei(NewData("2026-12-10", "K002", "A05301")));
    }

    [Fact]
    public void 追加の確認では番号を出さず自動で振ると知らせる()
    {
        string tsuika = FrmYotei.GetTorokuKakunin(NewData("2026-12-01", "K001", "A05301"), false);
        var koshin = NewData("2026-12-01", "K001", "A04163");
        koshin.Key = Yk("2026-12-01", "001-01");

        Assert.Contains("自動で振ります", tsuika);
        Assert.DoesNotMatch(@"[0-9]{3}-[0-9]{2}", tsuika);
        Assert.Contains("001-01", FrmYotei.GetTorokuKakunin(koshin, true));
    }

    [Fact]
    public void 一覧は出荷日と出荷Noと枝番の順で出荷No枝番を出す()
    {
        var dt = FrmYotei.GetIchiran();

        var no = dt.Rows.Cast<System.Data.DataRow>().Take(4)
            .Select(r => DbAccess.ToStr(r["SHUKKA_BI"]) + " " + DbAccess.ToStr(r["YOTEI_BANGOU"]) + " " + DbAccess.ToStr(r["KEIYAKU_CD"]))
            .ToArray();
        Assert.Equal(new[] { "2026-12-01 001-01 K001", "2026-12-01 001-02 K001", "2026-12-01 002-01 K005", "2026-12-02 001-01 K006" }, no);
    }

    [Fact]
    public void 日付のプルダウンは予定がある出荷日を新しい順に出す()
    {
        var hi = FrmYotei.GetShukkaBiList().Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["SHUKKA_BI"])).ToArray();

        Assert.Equal(new[] { "2026-12-07", "2026-12-04", "2026-12-03", "2026-12-02", "2026-12-01" }, hi);
    }

    [Fact]
    public void 一覧は出荷日を指定するとその日の予定だけを出す()
    {
        var no = FrmYotei.GetIchiran("2026-12-01").Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["SHUKKA_BI"]) + " " + DbAccess.ToStr(r["YOTEI_BANGOU"])).ToArray();

        Assert.Equal(new[] { "2026-12-01 001-01", "2026-12-01 001-02", "2026-12-01 002-01" }, no);
        Assert.Equal(0, FrmYotei.GetIchiran("2026-12-08").Rows.Count);
    }

    [Fact]
    public void 開いたときの出荷日は今日の予定があれば今日でなければ一番新しい日()
    {
        var hi = new[] { "2026-12-07", "2026-12-04", "2026-12-01" };

        Assert.Equal("2026-12-04", FrmYotei.GetShokiHyojiBi(hi, new DateTime(2026, 12, 4)));
        Assert.Equal("2026-12-07", FrmYotei.GetShokiHyojiBi(hi, new DateTime(2026, 12, 8)));
        Assert.Equal("2026-12-07", FrmYotei.GetShokiHyojiBi(hi, new DateTime(2026, 11, 30)));
        Assert.Equal("", FrmYotei.GetShokiHyojiBi(Array.Empty<string>(), new DateTime(2026, 12, 8)));
    }

    [Fact]
    public void 出荷実績がある予定は削除できない()
    {
        Assert.NotNull(FrmYotei.GetSakujoFukaRiyu(Yk("2026-12-01", "001-01")));
        // 削除の処理の中でも調べ直し、出荷実績があれば何も消さない
        Assert.Throws<InvalidOperationException>(() => FrmYotei.DeleteYotei(Yk("2026-12-01", "001-01")));
        Assert.True(FrmYotei.IsSonzai(Yk("2026-12-01", "001-01")));
        Assert.Equal(2L, Count("SELECT COUNT(*) FROM T_YOTEI_SHIJI"));
    }

    [Fact]
    public void 使われていない予定は出荷指示配合値と一緒に削除できる()
    {
        // サンプルの予定はどれも伝票があるので、使われていない予定を足して消す
        YoteiKey key = FrmYotei.SaveYotei(NewData("2026-12-10", "K002", "A05301"));
        DbAccess.Execute("INSERT INTO T_YOTEI_SHIJI (SHUKKA_BI, SHUKKA_NO, EDABAN, BIN_NO, SHIJI_RYO) VALUES ('2026-12-10', 1, 1, 7, '170.0')");
        Assert.Null(FrmYotei.GetSakujoFukaRiyu(key));

        FrmYotei.DeleteYotei(key);

        Assert.False(FrmYotei.IsSonzai(key));
        Assert.Equal(0L, Count("SELECT COUNT(*) FROM T_YOTEI_SHIJI WHERE SHUKKA_BI = '2026-12-10'"));
        // ほかの予定と、その出荷指示配合値は残る
        Assert.True(FrmYotei.IsSonzai(Yk("2026-12-04", "001-01")));
        Assert.Equal(2L, Count("SELECT COUNT(*) FROM T_YOTEI_SHIJI"));
    }
}

/// <summary>
/// 出荷実績（伝票）の登録・削除の処理（キーは 予定のキー＋累計台数）
/// </summary>
[Collection("DB")]
public sealed class FrmJissekiTests : GamenTestBase
{
    private static FrmJisseki.JissekiData NewData(string shukkaBi, string yoteiNo) => new()
    {
        Yotei = Yk(shukkaBi, yoteiNo),
        ShaBan = "777",
        SeizoRyo = 3.75m,
        HatsuJikoku = "08:10",
    };

    /// <summary>サンプルのない日（12/08）に K001・A04163 の予定（001-01）を足す</summary>
    private static YoteiKey AddYotei1208()
    {
        return FrmYotei.SaveYotei(new FrmYotei.YoteiData
        {
            ShukkaBi = "2026-12-08", KeiyakuCd = "K001", HaigoNo = "A04163", YoteiSuryo = 7.5m, KaishiJikoku = "08:00",
        });
    }

    [Fact]
    public void 新規は予定の次の累計台数を振り契約と配合を予定から写す()
    {
        DenpyoKey key = FrmJisseki.SaveJisseki(NewData("2026-12-04", "001-01"), true);

        // 12/04 の 001-01 は 3 台目まであるので 4 台目
        Assert.Equal(Dk("2026-12-04", "001-01-04"), key);
        Assert.True(FrmJisseki.IsSonzai(key));
        Assert.Equal(37L, Count("SELECT COUNT(*) FROM T_JISSEKI"));
        var row = FrmJisseki.GetIchiran("2026-12-04").Select("DENPYO_KEY = '001-01-04'")[0];
        Assert.Equal("K001", row["KEIYAKU_CD"]);
        Assert.Equal("A04163", row["HAIGO_NO"]);
        Assert.Equal("777", row["SHA_BAN"]);
    }

    [Fact]
    public void 伝票のない予定の最初の伝票は累計台数1()
    {
        YoteiKey yotei = AddYotei1208();
        Assert.Equal(1, FrmJisseki.GetNextRuikeiDaisu(yotei));

        DenpyoKey key = FrmJisseki.SaveJisseki(NewData("2026-12-08", "001-01"), true);

        Assert.Equal(Dk("2026-12-08", "001-01-01"), key);
        Assert.Equal(1, FrmJisseki.GetIchiran("2026-12-08").Rows.Count);
        Assert.Equal(2, FrmJisseki.GetNextRuikeiDaisu(yotei));
    }

    [Fact]
    public void 新規で予定がなければ例外で追加しない()
    {
        Assert.Throws<InvalidOperationException>(() => FrmJisseki.SaveJisseki(NewData("2026-12-08", "001-01"), true));

        Assert.Equal(36L, Count("SELECT COUNT(*) FROM T_JISSEKI"));
    }

    [Fact]
    public void 更新は車番と製造量と発時刻だけ直す()
    {
        var data = NewData("2026-12-02", "003-01");
        data.RuikeiDaisu = 1;
        data.ShaBan = "999";

        Assert.Equal(Dk("2026-12-02", "003-01-01"), FrmJisseki.SaveJisseki(data, false));

        var row = FrmJisseki.GetIchiran("2026-12-02").Select("DENPYO_KEY = '003-01-01'")[0];
        Assert.Equal("999", row["SHA_BAN"]);
        Assert.Equal("08:10", row["HATSU_JIKOKU"]);
        Assert.Equal("K003", row["KEIYAKU_CD"]);
        Assert.Equal(36L, Count("SELECT COUNT(*) FROM T_JISSEKI"));
    }

    [Fact]
    public void 更新で伝票がなければ例外で追加しない()
    {
        var data = NewData("2026-12-02", "003-01");
        data.RuikeiDaisu = 9;

        Assert.Throws<InvalidOperationException>(() => FrmJisseki.SaveJisseki(data, false));

        Assert.Equal(36L, Count("SELECT COUNT(*) FROM T_JISSEKI"));
    }

    [Fact]
    public void 一覧はその出荷日の伝票を発時刻順に出し同じ時刻は出荷No枝番伝票Noの順()
    {
        // 発時刻が一番早い伝票（001-02 の4台目）と、001-01-01 と同じ時刻の伝票（002-01 の3台目）を足す
        var hayai = NewData("2026-12-01", "001-02");
        hayai.HatsuJikoku = "08:10";
        FrmJisseki.SaveJisseki(hayai, true);
        var onaji = NewData("2026-12-01", "002-01");
        onaji.HatsuJikoku = "08:20";
        FrmJisseki.SaveJisseki(onaji, true);

        var dt = FrmJisseki.GetIchiran("2026-12-01");

        var no = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["DENPYO_KEY"])).ToArray();
        Assert.Equal(new[]
        {
            "001-02-04", "001-01-01", "002-01-03", "001-01-02", "001-02-01", "001-02-02", "002-01-01", "001-02-03", "002-01-02",
        }, no);
        // 一覧に出す施工者名・現場名を持つ
        var row = dt.Select("DENPYO_KEY = '001-01-01'")[0];
        Assert.Equal("架空開発株式会社", row["SEKOSHA_MEI"]);
        Assert.Equal("架空中央倉庫新築工事", row["GENBA_MEI"]);
        Assert.Equal("08:20", row["HATSU_JIKOKU"]);
    }

    [Fact]
    public void 一覧にほかの日の伝票は出ない()
    {
        var no = FrmJisseki.GetIchiran("2026-12-02").Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["DENPYO_KEY"])).ToArray();

        Assert.Equal(new[] { "001-01-01", "001-01-02", "002-01-01", "001-01-03", "002-01-02", "003-01-01", "003-01-02" }, no);
        Assert.Equal(0, FrmJisseki.GetIchiran("2026-12-08").Rows.Count);
    }

    [Fact]
    public void 実績がある最新の出荷日()
    {
        Assert.Equal("2026-12-07", FrmJisseki.GetSaishinShukkaBi());

        DbAccess.Execute("DELETE FROM T_JISSEKI");
        Assert.Equal("", FrmJisseki.GetSaishinShukkaBi());
    }

    [Fact]
    public void 予定の一覧はその出荷日の予定を出荷No順に出し契約と配合を持つ()
    {
        var dt = FrmJisseki.GetYoteiList("2026-12-01");

        var no = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["YOTEI_BANGOU"])).ToArray();
        Assert.Equal(new[] { "001-01", "001-02", "002-01" }, no);
        Assert.Equal("K001", dt.Rows[1]["KEIYAKU_CD"]);
        Assert.Equal("A02418", dt.Rows[1]["HAIGO_NO"]);
        Assert.StartsWith("001-02", DbAccess.ToStr(dt.Rows[1]["HYOJI"]));
        Assert.Equal(0, FrmJisseki.GetYoteiList("2026-12-08").Rows.Count);
    }

    [Fact]
    public void 動荷重がある出荷実績は削除できない()
    {
        Assert.NotNull(FrmJisseki.GetSakujoFukaRiyu(Dk("2026-12-01", "001-01-01")));
        // 削除の処理の中でも調べ直し、動荷重があれば消さない
        Assert.Throws<InvalidOperationException>(() => FrmJisseki.DeleteJisseki(Dk("2026-12-01", "001-01-01")));
        Assert.True(FrmJisseki.IsSonzai(Dk("2026-12-01", "001-01-01")));
    }

    [Fact]
    public void 一覧は出荷No枝番と伝票Noを別に出し伝票Noは累計台数の数字()
    {
        var dt = FrmJisseki.GetIchiran("2026-12-02");

        var gyo = dt.Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["YOTEI_BANGOU"]) + " " + DbAccess.ToStr(r["DENPYO_NO"])).ToArray();
        // 伝票No は（日、出荷No、枝番）ごとの累計台数。001-01 は 1〜3、002-01・003-01 はそれぞれ 1 から
        Assert.Equal(new[] { "001-01 1", "001-01 2", "002-01 1", "001-01 3", "002-01 2", "003-01 1", "003-01 2" }, gyo);
    }

    [Fact]
    public void 一覧は当日伝票累計台数を出しサンプルは発時刻順に1から()
    {
        var tojitsu = FrmJisseki.GetIchiran("2026-12-02").Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToInt(r["TOJITSU_RUIKEI_DAISU"])).ToArray();

        Assert.Equal(new int?[] { 1, 2, 3, 4, 5, 6, 7 }, tojitsu);
    }

    [Fact]
    public void 新規は当日伝票累計台数をその出荷日の最大の次にする()
    {
        // 12/04 は8件（当日累計 1〜8）。予定に関係なくその日の通し番号
        Assert.Equal(9, FrmJisseki.GetNextTojitsuRuikeiDaisu("2026-12-04"));

        DenpyoKey key = FrmJisseki.SaveJisseki(NewData("2026-12-04", "003-01"), true);

        Assert.Equal(Dk("2026-12-04", "003-01-03"), key);
        Assert.Equal(9, GetTojitsu(key));
        Assert.Equal(10, FrmJisseki.GetNextTojitsuRuikeiDaisu("2026-12-04"));
        // ほかの日は数えない
        Assert.Equal(1, FrmJisseki.GetNextTojitsuRuikeiDaisu("2026-12-08"));
    }

    [Fact]
    public void 更新しても当日伝票累計台数は変えない()
    {
        var data = NewData("2026-12-02", "001-01");
        data.RuikeiDaisu = 1;
        data.HatsuJikoku = "11:00";

        FrmJisseki.SaveJisseki(data, false);

        Assert.Equal(1, GetTojitsu(Dk("2026-12-02", "001-01-01")));
    }

    [Fact]
    public void 削除しても当日伝票累計台数は振り直さない()
    {
        DenpyoKey key9 = FrmJisseki.SaveJisseki(NewData("2026-12-04", "001-01"), true);
        DenpyoKey key10 = FrmJisseki.SaveJisseki(NewData("2026-12-04", "002-01"), true);

        FrmJisseki.DeleteJisseki(key9);

        // 欠番（9）は残し、後の伝票の番号は変えない。次は最大（10）の次
        Assert.Equal(10, GetTojitsu(key10));
        Assert.Equal(8, GetTojitsu(Dk("2026-12-04", "003-01-02")));
        Assert.Equal(11, FrmJisseki.GetNextTojitsuRuikeiDaisu("2026-12-04"));
    }

    private static int? GetTojitsu(DenpyoKey key)
    {
        return DbAccess.ToInt(DbAccess.Scalar("SELECT TOJITSU_RUIKEI_DAISU FROM T_JISSEKI WHERE " + DenpyoKey.WHERE, key.P()));
    }

    [Fact]
    public void 動荷重がない出荷実績は削除できる()
    {
        DenpyoKey key = FrmJisseki.SaveJisseki(NewData("2026-12-04", "001-01"), true);

        Assert.Null(FrmJisseki.GetSakujoFukaRiyu(key));
        FrmJisseki.DeleteJisseki(key);

        Assert.False(FrmJisseki.IsSonzai(key));
        Assert.True(FrmJisseki.IsSonzai(Dk("2026-12-04", "001-01-03")));
    }
}

/// <summary>
/// 動荷重（表面水含む）のバッチの登録・削除の処理（キーは 伝票のキー＋バッチ数＋ビン番号）。
/// 当日累計バッチ数とバッチ数の振り方・重なりのチェックは BatchNoTests
/// </summary>
[Collection("DB")]
public sealed class FrmDokajuTests : GamenTestBase
{
    private static readonly DenpyoKey D010101 = Dk("2026-12-01", "001-01-01");
    private static readonly DenpyoKey D010102 = Dk("2026-12-01", "001-01-02");

    private static FrmDokaju.DokajuGyo[] Gyo2() => new[]
    {
        new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 500m, KeiryoChi = 501m },
        new FrmDokaju.DokajuGyo { BinNo = 4, SetteiChi = 400m, KeiryoChi = 398m, HyomensuiRitsu = 2.5m },
    };

    private static long BatchGyoSu(DenpyoKey key, int batchNo)
    {
        return Count("SELECT COUNT(*) FROM T_DOKAJU WHERE " + DkWhere(key.ShukkaBi, key.Bangou) + " AND BATCH_NO = " + batchNo);
    }

    [Fact]
    public void バッチ一覧はその出荷日に製造したバッチを計量時刻順に伝票の情報と出す()
    {
        var dt = FrmDokaju.GetBatchIchiran("2026-12-01");

        var batch = dt.Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["KEIRYO_JIKOKU"]) + " " + DbAccess.ToStr(r["RUIKEI_BATCH_NO"]) + " " +
                         DbAccess.ToStr(r["DENPYO_KEY"]) + " " + DbAccess.ToStr(r["BATCH_NO"]))
            .ToArray();
        Assert.Equal(13, batch.Length);
        Assert.Equal(new[] { "08:12 1 001-01-01 1", "08:16 2 001-01-01 2", "08:33 3 001-01-02 1", "08:37 4 001-01-02 2", "08:51 5 001-02-01 1" },
            batch.Take(5).ToArray());
        Assert.Equal("10:10 13 002-01-02 2", batch[12]);
        var row = dt.Rows[2];
        // 一覧に出すのは出荷No-枝番と伝票No（数字）
        Assert.Equal("001-01", DbAccess.ToStr(row["YOTEI_BANGOU"]));
        Assert.Equal("2", DbAccess.ToStr(row["DENPYO_NO"]));
        Assert.Equal("526", DbAccess.ToStr(row["SHA_BAN"]));
        Assert.Equal("架空中央倉庫新築工事", DbAccess.ToStr(row["GENBA_MEI"]));
        Assert.Equal("A04163", DbAccess.ToStr(row["HAIGO_NO"]));
        Assert.Equal(2.00m, DbAccess.ToDecimal(row["NERI_RYO"]));
    }

    [Fact]
    public void 計量時刻が空欄のバッチ_前の版のDB_も一覧に出せて先頭に並ぶ()
    {
        // 前の版の DB から列を足したときは、計量時刻が NULL のまま
        DbAccess.Execute("UPDATE T_DOKAJU SET KEIRYO_JIKOKU = NULL WHERE " + DkWhere("2026-12-01", "001-01-02") + " AND BATCH_NO = 2");

        var dt = FrmDokaju.GetBatchIchiran("2026-12-01");

        Assert.Equal(13, dt.Rows.Count);
        Assert.Equal("", DbAccess.ToStr(dt.Rows[0]["KEIRYO_JIKOKU"]));
        Assert.Equal(4, DbAccess.ToInt(dt.Rows[0]["RUIKEI_BATCH_NO"]));
        Assert.Equal("08:12", DbAccess.ToStr(dt.Rows[1]["KEIRYO_JIKOKU"]));
    }

    [Fact]
    public void 新規のバッチ用の伝票はその出荷日の伝票を発時刻順に出す()
    {
        var dt = FrmDokaju.GetShukkaList("2026-12-02");

        var no = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["DENPYO_KEY"])).ToArray();
        Assert.Equal(new[] { "001-01-01", "001-01-02", "002-01-01", "001-01-03", "002-01-02", "003-01-01", "003-01-02" }, no);
        Assert.Contains("09:10", DbAccess.ToStr(dt.Rows[2]["HYOJI"]));
        // 表示は出荷No-枝番と伝票No（数字）を分けて出す
        Assert.StartsWith("002-01　伝票No 1　09:10", DbAccess.ToStr(dt.Rows[2]["HYOJI"]));
        Assert.Equal(3.00m, DbAccess.ToDecimal(dt.Rows[2]["SEIZO_RYO"]));
    }

    [Fact]
    public void 伝票がないバッチは例外で登録しない()
    {
        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch(Dk("2026-12-01", "001-01-09"), 1, 14, "08:50", 1.50m, Gyo2(), true));

        Assert.Equal(0L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE RUIKEI_BATCH_NO = 14 AND SHUKKA_BI = '2026-12-01'"));
    }

    [Fact]
    public void 明細は使用中のビンと登録済みのビンを行にする()
    {
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO IN (8, 13)");

        var dt = FrmDokaju.GetMeisai(D010101, 1);

        // 13 ビンのうち未使用は 8（セメント）と 13。8 は登録済みなので残る
        Assert.Equal(12, dt.Rows.Count);
        Assert.Equal(614m, DbAccess.ToDecimal(dt.Select("BIN_NO = 8")[0]["SETTEI_CHI"]));
        Assert.Equal(2.6m, DbAccess.ToDecimal(dt.Select("BIN_NO = 4")[0]["HYOMENSUI_RITSU"]));
        Assert.Equal(DBNull.Value, dt.Select("BIN_NO = 9")[0]["SETTEI_CHI"]);
    }

    [Fact]
    public void 明細はビン番号順に並べ新規のバッチは空欄にする()
    {
        var dt = FrmDokaju.GetMeisai(D010101, 1);

        var binNo = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToInt(r["BIN_NO"]) ?? 0).ToArray();
        Assert.Equal(Enumerable.Range(1, 13).ToArray(), binNo);
        // ビン 1 は粗骨材の砕石2005（配合表の順ではなく貯蔵ビンの並び。材料名は実際の材料名）
        Assert.Equal("砕石2005", DbAccess.ToStr(dt.Rows[0]["ZAIRYO_MEI"]));
        var shinki = FrmDokaju.GetMeisai(null, 0);
        Assert.Equal(13, shinki.Rows.Count);
        Assert.All(shinki.Rows.Cast<System.Data.DataRow>(), r => Assert.Equal(DBNull.Value, r["SETTEI_CHI"]));
    }

    [Fact]
    public void バッチを追加して計量時刻と練量と値を入れる()
    {
        // 001-01-01 の次のバッチ数は 3、2026-12-01 の次の当日累計は 14
        FrmDokaju.SaveBatch(D010101, 3, 14, "10:20", 1.50m, Gyo2(), true);

        Assert.True(FrmDokaju.IsBatchSonzai(D010101, 3));
        Assert.Equal(1.50m, FrmDokaju.GetNeriRyo(D010101, 3));
        Assert.Equal("10:20", FrmDokaju.GetKeiryoJikoku(D010101, 3));
        Assert.Equal(14, FrmDokaju.GetRuikeiBatchNo(D010101, 3));
        // 計量時刻はバッチのすべてのビンの行に入れる
        Assert.Equal(2L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE " + DkWhere("2026-12-01", "001-01-01") +
            " AND BATCH_NO = 3 AND KEIRYO_JIKOKU = '10:20'"));
        Assert.Equal(14, FrmDokaju.GetBatchIchiran("2026-12-01").Rows.Count);
    }

    [Fact]
    public void 登録済みのバッチは入れ直す()
    {
        FrmDokaju.SaveBatch(D010101, 1, 1, "08:22", 2.30m, new[]
        {
            new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 830m, KeiryoChi = 829m },
        }, false);

        var dt = FrmDokaju.GetMeisai(D010101, 1);
        Assert.Equal(829m, DbAccess.ToDecimal(dt.Select("BIN_NO = 8")[0]["KEIRYO_CHI"]));
        Assert.Equal(DBNull.Value, dt.Select("BIN_NO = 7")[0]["SETTEI_CHI"]);
        Assert.Equal(2.30m, FrmDokaju.GetNeriRyo(D010101, 1));
        Assert.Equal("08:22", FrmDokaju.GetKeiryoJikoku(D010101, 1));
        // ほかのバッチは変わらない
        Assert.Equal(9L, BatchGyoSu(D010101, 2));
        Assert.Equal(9L, BatchGyoSu(D010102, 1));
    }

    [Fact]
    public void 登録するビンがないときは例外で何も変えない()
    {
        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch(D010101, 1, 1, "08:12", 2.00m, Array.Empty<FrmDokaju.DokajuGyo>(), false));

        Assert.Equal(9L, BatchGyoSu(D010101, 1));
    }

    [Fact]
    public void 途中で失敗したら巻き戻す()
    {
        // 同じビンを2回入れると主キー違反になる
        Assert.ThrowsAny<Exception>(() => FrmDokaju.SaveBatch(D010101, 1, 1, "08:12", 2.00m, new[]
        {
            new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 1m, KeiryoChi = 1m },
            new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 2m, KeiryoChi = 2m },
        }, false));

        Assert.Equal(9L, BatchGyoSu(D010101, 1));
        Assert.Equal(614m, DbAccess.ToDecimal(FrmDokaju.GetMeisai(D010101, 1).Select("BIN_NO = 8")[0]["SETTEI_CHI"]));
    }
}
