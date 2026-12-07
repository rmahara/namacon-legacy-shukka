using System.Windows.Forms;
using LegacyShukka.Master;

namespace LegacyShukka.Tests;

/// <summary>
/// 契約マスタの登録・削除の処理
/// </summary>
[Collection("DB")]
public sealed class FrmKeiyakuTests : GamenTestBase
{
    private static FrmKeiyaku.KeiyakuData NewData(string cd) => new()
    {
        KeiyakuCd = cd,
        SekoshaMei = "テスト建設",
        GenbaMei = "テスト現場",
        GenbaJusho = "架空県テスト市1-1",
        Tel = "000-000-0000",
        Biko = "",
    };

    [Fact]
    public void キーがなければ追加する()
    {
        FrmKeiyaku.SaveKeiyaku(NewData("K900"), true);

        Assert.True(FrmKeiyaku.IsSonzai("K900"));
        Assert.Equal(7, FrmKeiyaku.GetIchiran().Rows.Count);
    }

    [Fact]
    public void キーがあれば更新する()
    {
        var data = NewData("K001");
        data.GenbaMei = "名前を変えた現場";

        FrmKeiyaku.SaveKeiyaku(data, false);

        var dt = FrmKeiyaku.GetIchiran();
        Assert.Equal(6, dt.Rows.Count);
        Assert.Equal("名前を変えた現場", dt.Select("KEIYAKU_CD = 'K001'")[0]["GENBA_MEI"]);
    }

    [Fact]
    public void 新規で既存の契約コードを登録すると例外でその契約を置き換えない()
    {
        var data = NewData("K001");
        data.GenbaMei = "新規のつもりの現場";

        Assert.Throws<InvalidOperationException>(() => FrmKeiyaku.SaveKeiyaku(data, true));

        Assert.Equal("架空中央倉庫新築工事", FrmKeiyaku.GetIchiran().Select("KEIYAKU_CD = 'K001'")[0]["GENBA_MEI"]);
    }

    [Fact]
    public void 出荷実績で使われている契約は削除できない()
    {
        Assert.NotNull(FrmKeiyaku.GetSakujoFukaRiyu("K001"));
    }

    [Fact]
    public void 使われていない契約は削除できる()
    {
        FrmKeiyaku.SaveKeiyaku(NewData("K900"), true);

        Assert.Null(FrmKeiyaku.GetSakujoFukaRiyu("K900"));
        FrmKeiyaku.DeleteKeiyaku("K900");
        Assert.False(FrmKeiyaku.IsSonzai("K900"));
    }

    [Fact]
    public void 予定だけで使われている契約も削除できない()
    {
        FrmKeiyaku.SaveKeiyaku(NewData("K900"), true);
        Common.DbAccess.Execute(
            "INSERT INTO T_YOTEI (SHUKKA_BI, SHUKKA_NO, EDABAN, KEIYAKU_CD, HAIGO_NO, YOTEI_SURYO) VALUES ('2026-12-10', 1, 1, 'K900', 'A04163', 1)");

        Assert.NotNull(FrmKeiyaku.GetSakujoFukaRiyu("K900"));
    }

    [Fact]
    public void 画面の一覧にDBの件数が表示される()
    {
        int rowCount = -1;
        StaHelper.Run(() =>
        {
            using var frm = new FrmKeiyaku();
            frm.ShowIchiran("K002");
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran");
            rowCount = dgv.Rows.Count;
        });

        Assert.Equal(6, rowCount);
    }
}
