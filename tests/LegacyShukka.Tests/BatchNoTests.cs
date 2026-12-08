using LegacyShukka.Common;
using LegacyShukka.Report;
using LegacyShukka.Shukka;

namespace LegacyShukka.Tests;

/// <summary>
/// 動荷重の2種類のバッチ番号（当日累計バッチ数 RUIKEI_BATCH_NO と、伝票の中のバッチ数 BATCH_NO）。
/// サンプルデータのない日（2026-12-10、2026-12-11）に予定と伝票を作って確かめる
/// （T1・T2 は 12-10 の予定 001-01 の伝票 001-01-01・001-01-02、T11 は 12-11 の伝票 001-01-01。T1 と T11 は出荷No-枝番-伝票No が同じで出荷日が違う）
/// </summary>
[Collection("DB")]
public sealed class BatchNoTests : GamenTestBase
{
    private const string HI_A = "2026-12-10";
    private const string HI_B = "2026-12-11";

    private static FrmDokaju.DokajuGyo[] Gyo2() => new[]
    {
        new FrmDokaju.DokajuGyo { BinNo = 8, SetteiChi = 500m, KeiryoChi = 501m },
        new FrmDokaju.DokajuGyo { BinNo = 4, SetteiChi = 400m, KeiryoChi = 398m, HyomensuiRitsu = 2.5m },
    };

    private static readonly DenpyoKey T1 = TestData.Dk(HI_A, "001-01-01");
    private static readonly DenpyoKey T2 = TestData.Dk(HI_A, "001-01-02");
    private static readonly DenpyoKey T11 = TestData.Dk(HI_B, "001-01-01");

    /// <summary>テスト用の伝票を足す（その日に K001・A04163 の予定がなければ先に作る）。足した伝票のキーを返す</summary>
    private static DenpyoKey AddJisseki(string shukkaBi, string hatsuJikoku)
    {
        YoteiKey yotei = FrmYotei.GetJufukuKey(shukkaBi, "K001", "A04163") ?? FrmYotei.SaveYotei(new FrmYotei.YoteiData
        {
            ShukkaBi = shukkaBi, KeiyakuCd = "K001", HaigoNo = "A04163", YoteiSuryo = 8.00m, KaishiJikoku = "08:00",
        });
        return FrmJisseki.SaveJisseki(new FrmJisseki.JissekiData
        {
            Yotei = yotei, ShaBan = "777", SeizoRyo = 4.00m, HatsuJikoku = hatsuJikoku,
        }, true);
    }

    /// <summary>
    /// 2026-12-10 に伝票 T1（バッチ数 1、2 ＝ 当日累計 1、2）と T2（バッチなし）を作る
    /// </summary>
    private static void MakeHiA()
    {
        Assert.Equal(T1, AddJisseki(HI_A, "08:20"));
        Assert.Equal(T2, AddJisseki(HI_A, "08:45"));
        FrmDokaju.SaveBatch(T1, 1, 1, "08:10", 2.00m, Gyo2(), true);
        FrmDokaju.SaveBatch(T1, 2, 2, "08:14", 2.00m, Gyo2(), true);
    }

    [Fact]
    public void バッチのない日と伝票は当日累計もバッチ数も1から()
    {
        AddJisseki(HI_A, "08:20");

        Assert.Equal(1, FrmDokaju.GetNextRuikeiBatchNo(HI_A));
        Assert.Equal(1, FrmDokaju.GetNextBatchNo(T1));
    }

    [Fact]
    public void 当日累計の初期値はその日の最大プラス1でバッチ数の初期値はその伝票の最大プラス1()
    {
        MakeHiA();

        Assert.Equal(3, FrmDokaju.GetNextRuikeiBatchNo(HI_A));
        Assert.Equal(3, FrmDokaju.GetNextBatchNo(T1));
        // 同じ日の別の伝票: バッチ数は 1 から、当日累計は日の続き
        Assert.Equal(1, FrmDokaju.GetNextBatchNo(T2));
    }

    [Fact]
    public void 同じ日の別の伝票で当日累計が続きバッチ数は1から()
    {
        MakeHiA();

        FrmDokaju.SaveBatch(T2, 1, 3, "08:35", 2.00m, Gyo2(), true);
        FrmDokaju.SaveBatch(T2, 2, 4, "08:39", 2.00m, Gyo2(), true);

        Assert.Equal(3, FrmDokaju.GetRuikeiBatchNo(T2, 1));
        Assert.Equal(4, FrmDokaju.GetRuikeiBatchNo(T2, 2));
        Assert.Equal(5, FrmDokaju.GetNextRuikeiBatchNo(HI_A));
        // 日付が変われば当日累計は 1 から
        Assert.Equal(1, FrmDokaju.GetNextRuikeiBatchNo(HI_B));
    }

    [Fact]
    public void 当日累計がその日のほかのバッチと重なるときは例外で何も変えない()
    {
        MakeHiA();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch(T2, 1, 2, "08:35", 2.00m, Gyo2(), true));

        Assert.Contains("当日累計", ex.Message);
        Assert.False(FrmDokaju.IsBatchSonzai(T2, 1));
        // メッセージに出すので、出荷No-枝番と伝票No（数字）で返す
        Assert.Equal("出荷No 001-01 の伝票No 1", FrmDokaju.GetRuikeiShiyoDenpyoNo(HI_A, 2));
        Assert.Equal("", FrmDokaju.GetRuikeiShiyoDenpyoNo(HI_A, 3));
    }

    [Fact]
    public void バッチ数が同じ伝票のほかのバッチと重なるときは例外で丸ごと置き換えない()
    {
        MakeHiA();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch(T1, 1, 5, "08:35", 1.50m, Gyo2(), true));

        Assert.Contains("バッチ数", ex.Message);
        Assert.Equal(2.00m, FrmDokaju.GetNeriRyo(T1, 1));
        Assert.Equal(1, FrmDokaju.GetRuikeiBatchNo(T1, 1));
    }

    [Fact]
    public void ほかの伝票と同じバッチ数やほかの日と同じ当日累計は使える()
    {
        MakeHiA();
        Assert.Equal(T11, AddJisseki(HI_B, "08:20"));

        // T2 のバッチ数 1（T1 にもバッチ数 1 がある）、12-11 の当日累計 1（12-10 にも 1 がある）
        FrmDokaju.SaveBatch(T2, 1, 3, "08:35", 2.00m, Gyo2(), true);
        FrmDokaju.SaveBatch(T11, 1, 1, "08:10", 2.00m, Gyo2(), true);

        Assert.True(FrmDokaju.IsBatchSonzai(T2, 1));
        Assert.True(FrmDokaju.IsBatchSonzai(T11, 1));
    }

    [Fact]
    public void 登録済みのバッチの当日累計を空いている番号に直せて重なる番号には直せない()
    {
        MakeHiA();

        FrmDokaju.SaveBatch(T1, 2, 7, "08:14", 2.00m, Gyo2(), false);
        Assert.Equal(7, FrmDokaju.GetRuikeiBatchNo(T1, 2));

        Assert.Throws<InvalidOperationException>(() =>
            FrmDokaju.SaveBatch(T1, 2, 1, "08:14", 2.00m, Gyo2(), false));
        Assert.Equal(7, FrmDokaju.GetRuikeiBatchNo(T1, 2));
        // 自分の今の番号のままなら重なりとしない
        FrmDokaju.SaveBatch(T1, 2, 7, "08:15", 2.00m, Gyo2(), false);
        Assert.Equal("08:15", FrmDokaju.GetKeiryoJikoku(T1, 2));
    }

    [Fact]
    public void 前の版のDBで当日累計が重なっていても番号を変えずに直すときは登録できる()
    {
        MakeHiA();
        DbAccess.Execute("UPDATE T_DOKAJU SET RUIKEI_BATCH_NO = 1 WHERE " + TestData.DkWhere(HI_A, "001-01-01") + " AND BATCH_NO = 2");

        FrmDokaju.SaveBatch(T1, 2, 1, "08:15", 1.75m, Gyo2(), false);

        Assert.Equal(1.75m, FrmDokaju.GetNeriRyo(T1, 2));
    }

    [Fact]
    public void 当日累計はバッチのすべてのビンの行に入れる()
    {
        MakeHiA();

        Assert.Equal(2L, Count("SELECT COUNT(*) FROM T_DOKAJU WHERE " + TestData.DkWhere(HI_A, "001-01-01") + " AND BATCH_NO = 2 AND RUIKEI_BATCH_NO = 2"));
    }

    [Fact]
    public void バッチ一覧は当日累計とバッチ数を出し計量時刻が同じなら当日累計順()
    {
        MakeHiA();
        FrmDokaju.SaveBatch(T2, 1, 3, "08:14", 2.00m, Gyo2(), true);
        // 当日累計を逆にして、計量時刻が同じ 08:14 の2つの並びを当日累計で決める
        DbAccess.Execute("UPDATE T_DOKAJU SET RUIKEI_BATCH_NO = 9 WHERE " + TestData.DkWhere(HI_A, "001-01-01") + " AND BATCH_NO = 2");

        var dt = FrmDokaju.GetBatchIchiran(HI_A);

        var gyo = dt.Rows.Cast<System.Data.DataRow>()
            .Select(r => DbAccess.ToStr(r["KEIRYO_JIKOKU"]) + " " + DbAccess.ToStr(r["RUIKEI_BATCH_NO"]) + " " +
                         DbAccess.ToStr(r["DENPYO_KEY"]) + " " + DbAccess.ToStr(r["BATCH_NO"]))
            .ToArray();
        Assert.Equal(new[] { "08:10 1 001-01-01 1", "08:14 3 001-01-02 1", "08:14 9 001-01-01 2" }, gyo);
    }

    [Fact]
    public void 出荷No枝番伝票Noが同じでも出荷日が違えば別の伝票で当日累計とバッチ数はそれぞれの日で数える()
    {
        MakeHiA();
        Assert.Equal(T11, AddJisseki(HI_B, "08:20"));
        FrmDokaju.SaveBatch(T11, 1, 1, "08:10", 1.25m, Gyo2(), true);

        Assert.Equal(2.00m, FrmDokaju.GetNeriRyo(T1, 1));
        Assert.Equal(1.25m, FrmDokaju.GetNeriRyo(T11, 1));
        Assert.Equal(2, FrmDokaju.GetNextBatchNo(T11));
        Assert.Equal(2, FrmDokaju.GetNextRuikeiBatchNo(HI_B));
        FrmDokaju.DeleteBatch(T11, 1);
        Assert.True(FrmDokaju.IsBatchSonzai(T1, 1));
    }

    [Fact]
    public void 削除は伝票とバッチ数で選んだバッチだけ消す()
    {
        MakeHiA();
        FrmDokaju.SaveBatch(T2, 1, 3, "08:35", 2.00m, Gyo2(), true);

        FrmDokaju.DeleteBatch(T1, 1);

        Assert.False(FrmDokaju.IsBatchSonzai(T1, 1));
        Assert.True(FrmDokaju.IsBatchSonzai(T1, 2));
        Assert.True(FrmDokaju.IsBatchSonzai(T2, 1));
        // 消した番号は詰めない（次の番号は最大＋1 のまま）
        Assert.Equal(4, FrmDokaju.GetNextRuikeiBatchNo(HI_A));
        Assert.Equal(3, FrmDokaju.GetNextBatchNo(T1));
    }

    [Fact]
    public void 帳票の何バッチ目はバッチ数の列の値を出し当日累計は出さない()
    {
        MakeHiA();
        DbAccess.Execute("UPDATE T_DOKAJU SET BATCH_NO = 3 WHERE " + TestData.DkWhere(HI_A, "001-01-01") + " AND BATCH_NO = 2");
        DbAccess.Execute("UPDATE T_DOKAJU SET RUIKEI_BATCH_NO = 15 WHERE " + TestData.DkWhere(HI_A, "001-01-01") + "");
        DbAccess.Execute("UPDATE T_DOKAJU SET RUIKEI_BATCH_NO = 16 WHERE " + TestData.DkWhere(HI_A, "001-01-01") + " AND BATCH_NO = 3");

        var gyo = TanniryoCalc.Sakusei(T1).ToInjiGyo();

        var settei = gyo.Where(g => g.Shubetsu == TanniryoGyoShubetsu.SetteiChi).Select(g => g.BatchNo).ToArray();
        Assert.Equal(new int?[] { 1, 3 }, settei);
        Assert.DoesNotContain(gyo, g => g.BatchNo is 15 or 16);
    }
}
