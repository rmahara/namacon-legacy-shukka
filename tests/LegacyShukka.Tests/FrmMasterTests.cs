using LegacyShukka.Common;
using LegacyShukka.Master;

namespace LegacyShukka.Tests;

/// <summary>
/// 配合情報の登録・削除の処理
/// </summary>
[Collection("DB")]
public sealed class FrmHaigoTests : GamenTestBase
{
    private static FrmHaigo.HaigoData NewData(string no) => new()
    {
        HaigoNo = no,
        Yobikata = "普通 18-8-20 N",
        YobiKyodo = 18,
        Slump = 8,
        SaidaiSunpo = 20,
        CementShurui = "普通ポルトランドセメント",
        YosekiWarimashi = 1.012m,
        Biko = "",
    };

    [Fact]
    public void キーがなければ追加し空欄の数値はNULLにする()
    {
        var data = NewData("Z00001");
        data.Slump = null;

        FrmHaigo.SaveHaigo(data, true);

        var row = FrmHaigo.GetIchiran().Select("HAIGO_NO = 'Z00001'")[0];
        Assert.Equal(1.012m, DbAccess.ToDecimal(row["YOSEKI_WARIMASHI"]));
        Assert.Equal(DBNull.Value, row["SLUMP"]);
    }

    [Fact]
    public void キーがあれば更新する()
    {
        var data = NewData("A04163");
        data.Yobikata = "変更後";

        FrmHaigo.SaveHaigo(data, false);

        Assert.Equal(3, FrmHaigo.GetIchiran().Rows.Count);
        Assert.Equal("変更後", FrmHaigo.GetIchiran().Select("HAIGO_NO = 'A04163'")[0]["YOBIKATA"]);
    }

    [Fact]
    public void 新規で既存の配合番号を登録すると例外でその配合を置き換えない()
    {
        var data = NewData("A04163");
        data.Yobikata = "新規のつもり";

        Assert.Throws<InvalidOperationException>(() => FrmHaigo.SaveHaigo(data, true));

        var row = FrmHaigo.GetIchiran().Select("HAIGO_NO = 'A04163'")[0];
        Assert.Equal("普通 21-15-20 N", row["YOBIKATA"]);
        Assert.Equal(1.018m, DbAccess.ToDecimal(row["YOSEKI_WARIMASHI"]));
    }

    [Fact]
    public void 出荷実績で使われている配合は削除できない()
    {
        Assert.NotNull(FrmHaigo.GetSakujoFukaRiyu("A04163"));
    }

    [Fact]
    public void 削除すると配合表単位量もいっしょに消える()
    {
        FrmHaigo.SaveHaigo(NewData("Z00001"), true);
        FrmHaigoTanni.SaveTanni("Z00001", new[] { new FrmHaigoTanni.TanniGyo { BinNo = 1, TanniRyo = 300m } });

        Assert.Null(FrmHaigo.GetSakujoFukaRiyu("Z00001"));
        FrmHaigo.DeleteHaigo("Z00001");

        Assert.False(FrmHaigo.IsSonzai("Z00001"));
        Assert.Equal(0, FrmHaigoTanni.GetTorokuKensu("Z00001"));
    }

    [Fact]
    public void 細骨材率を登録でき空欄はNULLにする()
    {
        var ari = NewData("Z00001");
        ari.SaikotsuzaiRitsu = 45.5m;
        var nashi = NewData("Z00002");
        nashi.SaikotsuzaiRitsu = null;

        FrmHaigo.SaveHaigo(ari, true);
        FrmHaigo.SaveHaigo(nashi, true);

        Assert.Equal(45.5m, DbAccess.ToDecimal(FrmHaigo.GetIchiran().Select("HAIGO_NO = 'Z00001'")[0]["SAIKOTSUZAI_RITSU"]));
        Assert.Equal(DBNull.Value, FrmHaigo.GetIchiran().Select("HAIGO_NO = 'Z00002'")[0]["SAIKOTSUZAI_RITSU"]);
    }

    [Fact]
    public void 細骨材率を更新で空欄にできる()
    {
        var data = NewData("A04163");
        data.SaikotsuzaiRitsu = null;

        FrmHaigo.SaveHaigo(data, false);

        Assert.Equal(DBNull.Value, FrmHaigo.GetIchiran().Select("HAIGO_NO = 'A04163'")[0]["SAIKOTSUZAI_RITSU"]);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("0", true)]
    [InlineData("47.0", true)]
    [InlineData("100", true)]
    [InlineData("100.0", true)]
    [InlineData("100.1", false)]
    [InlineData("-1", false)]
    [InlineData("45.25", false)]
    [InlineData("abc", false)]
    public void 細骨材率は空欄か0から100の小数1桁まで(string text, bool kitai)
    {
        Assert.Equal(kitai, FrmHaigo.IsSaikotsuzaiRitsuOk(text));
    }
}

/// <summary>
/// 計量ビンマスタの登録・削除の処理
/// </summary>
[Collection("DB")]
public sealed class FrmBinTests : GamenTestBase
{
    [Fact]
    public void 一覧に材料区分の名前と使用の表示が付く()
    {
        var dt = FrmBin.GetIchiran();

        Assert.Equal(13, dt.Rows.Count);
        // ビン番号順（ビン 1 は粗骨材①）
        Assert.Equal("粗骨材", dt.Rows[0]["ZAIRYO_KBN_MEI"]);
        Assert.Equal("使用", dt.Rows[0]["SHIYO_MEI"]);
        Assert.Equal("混和剤", dt.Rows[12]["ZAIRYO_KBN_MEI"]);
    }

    [Fact]
    public void キーがあれば更新し使用を外せる()
    {
        FrmBin.SaveBin(new FrmBin.BinData
        {
            BinNo = 13, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "混和剤③", KeiryoKeta = 2, TanniKeta = 3, IsShiyo = false,
        }, false);

        var row = FrmBin.GetIchiran().Rows[12];
        Assert.Equal(2, DbAccess.ToInt(row["KEIRYO_KETA"]));
        Assert.Equal(0, DbAccess.ToInt(row["SHIYO_FLG"]));
        Assert.Equal("未使用", row["SHIYO_MEI"]);
    }

    [Fact]
    public void 新規で既存のビン番号を登録すると例外でそのビンを置き換えない()
    {
        // ビン 4（細骨材①）を新規のつもりで打つ
        var data = new FrmBin.BinData
        {
            BinNo = 4, ZairyoKbn = ZairyoKbn.SAIKOTSUZAI, ZairyoMei = "新規のつもり", KeiryoKeta = 2, TanniKeta = 2, IsShiyo = false,
        };

        Assert.Throws<InvalidOperationException>(() => FrmBin.SaveBin(data, true));

        var row = FrmBin.GetIchiran().Select("BIN_NO = 4")[0];
        Assert.Equal("細骨材①", row["ZAIRYO_MEI"]);
        Assert.Equal(0, DbAccess.ToInt(row["KEIRYO_KETA"]));
        Assert.Equal(1, DbAccess.ToInt(row["SHIYO_FLG"]));
    }

    [Fact]
    public void 新規で未登録のビン番号は追加できる()
    {
        FrmBin.DeleteBin(13);
        var data = new FrmBin.BinData
        {
            BinNo = 13, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "混和剤③", KeiryoKeta = 3, TanniKeta = 4, IsShiyo = true,
        };

        FrmBin.SaveBin(data, true);

        Assert.True(FrmBin.IsSonzai(13));
    }

    [Fact]
    public void 配合表単位量や動荷重で使われているビンは削除できない()
    {
        Assert.NotNull(FrmBin.GetSakujoFukaRiyu(1));
        Assert.NotNull(FrmBin.GetSakujoFukaRiyu(2));
    }

    [Fact]
    public void 使われているビンの小数桁を減らすときは確認のメッセージを出す()
    {
        // 混和剤①（ビン 11）は KEIRYO_KETA 3、TANNI_KETA 4。動荷重と配合表単位量で使われている
        var keiryoGensho = new FrmBin.BinData
        {
            BinNo = 11, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "混和剤①", KeiryoKeta = 0, TanniKeta = 4, IsShiyo = true,
        };
        var tanniGensho = new FrmBin.BinData
        {
            BinNo = 11, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "混和剤①", KeiryoKeta = 3, TanniKeta = 2, IsShiyo = true,
        };

        Assert.Contains("使用中", FrmBin.GetKetaGenshoKakunin(keiryoGensho));
        Assert.NotNull(FrmBin.GetKetaGenshoKakunin(tanniGensho));
    }

    [Fact]
    public void 小数桁を減らさないときや使われていないビンは確認しない()
    {
        var onaji = new FrmBin.BinData
        {
            BinNo = 11, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "混和剤①", KeiryoKeta = 3, TanniKeta = 4, IsShiyo = true,
        };
        var fuyasu = new FrmBin.BinData
        {
            BinNo = 11, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "混和剤①", KeiryoKeta = 4, TanniKeta = 4, IsShiyo = true,
        };
        // ビン 13（混和剤③）はどこにも使われていない
        var mishiyo = new FrmBin.BinData
        {
            BinNo = 13, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "混和剤③", KeiryoKeta = 0, TanniKeta = 0, IsShiyo = true,
        };
        var shinki = new FrmBin.BinData
        {
            BinNo = 14, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "新規", KeiryoKeta = 0, TanniKeta = 0, IsShiyo = true,
        };

        Assert.Null(FrmBin.GetKetaGenshoKakunin(onaji));
        Assert.Null(FrmBin.GetKetaGenshoKakunin(fuyasu));
        Assert.Null(FrmBin.GetKetaGenshoKakunin(mishiyo));
        Assert.Null(FrmBin.GetKetaGenshoKakunin(shinki));
    }

    [Fact]
    public void 材料区分のビンの数が上限を超える登録はできない()
    {
        // 細骨材はビン 4、5、6 の 3 つで上限。ビン 13（混和剤③、未使用）を消して細骨材として追加する
        FrmBin.DeleteBin(13);
        var tsuika = new FrmBin.BinData
        {
            BinNo = 13, ZairyoKbn = ZairyoKbn.SAIKOTSUZAI, ZairyoMei = "細骨材④", KeiryoKeta = 0, TanniKeta = 0, IsShiyo = true,
        };
        // ビン 7（水）を細骨材に変える
        var kbnHenko = new FrmBin.BinData
        {
            BinNo = 7, ZairyoKbn = ZairyoKbn.SAIKOTSUZAI, ZairyoMei = "水", KeiryoKeta = 0, TanniKeta = 0, IsShiyo = true,
        };

        Assert.Contains("細骨材", FrmBin.GetKbnJogenError(tsuika));
        Assert.Contains("3", FrmBin.GetKbnJogenError(tsuika));
        Assert.NotNull(FrmBin.GetKbnJogenError(kbnHenko));
    }

    [Fact]
    public void 使用を外したビンも材料区分のビンの数に数える()
    {
        // 帳票の列は使用を外したビンの分も取っておくので、上限の数に入れる
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO = 6");
        FrmBin.DeleteBin(13);
        var tsuika = new FrmBin.BinData
        {
            BinNo = 13, ZairyoKbn = ZairyoKbn.SAIKOTSUZAI, ZairyoMei = "細骨材④", KeiryoKeta = 0, TanniKeta = 0, IsShiyo = true,
        };

        Assert.NotNull(FrmBin.GetKbnJogenError(tsuika));
    }

    [Fact]
    public void 材料区分のビンの数が上限の中なら登録できる()
    {
        // すでにある細骨材のビンを同じ区分のまま更新する
        var koshin = new FrmBin.BinData
        {
            BinNo = 4, ZairyoKbn = ZairyoKbn.SAIKOTSUZAI, ZairyoMei = "細骨材①砕砂", KeiryoKeta = 0, TanniKeta = 1, IsShiyo = true,
        };
        // 混和剤（上限 3）のビン 13 を消して、混和剤として入れ直す
        FrmBin.DeleteBin(13);
        var tsuika = new FrmBin.BinData
        {
            BinNo = 13, ZairyoKbn = ZairyoKbn.KONWAZAI_EKI, ZairyoMei = "混和剤③", KeiryoKeta = 2, TanniKeta = 3, IsShiyo = true,
        };

        Assert.Null(FrmBin.GetKbnJogenError(koshin));
        Assert.Null(FrmBin.GetKbnJogenError(tsuika));
    }

    [Fact]
    public void 使われていないビンは削除できる()
    {
        Assert.Null(FrmBin.GetSakujoFukaRiyu(13));

        FrmBin.DeleteBin(13);

        Assert.False(FrmBin.IsSonzai(13));
    }
}

/// <summary>
/// 配合表単位量マスタの一括登録・削除の処理
/// </summary>
[Collection("DB")]
public sealed class FrmHaigoTanniTests : GamenTestBase
{
    [Fact]
    public void 使用中のビンだけを行にする()
    {
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO = 13");

        var dt = FrmHaigoTanni.GetTanniIchiran("A04163");

        Assert.Equal(12, dt.Rows.Count);
        // 配合表の順なので先頭はセメント（302）、次は混和材①（未登録）
        Assert.Equal(302m, DbAccess.ToDecimal(dt.Rows[0]["TANNI_RYO"]));
        Assert.Equal(DBNull.Value, dt.Rows[1]["TANNI_RYO"]);
    }

    [Fact]
    public void 一覧は配合表の順で区分の中はビン番号順()
    {
        var dt = FrmHaigoTanni.GetTanniIchiran("A04163");

        var binNo = dt.Rows.Cast<System.Data.DataRow>().Select(r => DbAccess.ToInt(r["BIN_NO"]) ?? 0).ToArray();
        // セメント 8 → 混和材 9、10 → 水 7 → 細骨材 4、5、6 → 粗骨材 1、2、3 → 混和剤 11、12、13
        Assert.Equal(new[] { 8, 9, 10, 7, 4, 5, 6, 1, 2, 3, 11, 12, 13 }, binNo);
    }

    [Fact]
    public void 一括登録で追加_更新_空欄の削除をする()
    {
        // ビン 8 セメント（更新）、9 混和材①（追加）、4 細骨材①（更新）、12 混和剤②（空欄で削除）
        FrmHaigoTanni.SaveTanni("A04163", new[]
        {
            new FrmHaigoTanni.TanniGyo { BinNo = 8, TanniRyo = 340m },
            new FrmHaigoTanni.TanniGyo { BinNo = 9, TanniRyo = 20m },
            new FrmHaigoTanni.TanniGyo { BinNo = 4, TanniRyo = 300m, KongoHiritsu = 40.5m },
            new FrmHaigoTanni.TanniGyo { BinNo = 12, TanniRyo = null },
        });

        var dt = FrmHaigoTanni.GetTanniIchiran("A04163");
        Assert.Equal(340m, DbAccess.ToDecimal(dt.Select("BIN_NO = 8")[0]["TANNI_RYO"]));
        Assert.Equal(20m, DbAccess.ToDecimal(dt.Select("BIN_NO = 9")[0]["TANNI_RYO"]));
        Assert.Equal(40.5m, DbAccess.ToDecimal(dt.Select("BIN_NO = 4")[0]["KONGO_HIRITSU"]));
        Assert.Equal(DBNull.Value, dt.Select("BIN_NO = 12")[0]["TANNI_RYO"]);
        // 一覧に渡していないビン（7: 水）は変わらない
        Assert.Equal(172m, DbAccess.ToDecimal(dt.Select("BIN_NO = 7")[0]["TANNI_RYO"]));
        Assert.Equal(9, FrmHaigoTanni.GetTorokuKensu("A04163"));
    }

    [Fact]
    public void 出荷実績がある配合の単位量は削除できない()
    {
        Assert.NotNull(FrmHaigoTanni.GetSakujoFukaRiyu("A04163"));
    }

    [Fact]
    public void 出荷実績がある配合で登録済みの単位量を空欄にして登録はできない()
    {
        // A04163 は出荷実績あり。ビン 12（混和剤②）は登録済み
        var gyoList = new[]
        {
            new FrmHaigoTanni.TanniGyo { BinNo = 8, TanniRyo = 302m },
            new FrmHaigoTanni.TanniGyo { BinNo = 12, TanniRyo = null },
        };

        string? riyu = FrmHaigoTanni.GetTorokuFukaRiyu("A04163", gyoList);

        Assert.NotNull(riyu);
        Assert.Contains(FrmHaigoTanni.GetSakujoFukaRiyu("A04163")!, riyu);
    }

    [Fact]
    public void 出荷実績がある配合でもすべて空欄にして登録はできない()
    {
        var gyoList = FrmHaigoTanni.GetTanniIchiran("A04163").Rows.Cast<System.Data.DataRow>()
            .Select(r => new FrmHaigoTanni.TanniGyo { BinNo = DbAccess.ToInt(r["BIN_NO"]) ?? 0, TanniRyo = null })
            .ToList();

        Assert.NotNull(FrmHaigoTanni.GetTorokuFukaRiyu("A04163", gyoList));
    }

    [Fact]
    public void 未登録の行の空欄や出荷実績がない配合の空欄は登録できる()
    {
        // ビン 13（混和剤③）は A04163 に未登録
        var mitoroku = new[] { new FrmHaigoTanni.TanniGyo { BinNo = 13, TanniRyo = null } };
        DbAccess.Execute("INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOSEKI_WARIMASHI) VALUES ('Z00001', 'テスト', 1.01)");
        FrmHaigoTanni.SaveTanni("Z00001", new[] { new FrmHaigoTanni.TanniGyo { BinNo = 1, TanniRyo = 300m } });
        var jissekiNashi = new[] { new FrmHaigoTanni.TanniGyo { BinNo = 1, TanniRyo = null } };

        Assert.Null(FrmHaigoTanni.GetTorokuFukaRiyu("A04163", mitoroku));
        Assert.Null(FrmHaigoTanni.GetTorokuFukaRiyu("Z00001", jissekiNashi));
    }

    [Fact]
    public void 出荷実績がない配合の単位量は削除できる()
    {
        DbAccess.Execute("INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOSEKI_WARIMASHI) VALUES ('Z00001', 'テスト', 1.01)");
        FrmHaigoTanni.SaveTanni("Z00001", new[] { new FrmHaigoTanni.TanniGyo { BinNo = 1, TanniRyo = 300m } });

        Assert.Null(FrmHaigoTanni.GetSakujoFukaRiyu("Z00001"));
        FrmHaigoTanni.DeleteTanni("Z00001");

        Assert.Equal(0, FrmHaigoTanni.GetTorokuKensu("Z00001"));
    }
}
