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

        Assert.Equal(5, yoteiNo);
        var row = FrmYotei.GetIchiran().Select("YOTEI_NO = 5")[0];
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
        Assert.Equal(4, FrmYotei.GetIchiran().Rows.Count);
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
        Assert.Null(FrmYotei.GetSakujoFukaRiyu(4));

        FrmYotei.DeleteYotei(4);

        Assert.False(FrmYotei.IsSonzai(4));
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
        ShukkaBi = "2026-12-04",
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
        FrmJisseki.SaveJisseki(NewData("904-01"), true);

        Assert.True(FrmJisseki.IsSonzai("904-01"));
        Assert.Equal(5L, Count("SELECT COUNT(*) FROM T_JISSEKI"));
        Assert.Equal(1, FrmJisseki.GetIchiran("2026-12-04").Rows.Count);
    }

    [Fact]
    public void キーがあれば更新し予定なしはNULLにする()
    {
        var data = NewData("903-01");
        data.YoteiNo = null;
        data.ShaBan = "999";

        FrmJisseki.SaveJisseki(data, false);

        // 出荷日を 2026-12-04 に変えたので、その日の一覧に出る
        var row = FrmJisseki.GetIchiran("2026-12-04").Select("SHUKKA_NO = '903-01'")[0];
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
        Assert.Equal(0, FrmJisseki.GetIchiran("2026-12-04").Rows.Count);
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
        Assert.Equal(new[] { "901-09", "901-01", "901-02", "901-03" }, no);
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

        Assert.Equal(new[] { "902-01", "903-01" }, no);
        Assert.Equal(0, FrmJisseki.GetIchiran("2026-12-03").Rows.Count);
    }

    [Fact]
    public void 実績がある最新の出荷日()
    {
        Assert.Equal("2026-12-02", FrmJisseki.GetSaishinShukkaBi());

        DbAccess.Execute("DELETE FROM T_JISSEKI");
        Assert.Equal("", FrmJisseki.GetSaishinShukkaBi());
    }

    [Fact]
    public void 出荷日を変えるとその日のほかの伝票とバッチ番号が重なるときは重なる番号を返す()
    {
        // 901-03（バッチ 3、4）を 2026-12-02 に移すと、903-01 のバッチ 3 と重なる
        Assert.Equal(new[] { 3 }, FrmJisseki.GetJufukuBatchNo("901-03", "2026-12-02"));
        // 901-02（バッチ 1、2）を 2026-12-02 に移すと、902-01 のバッチ 1、2 と重なる
        Assert.Equal(new[] { 1, 2 }, FrmJisseki.GetJufukuBatchNo("901-02", "2026-12-02"));
        // 同じ日のまま（自分のバッチとは重ならない）、バッチのない日へ移す
        Assert.Empty(FrmJisseki.GetJufukuBatchNo("901-03", "2026-12-01"));
        Assert.Empty(FrmJisseki.GetJufukuBatchNo("901-03", "2026-12-04"));
    }

    [Fact]
    public void 前の版のDBで同じ日の伝票どうしのバッチ番号が重なっていても出荷日を変えなければ重なりとしない()
    {
        // 前の版の DB は伝票ごとに 1、2 と振っている。12/02 の 903-01 のバッチ 3 を 1 にすると、902-01（1、2）と重なる
        DbAccess.Execute("UPDATE T_DOKAJU SET BATCH_NO = 1 WHERE SHUKKA_NO = '903-01' AND BATCH_NO = 3");

        // 出荷日を変えずに車番だけ直して登録するとき（どちらの伝票も）
        Assert.Empty(FrmJisseki.GetJufukuBatchNo("903-01", "2026-12-02"));
        Assert.Empty(FrmJisseki.GetJufukuBatchNo("902-01", "2026-12-02"));
        // 出荷日を変えるときは今までどおり調べる（903-01 を 12/01 に移すと 901-02 のバッチ 1 と重なる）
        Assert.Equal(new[] { 1 }, FrmJisseki.GetJufukuBatchNo("903-01", "2026-12-01"));
    }

    [Fact]
    public void 予定の一覧は先頭が予定なしで引き継ぐ値を持つ()
    {
        var dt = FrmJisseki.GetYoteiList();

        Assert.Equal(5, dt.Rows.Count);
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
        FrmJisseki.SaveJisseki(NewData("904-01"), true);

        Assert.Null(FrmJisseki.GetSakujoFukaRiyu("904-01"));
        FrmJisseki.DeleteJisseki("904-01");

        Assert.False(FrmJisseki.IsSonzai("904-01"));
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
            .Select(r => DbAccess.ToStr(r["KEIRYO_JIKOKU"]) + " " + DbAccess.ToStr(r["BATCH_NO"]) + " " + DbAccess.ToStr(r["SHUKKA_NO"]))
            .ToArray();
        Assert.Equal(new[] { "08:12 1 901-02", "08:16 2 901-02", "08:33 3 901-03", "08:37 4 901-03" }, batch);
        var row = dt.Rows[2];
        Assert.Equal("526", DbAccess.ToStr(row["SHA_BAN"]));
        Assert.Equal("架空中央倉庫新築工事", DbAccess.ToStr(row["GENBA_MEI"]));
        Assert.Equal("A04163", DbAccess.ToStr(row["HAIGO_NO"]));
        Assert.Equal(2.00m, DbAccess.ToDecimal(row["NERI_RYO"]));
    }

    [Fact]
    public void バッチ一覧は計量時刻が同じならバッチ番号順でほかの日のバッチは出ない()
    {
        // 901-03 のバッチ 4 を一番早い時刻に、バッチ 3 を 901-02 のバッチ 2 と同じ時刻にする
        DbAccess.Execute("UPDATE T_DOKAJU SET KEIRYO_JIKOKU = '08:00' WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 4");
        DbAccess.Execute("UPDATE T_DOKAJU SET KEIRYO_JIKOKU = '08:16' WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 3");

        var batchNo = FrmDokaju.GetBatchIchiran("2026-12-01").Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToInt(r["BATCH_NO"]) ?? 0).ToArray();

        Assert.Equal(new[] { 4, 1, 2, 3 }, batchNo);
        Assert.Equal(3, FrmDokaju.GetBatchIchiran("2026-12-02").Rows.Count);
        Assert.Equal(0, FrmDokaju.GetBatchIchiran("2026-12-04").Rows.Count);
    }

    [Fact]
    public void 計量時刻が空欄のバッチ_前の版のDB_も一覧に出せて先頭に並ぶ()
    {
        // 前の版の DB から列を足したときは、計量時刻が NULL のまま
        DbAccess.Execute("UPDATE T_DOKAJU SET KEIRYO_JIKOKU = NULL WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 4");

        var dt = FrmDokaju.GetBatchIchiran("2026-12-01");

        Assert.Equal(4, dt.Rows.Count);
        Assert.Equal("", DbAccess.ToStr(dt.Rows[0]["KEIRYO_JIKOKU"]));
        Assert.Equal(4, DbAccess.ToInt(dt.Rows[0]["BATCH_NO"]));
        Assert.Equal("08:12", DbAccess.ToStr(dt.Rows[1]["KEIRYO_JIKOKU"]));
    }

    [Fact]
    public void 新しいバッチ番号はその出荷日の最大プラス1で日付が変わると1から()
    {
        Assert.Equal(5, FrmDokaju.GetNextBatchNo("2026-12-01"));
        Assert.Equal(4, FrmDokaju.GetNextBatchNo("2026-12-02"));
        Assert.Equal(1, FrmDokaju.GetNextBatchNo("2026-12-04"));
    }

    [Fact]
    public void 新規のバッチ用の伝票はその出荷日の伝票を発時刻順に出す()
    {
        var dt = FrmDokaju.GetShukkaList("2026-12-02");

        var no = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToStr(r["SHUKKA_NO"])).ToArray();
        Assert.Equal(new[] { "902-01", "903-01" }, no);
        Assert.Contains("09:10", DbAccess.ToStr(dt.Rows[0]["HYOJI"]));
        Assert.Equal(3.00m, DbAccess.ToDecimal(dt.Rows[0]["SEIZO_RYO"]));
    }

    [Fact]
    public void その出荷日にバッチ番号を使っている伝票()
    {
        Assert.Equal("901-03", FrmDokaju.GetBatchShiyoShukkaNo("2026-12-01", 3));
        Assert.Equal("901-02", FrmDokaju.GetBatchShiyoShukkaNo("2026-12-01", 1));
        Assert.Equal("", FrmDokaju.GetBatchShiyoShukkaNo("2026-12-01", 5));
        // 日付が変われば別の番号
        Assert.Equal("903-01", FrmDokaju.GetBatchShiyoShukkaNo("2026-12-02", 3));
        Assert.Equal("", FrmDokaju.GetBatchShiyoShukkaNo("2026-12-04", 1));
    }

    [Fact]
    public void 計量時刻はバッチ単位で持つ()
    {
        Assert.Equal("08:33", FrmDokaju.GetKeiryoJikoku("901-03", 3));
        Assert.Equal("", FrmDokaju.GetKeiryoJikoku("901-03", 9));
    }

    [Fact]
    public void 新規でその日にほかの伝票が使っているバッチ番号は例外で何も変えない()
    {
        // 901-02 に、901-03 が使っているバッチ 3 を新規で入れようとする
        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch("901-02", 3, "08:50", 1.50m, Gyo2(), true));

        Assert.False(FrmDokaju.IsBatchSonzai("901-02", 3));
        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 3"));
    }

    [Fact]
    public void 新規で同じ伝票の既存のバッチ番号を打っても丸ごと置き換えない()
    {
        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch("901-02", 1, "08:50", 1.50m, Gyo2(), true));

        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 1"));
        Assert.Equal(2.00m, FrmDokaju.GetNeriRyo("901-02", 1));
    }

    [Fact]
    public void 新規で別の日に使われている番号は使える()
    {
        // 2026-12-02 のバッチ 5 はまだない（2026-12-01 には 5 もない）。12-01 で使っている 1 は 12-04 の伝票なら使える
        FrmJisseki.SaveJisseki(new FrmJisseki.JissekiData
        {
            ShukkaNo = "904-01", ShukkaBi = "2026-12-04", YoteiNo = 4, KeiyakuCd = "K001", HaigoNo = "A04163",
            ShaBan = "777", SeizoRyo = 3.75m, RuikeiDaisu = 1, HatsuJikoku = "08:10",
        }, true);

        FrmDokaju.SaveBatch("904-01", 1, "08:01", 2.00m, Gyo2(), true);

        Assert.True(FrmDokaju.IsBatchSonzai("904-01", 1));
        Assert.Equal("08:01", FrmDokaju.GetKeiryoJikoku("904-01", 1));
    }

    [Fact]
    public void 明細は使用中のビンと登録済みのビンを行にする()
    {
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO IN (8, 13)");

        var dt = FrmDokaju.GetMeisai("901-02", 1);

        // 13 ビンのうち未使用は 8（セメント）と 13。8 は登録済みなので残る
        Assert.Equal(12, dt.Rows.Count);
        Assert.Equal(615m, DbAccess.ToDecimal(dt.Select("BIN_NO = 8")[0]["SETTEI_CHI"]));
        Assert.Equal(2.6m, DbAccess.ToDecimal(dt.Select("BIN_NO = 4")[0]["HYOMENSUI_RITSU"]));
        Assert.Equal(DBNull.Value, dt.Select("BIN_NO = 9")[0]["SETTEI_CHI"]);
    }

    [Fact]
    public void 明細はビン番号順に並べる()
    {
        var dt = FrmDokaju.GetMeisai("901-02", 1);

        var binNo = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToInt(r["BIN_NO"]) ?? 0).ToArray();
        Assert.Equal(Enumerable.Range(1, 13).ToArray(), binNo);
        // ビン 1 は粗骨材①（配合表の順ではなく貯蔵ビンの並び）
        Assert.Equal("粗骨材①", DbAccess.ToStr(dt.Rows[0]["ZAIRYO_MEI"]));
    }

    [Fact]
    public void バッチを追加して計量時刻と練量と値を入れる()
    {
        // 2026-12-01 の次の番号は 5（901-03 が 3、4 を使っている）
        FrmDokaju.SaveBatch("901-02", 5, "08:50", 1.50m, Gyo2(), true);

        Assert.True(FrmDokaju.IsBatchSonzai("901-02", 5));
        Assert.Equal(1.50m, FrmDokaju.GetNeriRyo("901-02", 5));
        Assert.Equal("08:50", FrmDokaju.GetKeiryoJikoku("901-02", 5));
        // 計量時刻はバッチのすべてのビンの行に入れる
        Assert.Equal(2L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 5 AND KEIRYO_JIKOKU = '08:50'"));
        Assert.Equal(5, FrmDokaju.GetBatchIchiran("2026-12-01").Rows.Count);
    }

    [Fact]
    public void 登録済みのバッチは入れ直す()
    {
        FrmDokaju.SaveBatch("901-02", 1, "08:22", 2.30m, new[]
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
        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-03' AND BATCH_NO = 3"));
    }

    [Fact]
    public void 登録するビンがないときは例外で何も変えない()
    {
        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch("901-02", 1, "08:12", 2.00m, Array.Empty<FrmDokaju.DokajuGyo>(), false));

        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 1"));
    }

    [Fact]
    public void 途中で失敗したら巻き戻す()
    {
        // 同じビンを2回入れると主キー違反になる
        Assert.ThrowsAny<Exception>(() => FrmDokaju.SaveBatch("901-02", 1, "08:12", 2.00m, new[]
        {
            new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 1m, KeiryoChi = 1m },
            new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 2m, KeiryoChi = 2m },
        }, false));

        Assert.Equal(9L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE SHUKKA_NO = '901-02' AND BATCH_NO = 1"));
        Assert.Equal(615m, DbAccess.ToDecimal(FrmDokaju.GetMeisai("901-02", 1).Select("BIN_NO = 8")[0]["SETTEI_CHI"]));
    }

    [Fact]
    public void バッチを削除する()
    {
        FrmDokaju.DeleteBatch("901-02", 2);

        Assert.False(FrmDokaju.IsBatchSonzai("901-02", 2));
        Assert.True(FrmDokaju.IsBatchSonzai("901-02", 1));
    }
}
