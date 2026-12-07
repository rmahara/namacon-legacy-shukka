using LegacyShukka.Common;
using LegacyShukka.Shukka;

namespace LegacyShukka.Tests;

/// <summary>
/// 出荷予定の登録・削除の処理
/// </summary>
[Collection("DB")]
public sealed class FrmYoteiTests : GamenTestBase
{
    private static FrmYotei.YoteiData NewData() => new()
    {
        ShukkaBi = "2026-12-10",
        KeiyakuCd = "K002",
        HaigoNo = "A05301",
        YoteiSuryo = 5.5m,
        KaishiJikoku = "13:00",
        Biko = "テスト",
    };

    [Fact]
    public void 予定番号がなければ追加して自動の番号を返す()
    {
        int yoteiNo = FrmYotei.SaveYotei(NewData());

        // サンプルの予定は 15 件
        Assert.Equal(16, yoteiNo);
        var row = FrmYotei.GetIchiran().Select("YOTEI_NO = 16")[0];
        Assert.Equal("見本橋梁補修工事", row["GENBA_MEI"]);
        Assert.Equal(5.5m, DbAccess.ToDecimal(row["YOTEI_SURYO"]));
    }

    [Fact]
    public void 予定番号があれば更新する()
    {
        var data = NewData();
        data.YoteiNo = 4;

        int yoteiNo = FrmYotei.SaveYotei(data);

        Assert.Equal(4, yoteiNo);
        Assert.Equal(15, FrmYotei.GetIchiran().Rows.Count);
        Assert.Equal("13:00", FrmYotei.GetIchiran().Select("YOTEI_NO = 4")[0]["KAISHI_JIKOKU"]);
    }

    [Fact]
    public void 出荷実績で使われている予定は削除できない()
    {
        Assert.NotNull(FrmYotei.GetSakujoFukaRiyu(1));
    }

    [Fact]
    public void 使われていない予定は削除できる()
    {
        // サンプルの予定はどれも伝票があるので、使われていない予定を足して消す
        int yoteiNo = FrmYotei.SaveYotei(NewData());
        Assert.Null(FrmYotei.GetSakujoFukaRiyu(yoteiNo));

        FrmYotei.DeleteYotei(yoteiNo);

        Assert.False(FrmYotei.IsSonzai(yoteiNo));
        Assert.True(FrmYotei.IsSonzai(4));
    }
}

/// <summary>
/// 出荷実績の登録・削除の処理
/// </summary>
[Collection("DB")]
public sealed class FrmJissekiTests : GamenTestBase
{
    private static FrmJisseki.JissekiData NewData(string no) => new()
    {
        ShukkaNo = no,
        // サンプルデータのない日（12/08）
        ShukkaBi = "2026-12-08",
        YoteiNo = 4,
        KeiyakuCd = "K001",
        HaigoNo = "A04163",
        ShaBan = "777",
        SeizoRyo = 3.75m,
        RuikeiDaisu = 1,
        HatsuJikoku = "08:10",
    };

    [Fact]
    public void キーがなければ追加する()
    {
        FrmJisseki.SaveJisseki(NewData("904-04"), true);

        Assert.True(FrmJisseki.IsSonzai("904-04"));
        Assert.Equal(37L, Count("SELECT COUNT(*) FROM T_JISSEKI"));
        Assert.Equal(1, FrmJisseki.GetIchiran("2026-12-08").Rows.Count);
    }

    [Fact]
    public void キーがあれば更新し予定なしはNULLにする()
    {
        var data = NewData("903-01");
        data.YoteiNo = null;
        data.ShaBan = "999";

        FrmJisseki.SaveJisseki(data, false);

        // 出荷日を 2026-12-08 に変えたので、その日の一覧に出る
        var row = FrmJisseki.GetIchiran("2026-12-08").Select("SHUKKA_NO = '903-01'")[0];
        Assert.Equal("999", row["SHA_BAN"]);
        Assert.Equal(DBNull.Value, row["YOTEI_NO"]);
    }

    [Fact]
    public void 新規で既存の出荷Noを登録すると例外でその伝票を置き換えない()
    {
        // 12/02 を表示 →「新規」→ 出荷No に 12/01 の伝票（901-02）の番号を打って登録する
        var data = NewData("901-02");

        Assert.Throws<InvalidOperationException>(() => FrmJisseki.SaveJisseki(data, true));

        var row = FrmJisseki.GetIchiran("2026-12-01").Select("SHUKKA_NO = '901-02'")[0];
        Assert.Equal("318", row["SHA_BAN"]);
        Assert.Equal("08:20", row["HATSU_JIKOKU"]);
        Assert.Equal(0, FrmJisseki.GetIchiran("2026-12-08").Rows.Count);
    }

    [Fact]
    public void 一覧はその出荷日の伝票を発時刻順に出し同じ時刻は出荷No順()
    {
        // 発時刻が早いが出荷Noは大きい伝票と、901-02 と同じ時刻の伝票を足す
        var hayai = NewData("901-09");
        hayai.ShukkaBi = "2026-12-01";
        hayai.HatsuJikoku = "08:10";
        FrmJisseki.SaveJisseki(hayai, true);
        var onaji = NewData("901-01");
        onaji.ShukkaBi = "2026-12-01";
        onaji.HatsuJikoku = "08:20";
        FrmJisseki.SaveJisseki(onaji, true);

        var dt = FrmJisseki.GetIchiran("2026-12-01");

        var no = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["SHUKKA_NO"])).ToArray();
        Assert.Equal(new[] { "901-09", "901-01", "901-02", "901-03", "905-01", "905-02", "906-01", "905-03", "906-02" }, no);
        // 一覧に出す施工者名・現場名を持つ
        var row = dt.Select("SHUKKA_NO = '901-02'")[0];
        Assert.Equal("架空開発株式会社", row["SEKOSHA_MEI"]);
        Assert.Equal("架空中央倉庫新築工事", row["GENBA_MEI"]);
        Assert.Equal("08:20", row["HATSU_JIKOKU"]);
    }

    [Fact]
    public void 一覧にほかの日の伝票は出ない()
    {
        var no = FrmJisseki.GetIchiran("2026-12-02").Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["SHUKKA_NO"])).ToArray();

        Assert.Equal(new[] { "907-01", "907-02", "902-01", "907-03", "902-02", "903-01", "903-02" }, no);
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
    public void 出荷日を変えるとその日のほかの伝票と当日累計バッチ数が重なるときは重なる番号を返す()
    {
        // 901-03（当日累計 3、4）を 2026-12-02（当日累計 1〜12）に移すと、3、4 が重なる
        Assert.Equal(new[] { 3, 4 }, FrmJisseki.GetJufukuRuikeiBatchNo("901-03", "2026-12-02"));
        // 906-02（当日累計 12、13）を 2026-12-02 に移すと、12 だけ重なる
        Assert.Equal(new[] { 12 }, FrmJisseki.GetJufukuRuikeiBatchNo("906-02", "2026-12-02"));
        // 同じ日のまま（自分のバッチとは重ならない）、バッチのない日へ移す
        Assert.Empty(FrmJisseki.GetJufukuRuikeiBatchNo("901-03", "2026-12-01"));
        Assert.Empty(FrmJisseki.GetJufukuRuikeiBatchNo("901-03", "2026-12-08"));
    }

    [Fact]
    public void 前の版のDBで同じ日の伝票どうしの当日累計が重なっていても出荷日を変えなければ重なりとしない()
    {
        // 903-01 の当日累計 11 を 5 にすると、902-01 のバッチ（当日累計 5）と重なる
        DbAccess.Execute("UPDATE T_DOKAJU SET RUIKEI_BATCH_NO = 5 WHERE SHUKKA_NO = '903-01'");

        // 出荷日を変えずに車番だけ直して登録するとき（どちらの伝票も）
        Assert.Empty(FrmJisseki.GetJufukuRuikeiBatchNo("903-01", "2026-12-02"));
        Assert.Empty(FrmJisseki.GetJufukuRuikeiBatchNo("902-01", "2026-12-02"));
        // 出荷日を変えるときは今までどおり調べる（903-01 を 12/01 に移すと 905-01 の当日累計 5 と重なる）
        Assert.Equal(new[] { 5 }, FrmJisseki.GetJufukuRuikeiBatchNo("903-01", "2026-12-01"));
    }

    [Fact]
    public void 登録のトランザクションの中でも当日累計バッチ数の重なりを調べ重なれば例外で出荷日を変えない()
    {
        // 画面のチェックの後でほかの PC が同じ日にバッチを足したときも、登録で止める。
        // 901-03（当日累計 3、4）を 2026-12-02（当日累計 1〜12）に移す
        var row = FrmJisseki.GetIchiran("2026-12-01").Select("SHUKKA_NO = '901-03'")[0];
        var data = new FrmJisseki.JissekiData
        {
            ShukkaNo = "901-03",
            ShukkaBi = "2026-12-02",
            YoteiNo = DbAccess.ToInt(row["YOTEI_NO"]),
            KeiyakuCd = DbAccess.ToStr(row["KEIYAKU_CD"]),
            HaigoNo = DbAccess.ToStr(row["HAIGO_NO"]),
            ShaBan = DbAccess.ToStr(row["SHA_BAN"]),
            SeizoRyo = DbAccess.ToDecimal(row["SEIZO_RYO"]) ?? 0m,
            RuikeiDaisu = DbAccess.ToInt(row["RUIKEI_DAISU"]) ?? 0,
            HatsuJikoku = DbAccess.ToStr(row["HATSU_JIKOKU"]),
        };

        var ex = Assert.Throws<InvalidOperationException>(() => FrmJisseki.SaveJisseki(data, false));

        Assert.Contains("当日累計", ex.Message);
        Assert.Equal("2026-12-01", FrmJisseki.GetShukkaBi("901-03"));
        // 重ならない日（12/08）へは移せる
        data.ShukkaBi = "2026-12-08";
        FrmJisseki.SaveJisseki(data, false);
        Assert.Equal("2026-12-08", FrmJisseki.GetShukkaBi("901-03"));
    }

    [Fact]
    public void 予定の一覧は先頭が予定なしで引き継ぐ値を持つ()
    {
        var dt = FrmJisseki.GetYoteiList();

        // 予定なし ＋ サンプルの予定 15 件（出荷日順）
        Assert.Equal(16, dt.Rows.Count);
        Assert.Equal("", dt.Rows[0]["YOTEI_NO"]);
        Assert.Equal("1", dt.Rows[1]["YOTEI_NO"]);
        Assert.Equal("2026-12-01", dt.Rows[1]["SHUKKA_BI"]);
        Assert.Equal("K001", dt.Rows[1]["KEIYAKU_CD"]);
        Assert.Equal("A04163", dt.Rows[1]["HAIGO_NO"]);
    }

    [Fact]
    public void 動荷重がある出荷実績は削除できない()
    {
        Assert.NotNull(FrmJisseki.GetSakujoFukaRiyu("901-02"));
    }

    [Fact]
    public void 動荷重がない出荷実績は削除できる()
    {
        FrmJisseki.SaveJisseki(NewData("904-04"), true);

        Assert.Null(FrmJisseki.GetSakujoFukaRiyu("904-04"));
        FrmJisseki.DeleteJisseki("904-04");

        Assert.False(FrmJisseki.IsSonzai("904-04"));
    }
}

/// <summary>
/// 動荷重（表面水含む）のバッチの登録・削除の処理
/// </summary>
[Collection("DB")]
public sealed class FrmDokajuTests : GamenTestBase
{
    private static FrmDokaju.DokajuGyo[] Gyo2() => new[]
    {
        new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 500m, KeiryoChi = 501m },
        new FrmDokaju.DokajuGyo { BinNo = 4, SetteiChi = 400m, KeiryoChi = 398m, HyomensuiRitsu = 2.5m },
    };

    [Fact]
    public void バッチ一覧はその出荷日に製造したバッチを計量時刻順に伝票の情報と出す()
    {
        var dt = FrmDokaju.GetBatchIchiran("2026-12-01");

        var batch = dt.Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["KEIRYO_JIKOKU"]) + " " + DbAccess.ToStr(r["RUIKEI_BATCH_NO"]) + " " +
                         DbAccess.ToStr(r["SHUKKA_NO"]) + " " + DbAccess.ToStr(r["BATCH_NO"]))
            .ToArray();
        Assert.Equal(13, batch.Length);
        Assert.Equal(new[] { "08:12 1 901-02 1", "08:16 2 901-02 2", "08:33 3 901-03 1", "08:37 4 901-03 2", "08:51 5 905-01 1" },
            batch.Take(5).ToArray());
        Assert.Equal("10:10 13 906-02 2", batch[12]);
        var row = dt.Rows[2];
        Assert.Equal("526", DbAccess.ToStr(row["SHA_BAN"]));
        Assert.Equal("架空中央倉庫新築工事", DbAccess.ToStr(row["GENBA_MEI"]));
        Assert.Equal("A04163", DbAccess.ToStr(row["HAIGO_NO"]));
        Assert.Equal(2.00m, DbAccess.ToDecimal(row["NERI_RYO"]));
    }

    [Fact]
    public void バッチ一覧は計量時刻が同じなら当日累計順でほかの日のバッチは出ない()
    {
        // 901-03 のバッチ 2（当日累計 4）を一番早い時刻に、バッチ 1（当日累計 3）を 901-02 のバッチ 2 と同じ時刻にする
        DbAccess.Execute("UPDATE T_DOKAJU SET KEIRYO_JIKOKU = '08:00' WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 2");
        DbAccess.Execute("UPDATE T_DOKAJU SET KEIRYO_JIKOKU = '08:16' WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 1");

        var ruikei = FrmDokaju.GetBatchIchiran("2026-12-01").Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToInt(r["RUIKEI_BATCH_NO"]) ?? 0).Take(4).ToArray();

        Assert.Equal(new[] { 4, 1, 2, 3 }, ruikei);
        Assert.Equal(12, FrmDokaju.GetBatchIchiran("2026-12-02").Rows.Count);
        Assert.Equal(0, FrmDokaju.GetBatchIchiran("2026-12-08").Rows.Count);
    }

    [Fact]
    public void 計量時刻が空欄のバッチ_前の版のDB_も一覧に出せて先頭に並ぶ()
    {
        // 前の版の DB から列を足したときは、計量時刻が NULL のまま
        DbAccess.Execute("UPDATE T_DOKAJU SET KEIRYO_JIKOKU = NULL WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 2");

        var dt = FrmDokaju.GetBatchIchiran("2026-12-01");

        Assert.Equal(13, dt.Rows.Count);
        Assert.Equal("", DbAccess.ToStr(dt.Rows[0]["KEIRYO_JIKOKU"]));
        Assert.Equal(4, DbAccess.ToInt(dt.Rows[0]["RUIKEI_BATCH_NO"]));
        Assert.Equal("08:12", DbAccess.ToStr(dt.Rows[1]["KEIRYO_JIKOKU"]));
    }

    [Fact]
    public void 新しい当日累計はその出荷日の最大プラス1で日付が変わると1から()
    {
        Assert.Equal(14, FrmDokaju.GetNextRuikeiBatchNo("2026-12-01"));
        Assert.Equal(13, FrmDokaju.GetNextRuikeiBatchNo("2026-12-02"));
        Assert.Equal(1, FrmDokaju.GetNextRuikeiBatchNo("2026-12-08"));
    }

    [Fact]
    public void 新しいバッチ数はその伝票の最大プラス1()
    {
        Assert.Equal(3, FrmDokaju.GetNextBatchNo("901-02"));
        Assert.Equal(2, FrmDokaju.GetNextBatchNo("905-03"));
    }

    [Fact]
    public void 新規のバッチ用の伝票はその出荷日の伝票を発時刻順に出す()
    {
        var dt = FrmDokaju.GetShukkaList("2026-12-02");

        var no = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["SHUKKA_NO"])).ToArray();
        Assert.Equal(new[] { "907-01", "907-02", "902-01", "907-03", "902-02", "903-01", "903-02" }, no);
        Assert.Contains("09:10", DbAccess.ToStr(dt.Rows[2]["HYOJI"]));
        Assert.Equal(3.00m, DbAccess.ToDecimal(dt.Rows[2]["SEIZO_RYO"]));
    }

    [Fact]
    public void その出荷日に当日累計を使っている伝票()
    {
        Assert.Equal("901-03", FrmDokaju.GetRuikeiShiyoShukkaNo("2026-12-01", 3));
        Assert.Equal("901-02", FrmDokaju.GetRuikeiShiyoShukkaNo("2026-12-01", 1));
        Assert.Equal("", FrmDokaju.GetRuikeiShiyoShukkaNo("2026-12-01", 14));
        // 日付が変われば別の番号
        Assert.Equal("907-02", FrmDokaju.GetRuikeiShiyoShukkaNo("2026-12-02", 3));
        Assert.Equal("", FrmDokaju.GetRuikeiShiyoShukkaNo("2026-12-08", 1));
    }

    [Fact]
    public void 計量時刻はバッチ単位で持つ()
    {
        Assert.Equal("08:33", FrmDokaju.GetKeiryoJikoku("901-03", 1));
        Assert.Equal("", FrmDokaju.GetKeiryoJikoku("901-03", 9));
    }

    [Fact]
    public void 新規でその日にほかの伝票が使っている当日累計は例外で何も変えない()
    {
        // 901-02 のバッチ 3 に、901-03 が使っている当日累計 3 を新規で入れようとする
        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch("901-02", 3, 3, "08:50", 1.50m, Gyo2(), true));

        Assert.False(FrmDokaju.IsBatchSonzai("901-02", 3));
        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 1"));
    }

    [Fact]
    public void 新規で同じ伝票の既存のバッチ数を打っても丸ごと置き換えない()
    {
        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch("901-02", 1, 14, "08:50", 1.50m, Gyo2(), true));

        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 1"));
        Assert.Equal(2.00m, FrmDokaju.GetNeriRyo("901-02", 1));
    }

    [Fact]
    public void 新規で別の日に使われている当日累計は使える()
    {
        // 12-01 で使っている当日累計 1 は、12-08 の伝票なら使える
        FrmJisseki.SaveJisseki(new FrmJisseki.JissekiData
        {
            ShukkaNo = "904-04", ShukkaBi = "2026-12-08", YoteiNo = 4, KeiyakuCd = "K001", HaigoNo = "A04163",
            ShaBan = "777", SeizoRyo = 3.75m, RuikeiDaisu = 1, HatsuJikoku = "08:10",
        }, true);

        FrmDokaju.SaveBatch("904-04", 1, 1, "08:01", 2.00m, Gyo2(), true);

        Assert.True(FrmDokaju.IsBatchSonzai("904-04", 1));
        Assert.Equal("08:01", FrmDokaju.GetKeiryoJikoku("904-04", 1));
        Assert.Equal(1, FrmDokaju.GetRuikeiBatchNo("904-04", 1));
    }

    [Fact]
    public void 明細は使用中のビンと登録済みのビンを行にする()
    {
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO IN (8, 13)");

        var dt = FrmDokaju.GetMeisai("901-02", 1);

        // 13 ビンのうち未使用は 8（セメント）と 13。8 は登録済みなので残る
        Assert.Equal(12, dt.Rows.Count);
        Assert.Equal(613m, DbAccess.ToDecimal(dt.Select("BIN_NO = 8")[0]["SETTEI_CHI"]));
        Assert.Equal(2.6m, DbAccess.ToDecimal(dt.Select("BIN_NO = 4")[0]["HYOMENSUI_RITSU"]));
        Assert.Equal(DBNull.Value, dt.Select("BIN_NO = 9")[0]["SETTEI_CHI"]);
    }

    [Fact]
    public void 明細はビン番号順に並べる()
    {
        var dt = FrmDokaju.GetMeisai("901-02", 1);

        var binNo = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToInt(r["BIN_NO"]) ?? 0).ToArray();
        Assert.Equal(Enumerable.Range(1, 13).ToArray(), binNo);
        // ビン 1 は粗骨材の砕石2005（配合表の順ではなく貯蔵ビンの並び。材料名は実際の材料名）
        Assert.Equal("砕石2005", DbAccess.ToStr(dt.Rows[0]["ZAIRYO_MEI"]));
    }

    [Fact]
    public void バッチを追加して計量時刻と練量と値を入れる()
    {
        // 901-02 の次のバッチ数は 3、2026-12-01 の次の当日累計は 14
        FrmDokaju.SaveBatch("901-02", 3, 14, "10:20", 1.50m, Gyo2(), true);

        Assert.True(FrmDokaju.IsBatchSonzai("901-02", 3));
        Assert.Equal(1.50m, FrmDokaju.GetNeriRyo("901-02", 3));
        Assert.Equal("10:20", FrmDokaju.GetKeiryoJikoku("901-02", 3));
        Assert.Equal(14, FrmDokaju.GetRuikeiBatchNo("901-02", 3));
        // 計量時刻はバッチのすべてのビンの行に入れる
        Assert.Equal(2L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 3 AND KEIRYO_JIKOKU = '10:20'"));
        Assert.Equal(14, FrmDokaju.GetBatchIchiran("2026-12-01").Rows.Count);
    }

    [Fact]
    public void 登録済みのバッチは入れ直す()
    {
        FrmDokaju.SaveBatch("901-02", 1, 1, "08:22", 2.30m, new[]
        {
            new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 830m, KeiryoChi = 829m },
        }, false);

        var dt = FrmDokaju.GetMeisai("901-02", 1);
        Assert.Equal(829m, DbAccess.ToDecimal(dt.Select("BIN_NO = 8")[0]["KEIRYO_CHI"]));
        Assert.Equal(DBNull.Value, dt.Select("BIN_NO = 7")[0]["SETTEI_CHI"]);
        Assert.Equal(2.30m, FrmDokaju.GetNeriRyo("901-02", 1));
        Assert.Equal("08:22", FrmDokaju.GetKeiryoJikoku("901-02", 1));
        // ほかのバッチは変わらない
        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 2"));
        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 1"));
    }

    [Fact]
    public void 登録するビンがないときは例外で何も変えない()
    {
        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch("901-02", 1, 1, "08:12", 2.00m, Array.Empty<FrmDokaju.DokajuGyo>(), false));

        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 1"));
    }

    [Fact]
    public void 途中で失敗したら巻き戻す()
    {
        // 同じビンを2回入れると主キー違反になる
        Assert.ThrowsAny<Exception>(() => FrmDokaju.SaveBatch("901-02", 1, 1, "08:12", 2.00m, new[]
        {
            new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 1m, KeiryoChi = 1m },
            new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 2m, KeiryoChi = 2m },
        }, false));

        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 1"));
        Assert.Equal(613m, DbAccess.ToDecimal(FrmDokaju.GetMeisai("901-02", 1).Select("BIN_NO = 8")[0]["SETTEI_CHI"]));
    }

    [Fact]
    public void バッチを削除する()
    {
        FrmDokaju.DeleteBatch("901-02", 2);

        Assert.False(FrmDokaju.IsBatchSonzai("901-02", 2));
        Assert.True(FrmDokaju.IsBatchSonzai("901-02", 1));
    }
}
