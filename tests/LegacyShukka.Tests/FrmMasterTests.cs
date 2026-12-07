using System.Windows.Forms;
using LegacyShukka.Common;
using LegacyShukka.Master;

namespace LegacyShukka.Tests;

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
        // ビン番号順（ビン 1 は粗骨材の砕石2005）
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
        // ビン 4（細骨材の陸砂）を新規のつもりで打つ
        var data = new FrmBin.BinData
        {
            BinNo = 4, ZairyoKbn = ZairyoKbn.SAIKOTSUZAI, ZairyoMei = "新規のつもり", KeiryoKeta = 2, TanniKeta = 2, IsShiyo = false,
        };

        Assert.Throws<InvalidOperationException>(() => FrmBin.SaveBin(data, true));

        var row = FrmBin.GetIchiran().Select("BIN_NO = 4")[0];
        Assert.Equal("陸砂", row["ZAIRYO_MEI"]);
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

    // ---- ビン記号・材料名（実際の材料名）・比率 ----

    /// <summary>ビンの値（材料名は仮の名前、ビン記号は X＋ビン番号）</summary>
    private static FrmBin.BinData Bin(int binNo, int kbn, decimal? hiritsu, bool isShiyo = true) => new()
    {
        BinNo = binNo, ZairyoKbn = kbn, ZairyoMei = "ビン" + binNo, KeiryoKeta = 0, TanniKeta = 1, IsShiyo = isShiyo,
        BinKigo = "X" + binNo, Hiritsu = hiritsu,
    };

    [Fact]
    public void 一覧にビン記号と実際の材料名と比率が付き使用材料名の列はない()
    {
        var dt = FrmBin.GetIchiran();

        Assert.Equal("G1", dt.Rows[0]["BIN_KIGO"]);
        Assert.Equal("砕石2005", dt.Rows[0]["ZAIRYO_MEI"]);
        Assert.Equal(55m, DbAccess.ToDecimal(dt.Rows[0]["HIRITSU"]));
        Assert.Equal(DBNull.Value, dt.Rows[2]["HIRITSU"]);
        Assert.False(dt.Columns.Contains("SHIYO_ZAIRYO_MEI"));
    }

    [Fact]
    public void ビン記号と材料名と比率を登録でき比率の空欄はNULLにする()
    {
        var ari = Bin(3, ZairyoKbn.SOKOTSUZAI, 10.5m);
        ari.BinKigo = "G3";
        ari.ZairyoMei = "砕石4005";
        var nashi = Bin(13, ZairyoKbn.KONWAZAI_EKI, null);
        nashi.BinKigo = "AE9";

        FrmBin.SaveBin(ari, false);
        FrmBin.SaveBin(nashi, false);

        var row3 = FrmBin.GetIchiran().Select("BIN_NO = 3")[0];
        var row13 = FrmBin.GetIchiran().Select("BIN_NO = 13")[0];
        Assert.Equal("G3", row3["BIN_KIGO"]);
        Assert.Equal("砕石4005", row3["ZAIRYO_MEI"]);
        Assert.Equal(10.5m, DbAccess.ToDecimal(row3["HIRITSU"]));
        Assert.Equal("AE9", row13["BIN_KIGO"]);
        Assert.Equal(DBNull.Value, row13["HIRITSU"]);
    }

    [Theory]
    [InlineData("G1", true)]
    [InlineData("AE12", true)]
    [InlineData("ABCDE", true)]
    [InlineData("ABCDEF", false)]
    [InlineData("", false)]
    [InlineData(" ", false)]
    [InlineData("Ｇ１", false)]
    [InlineData("G-1", false)]
    public void ビン記号は必須で半角英数字5文字まで(string text, bool kitai)
    {
        Assert.Equal(kitai, FrmBin.IsBinKigoOk(text));
    }

    [Fact]
    public void ビン記号はほかのビンと重ならない()
    {
        // G1 はビン 1。大文字・小文字の違いだけのものも同じとみなす
        Assert.True(FrmBin.IsBinKigoJufuku("G1", 2));
        Assert.True(FrmBin.IsBinKigoJufuku("g1", 2));
        Assert.False(FrmBin.IsBinKigoJufuku("G1", 1));
        Assert.False(FrmBin.IsBinKigoJufuku("G9", 2));
    }

    [Fact]
    public void 材料名は全角20文字まで()
    {
        Assert.True(NyuryokuCheck.IsKetaNai(new string('砂', 20), FrmBin.KETA_ZAIRYO_MEI));
        Assert.False(NyuryokuCheck.IsKetaNai(new string('砂', 21), FrmBin.KETA_ZAIRYO_MEI));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("0", false)]
    [InlineData("0.1", true)]
    [InlineData("55", true)]
    [InlineData("100", true)]
    [InlineData("100.0", true)]
    [InlineData("100.1", false)]
    [InlineData("45.25", false)]
    [InlineData("-1", false)]
    [InlineData("abc", false)]
    public void 比率は空欄か0より大きく100以下の小数1桁まで(string text, bool kitai)
    {
        Assert.Equal(kitai, FrmBin.IsHiritsuOk(text));
    }

    [Fact]
    public void 同じ材料区分の使用中のビンの比率の合計が100でなければ確認のメッセージを出す()
    {
        // 粗骨材は G1 55、G2 45。G2 を 40 にすると合計 95
        string? kakunin = FrmBin.GetHiritsuGokeiKakunin(Bin(2, ZairyoKbn.SOKOTSUZAI, 40m));
        // G1 を空欄にすると合計 45
        string? kuran = FrmBin.GetHiritsuGokeiKakunin(Bin(1, ZairyoKbn.SOKOTSUZAI, null));

        Assert.NotNull(kakunin);
        Assert.Contains("合計が100になっていません", kakunin);
        Assert.Contains("粗骨材", kakunin);
        Assert.Contains("95", kakunin);
        Assert.NotNull(kuran);
    }

    [Fact]
    public void 比率の合計が100のときや比率のない材料区分は確認しない()
    {
        DbAccess.Execute("UPDATE M_BIN SET HIRITSU = NULL WHERE BIN_NO = 2");

        Assert.Null(FrmBin.GetHiritsuGokeiKakunin(Bin(2, ZairyoKbn.SOKOTSUZAI, 45m)));
        Assert.Null(FrmBin.GetHiritsuGokeiKakunin(Bin(8, ZairyoKbn.CEMENT, null)));
        // 粗骨材の比率を全部空欄にする
        Assert.Null(FrmBin.GetHiritsuGokeiKakunin(Bin(1, ZairyoKbn.SOKOTSUZAI, null)));
    }

    [Fact]
    public void 使用を外したビンの比率は合計に入れない()
    {
        // G2（45）の使用を外すと、使用中の粗骨材は G1 55 だけになる
        Assert.NotNull(FrmBin.GetHiritsuGokeiKakunin(Bin(2, ZairyoKbn.SOKOTSUZAI, 45m, false)));
    }

    [Fact]
    public void 材料区分を変えると元の区分に残るビンの比率の合計も確かめる()
    {
        // G2（粗骨材 45）を比率空欄の細骨材に変える。細骨材は 40・35・25 で 100 のまま、粗骨材は G1 55 だけが残る
        string? kakunin = FrmBin.GetHiritsuGokeiKakunin(Bin(2, ZairyoKbn.SAIKOTSUZAI, null));

        Assert.NotNull(kakunin);
        Assert.Contains("粗骨材の比率の合計が100になっていません", kakunin);
        Assert.Contains("55", kakunin);
        Assert.DoesNotContain("細骨材の比率", kakunin);
    }

    [Fact]
    public void 材料区分を変えても元の区分に比率が残らなければ元の区分は確かめない()
    {
        // セメント（比率なし）のビン 8 を混和材に変える。元の区分にも先の区分にも比率はない
        Assert.Null(FrmBin.GetHiritsuGokeiKakunin(Bin(8, ZairyoKbn.KONWAZAI, null)));
    }
}

/// <summary>
/// 計量ビンマスタの画面（ビン記号・材料名・比率の入力欄）
/// </summary>
[Collection("DB")]
public sealed class FrmBinGamenTests : GamenTestBase
{
    [Fact]
    public void 一覧でビンを選ぶとビン記号と実際の材料名と比率が入力欄に出て使用材料名の欄はない()
    {
        string[] g1 = Array.Empty<string>();
        string[] g3 = Array.Empty<string>();
        bool isShiyoZairyoAri = true;
        bool isShiyoZairyoRetsuAri = true;
        StaHelper.Run(() =>
        {
            using var frm = new FrmBin();
            frm.ShokiHyoji();
            string[] Yomu() => new[] { "txtBinKigo", "txtZairyoMei", "txtHiritsu" }
                .Select(n => StaHelper.GetControl<TextBox>(frm, n).Text).ToArray();
            frm.SelectBin(1);
            g1 = Yomu();
            frm.SelectBin(3);
            g3 = Yomu();
            isShiyoZairyoAri = frm.Controls.Find("txtShiyoZairyoMei", true).Length > 0;
            isShiyoZairyoRetsuAri = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran").Columns.Contains("colShiyoZairyoMei");
        });

        Assert.Equal(new[] { "G1", "砕石2005", "55.0" }, g1);
        Assert.Equal(new[] { "G3", "砕石4005", "" }, g3);
        Assert.False(isShiyoZairyoAri);
        Assert.False(isShiyoZairyoRetsuAri);
    }
}
