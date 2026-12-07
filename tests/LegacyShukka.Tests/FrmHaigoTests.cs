using System.Data;
using System.Windows.Forms;
using LegacyShukka.Common;
using LegacyShukka.Master;
using Gyo = LegacyShukka.Master.FrmHaigo.TanniGyo;

namespace LegacyShukka.Tests;

/// <summary>
/// 配合情報の登録・削除の処理（配合と、その配合の単位量。前の版の配合表単位量マスタのテストもここに移した）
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

    /// <summary>配合の単位量の一覧（GetMeisai）を一覧の行の値にする（画面に出す値と同じ）</summary>
    private static List<Gyo> GetMeisaiGyo(string haigoNo)
    {
        return FrmHaigo.GetMeisai(haigoNo).Rows.Cast<DataRow>().Select(r => new Gyo
        {
            BinNo = DbAccess.ToInt(r["BIN_NO"]) ?? 0,
            ZairyoKbn = DbAccess.ToInt(r["ZAIRYO_KBN"]) ?? 0,
            Keta = DbAccess.ToInt(r["KEIRYO_KETA"]) ?? 0,
            Hiritsu = DbAccess.ToDecimal(r["HIRITSU"]),
            HaigoRyo = DbAccess.ToDecimal(r["HAIGO_RYO"]),
            TanniRyo = DbAccess.ToDecimal(r["TANNI_RYO"]),
            KongoHiritsu = DbAccess.ToDecimal(r["KONGO_HIRITSU"]),
        }).ToList();
    }

    private static DataRow MeisaiRow(string haigoNo, int binNo) => FrmHaigo.GetMeisai(haigoNo).Select("BIN_NO = " + binNo)[0];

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

        Assert.Equal(5, FrmHaigo.GetIchiran().Rows.Count);
        Assert.Equal("変更後", FrmHaigo.GetIchiran().Select("HAIGO_NO = 'A04163'")[0]["YOBIKATA"]);
    }

    [Fact]
    public void 新規で既存の配合番号を登録すると例外でその配合も単位量も置き換えない()
    {
        var data = NewData("A04163");
        data.Yobikata = "新規のつもり";
        var meisai = new[] { new Gyo { BinNo = 8, HaigoRyo = 999m, TanniRyo = 999m } };

        Assert.Throws<InvalidOperationException>(() => FrmHaigo.SaveHaigo(data, true, meisai));

        var row = FrmHaigo.GetIchiran().Select("HAIGO_NO = 'A04163'")[0];
        Assert.Equal("普通 21-15-20 N", row["YOBIKATA"]);
        Assert.Equal(1.015m, DbAccess.ToDecimal(row["YOSEKI_WARIMASHI"]));
        Assert.Equal(302m, DbAccess.ToDecimal(MeisaiRow("A04163", 8)["TANNI_RYO"]));
    }

    [Fact]
    public void 出荷実績で使われている配合は削除できない()
    {
        Assert.NotNull(FrmHaigo.GetSakujoFukaRiyu("A04163"));
    }

    [Fact]
    public void 新規の配合を単位量といっしょに登録し削除すると単位量もいっしょに消える()
    {
        FrmHaigo.SaveHaigo(NewData("Z00001"), true, new[] { new Gyo { BinNo = 8, HaigoRyo = 300m, TanniRyo = 300m } });
        Assert.Equal(1, FrmHaigo.GetTanniKensu("Z00001"));

        Assert.Null(FrmHaigo.GetSakujoFukaRiyu("Z00001"));
        FrmHaigo.DeleteHaigo("Z00001");

        Assert.False(FrmHaigo.IsSonzai("Z00001"));
        Assert.Equal(0, FrmHaigo.GetTanniKensu("Z00001"));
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

    // ---- 単位量の一覧（前の版の配合表単位量マスタから移したもの） ----

    [Fact]
    public void 単位量の一覧は使用中のビンだけを行にする()
    {
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO = 13");

        var dt = FrmHaigo.GetMeisai("A04163");

        Assert.Equal(12, dt.Rows.Count);
        // ビン番号順なので先頭は粗骨材①（入力 984、配合表単位量 541、比率 55）、次は粗骨材②（入力なし、443）
        Assert.Equal(984m, DbAccess.ToDecimal(dt.Rows[0]["HAIGO_RYO"]));
        Assert.Equal(541m, DbAccess.ToDecimal(dt.Rows[0]["TANNI_RYO"]));
        Assert.Equal(55m, DbAccess.ToDecimal(dt.Rows[0]["HIRITSU"]));
        Assert.Equal(DBNull.Value, dt.Rows[1]["HAIGO_RYO"]);
        Assert.Equal(443m, DbAccess.ToDecimal(dt.Rows[1]["TANNI_RYO"]));
    }

    [Fact]
    public void 単位量の一覧はビン番号順でビン記号と実際の材料名が付く()
    {
        var dt = FrmHaigo.GetMeisai("A04163");

        var binNo = dt.Rows.Cast<DataRow>().Select(r => DbAccess.ToInt(r["BIN_NO"]) ?? 0).ToArray();
        Assert.Equal(Enumerable.Range(1, 13).ToArray(), binNo);
        Assert.Equal("S1", dt.Rows[3]["BIN_KIGO"]);
        Assert.Equal("陸砂", dt.Rows[3]["ZAIRYO_MEI"]);
        Assert.False(dt.Columns.Contains("SHIYO_ZAIRYO_MEI"));
    }

    [Fact]
    public void 単位量の一覧をまとめて登録し追加_更新_空欄の削除をする()
    {
        // ビン 8 セメント（更新）、9 混和材①（追加）、4 細骨材①（更新）、12 混和剤②（両方空欄で削除）、
        // 3 粗骨材③（入力だけ。比率のない区分の比率空欄のビンは配合表単位量が空欄になる）
        FrmHaigo.SaveHaigo(NewData("A04163"), false, new[]
        {
            new Gyo { BinNo = 8, HaigoRyo = 340m, TanniRyo = 340m },
            new Gyo { BinNo = 9, HaigoRyo = 20m, TanniRyo = 20m },
            new Gyo { BinNo = 4, HaigoRyo = 843m, TanniRyo = 300m, KongoHiritsu = 40.5m },
            new Gyo { BinNo = 12 },
            new Gyo { BinNo = 3, HaigoRyo = 16m },
        });

        Assert.Equal(340m, DbAccess.ToDecimal(MeisaiRow("A04163", 8)["TANNI_RYO"]));
        Assert.Equal(20m, DbAccess.ToDecimal(MeisaiRow("A04163", 9)["TANNI_RYO"]));
        Assert.Equal(843m, DbAccess.ToDecimal(MeisaiRow("A04163", 4)["HAIGO_RYO"]));
        Assert.Equal(40.5m, DbAccess.ToDecimal(MeisaiRow("A04163", 4)["KONGO_HIRITSU"]));
        Assert.Equal(DBNull.Value, MeisaiRow("A04163", 12)["TANNI_RYO"]);
        Assert.Equal(16m, DbAccess.ToDecimal(MeisaiRow("A04163", 3)["HAIGO_RYO"]));
        Assert.Equal(DBNull.Value, MeisaiRow("A04163", 3)["TANNI_RYO"]);
        // 一覧に渡していないビン（7: 水）は変わらない
        Assert.Equal(172m, DbAccess.ToDecimal(MeisaiRow("A04163", 7)["TANNI_RYO"]));
        Assert.Equal(10, FrmHaigo.GetTanniKensu("A04163"));
    }

    [Fact]
    public void 出荷実績がある配合で登録済みの配合表単位量を空欄にして登録はできない()
    {
        // A04163 は出荷実績あり。ビン 12（混和剤②）は登録済み
        var meisai = new[] { new Gyo { BinNo = 8, HaigoRyo = 302m, TanniRyo = 302m }, new Gyo { BinNo = 12 } };

        string? riyu = FrmHaigo.GetTorokuFukaRiyu("A04163", meisai);

        Assert.NotNull(riyu);
        Assert.Contains("出荷実績", riyu);
    }

    [Fact]
    public void 出荷実績がある配合でもすべて空欄にして登録はできない()
    {
        var meisai = GetMeisaiGyo("A04163").Select(g => new Gyo { BinNo = g.BinNo }).ToList();

        Assert.NotNull(FrmHaigo.GetTorokuFukaRiyu("A04163", meisai));
    }

    [Fact]
    public void 未登録の行の空欄や出荷実績がない配合の空欄は登録できる()
    {
        // ビン 13（混和剤③）は A04163 に未登録
        var mitoroku = new[] { new Gyo { BinNo = 13 } };
        FrmHaigo.SaveHaigo(NewData("Z00001"), true, new[] { new Gyo { BinNo = 8, HaigoRyo = 300m, TanniRyo = 300m } });
        var jissekiNashi = new[] { new Gyo { BinNo = 8 } };

        Assert.Null(FrmHaigo.GetTorokuFukaRiyu("A04163", mitoroku));
        Assert.Null(FrmHaigo.GetTorokuFukaRiyu("Z00001", jissekiNashi));
    }

    [Fact]
    public void 出荷実績がない配合は単位量を全部空欄にして登録すると単位量の行が消える()
    {
        FrmHaigo.SaveHaigo(NewData("Z00001"), true, new[] { new Gyo { BinNo = 8, HaigoRyo = 300m, TanniRyo = 300m } });

        FrmHaigo.SaveHaigo(NewData("Z00001"), false, new[] { new Gyo { BinNo = 8 } });

        Assert.Equal(0, FrmHaigo.GetTanniKensu("Z00001"));
    }

    [Fact]
    public void 単位量の一覧を登録すると未使用にしたビンの行は消し使用中のビンの行は一覧のとおりにする()
    {
        // A04163 はビン 12（混和剤②）が登録済み。ビン 12 を未使用にしてから、一覧（使用中の 12 ビン）を登録し直す
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO = 12");
        long maeKensu = FrmHaigo.GetTanniKensu("A04163");
        var meisai = GetMeisaiGyo("A04163");

        FrmHaigo.SaveHaigo(NewData("A04163"), false, meisai);

        Assert.Equal(0, Count("SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE HAIGO_NO = 'A04163' AND BIN_NO = 12"));
        Assert.Equal(maeKensu - 1, FrmHaigo.GetTanniKensu("A04163"));
        Assert.Equal(302m, DbAccess.ToDecimal(MeisaiRow("A04163", 8)["TANNI_RYO"]));
    }

    [Fact]
    public void 配合だけ登録するときは未使用のビンの行も消さない()
    {
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO = 12");

        FrmHaigo.SaveHaigo(NewData("A04163"), false);

        Assert.Equal(1, Count("SELECT COUNT(*) FROM M_HAIGO_TANNI WHERE HAIGO_NO = 'A04163' AND BIN_NO = 12"));
    }

    // ---- 登録の前の「配合表単位量に反映」のチェック ----

    [Theory]
    [InlineData("A04163")]
    [InlineData("A05301")]
    [InlineData("B02418")]
    [InlineData("A02418")]
    [InlineData("A01808")]
    public void サンプルの配合は反映し直しても登録済みの値と同じなのでそのまま登録できる(string haigoNo)
    {
        Assert.Null(FrmHaigo.GetHaneiMachigaiRiyu(GetMeisaiGyo(haigoNo)));
    }

    [Fact]
    public void 単位量を変えて反映していなければ登録できない()
    {
        var meisai = GetMeisaiGyo("A04163");
        meisai.Single(g => g.BinNo == 1).HaigoRyo = 1000m;

        Assert.Equal(FrmHaigo.MSG_HANEI_MAE, FrmHaigo.GetHaneiMachigaiRiyu(meisai));
    }

    [Fact]
    public void 入力も結果も全部空欄なら単位量なしの配合として登録できる()
    {
        var meisai = GetMeisaiGyo("");

        Assert.Null(FrmHaigo.GetHaneiMachigaiRiyu(meisai));
    }

    [Fact]
    public void 比率の合計が100でない区分があれば登録の前のチェックで区分の名前を出す()
    {
        DbAccess.Execute("UPDATE M_BIN SET HIRITSU = 40 WHERE BIN_NO = 2");

        string? riyu = FrmHaigo.GetHaneiMachigaiRiyu(GetMeisaiGyo("A04163"));

        Assert.NotNull(riyu);
        Assert.Contains("粗骨材", riyu);
    }

    [Fact]
    public void 計量ビンマスタの比率を変えても登録済みの配合の単位量は変わらず登録の前に反映し直しが要る()
    {
        DbAccess.Execute("UPDATE M_BIN SET HIRITSU = 60 WHERE BIN_NO = 1");
        DbAccess.Execute("UPDATE M_BIN SET HIRITSU = 40 WHERE BIN_NO = 2");

        Assert.Equal(541m, DbAccess.ToDecimal(MeisaiRow("A04163", 1)["TANNI_RYO"]));
        Assert.Equal(55m, DbAccess.ToDecimal(MeisaiRow("A04163", 1)["KONGO_HIRITSU"]));
        Assert.Equal(443m, DbAccess.ToDecimal(MeisaiRow("A04163", 2)["TANNI_RYO"]));
        Assert.Equal(FrmHaigo.MSG_HANEI_MAE, FrmHaigo.GetHaneiMachigaiRiyu(GetMeisaiGyo("A04163")));
    }
}

/// <summary>
/// 配合情報の画面（単位量の一覧と「配合表単位量に反映」）
/// </summary>
[Collection("DB")]
public sealed class FrmHaigoGamenTests : GamenTestBase
{
    /// <summary>単位量の一覧の行（ビン番号で探す）</summary>
    private static DataGridViewRow Gyo(FrmHaigo frm, int binNo)
    {
        var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
        return dgv.Rows.Cast<DataGridViewRow>().Single(r => DbAccess.ToStr(r.Cells["colBinNo"].Value) == binNo.ToString());
    }

    private static string Cell(FrmHaigo frm, int binNo, string col) => DbAccess.ToStr(Gyo(frm, binNo).Cells[col].Value);

    [Fact]
    public void 配合を選ぶと使用中のビンがビン番号順に並び比率と単位量と配合表の列と配合表単位量が出る()
    {
        int gyoSu = 0;
        string[] binNo = Array.Empty<string>();
        string[] midashi = Array.Empty<string>();
        string[] g1 = Array.Empty<string>();
        string[] g2 = Array.Empty<string>();
        string[] retsuMei = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("A04163");
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
            gyoSu = dgv.Rows.Count;
            binNo = dgv.Rows.Cast<DataGridViewRow>().Select(r => DbAccess.ToStr(r.Cells["colBinNo"].Value)).ToArray();
            midashi = dgv.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex)
                .Select(c => c.HeaderText).ToArray();
            string[] cols = { "colBinKigo", "colZairyoMei", "colHiritsu", "colHaigoRyo", "colHaigoRetsuMei", "colTanniRyo" };
            g1 = cols.Select(c => Cell(frm, 1, c)).ToArray();
            g2 = cols.Select(c => Cell(frm, 2, c)).ToArray();
            retsuMei = Enumerable.Range(1, 13).Select(b => Cell(frm, b, "colHaigoRetsuMei")).ToArray();
        });

        Assert.Equal(13, gyoSu);
        Assert.Equal(Enumerable.Range(1, 13).Select(i => i.ToString()).ToArray(), binNo);
        Assert.Equal(new[] { "ビン番号", "記号", "材料名", "比率", "単位量", "配合表の列", "配合表単位量" }, midashi);
        Assert.Equal(new[] { "G1", "砕石2005", "55.0", "984", "粗骨材①", "541" }, g1);
        Assert.Equal(new[] { "G2", "砕石1505", "45.0", "", "粗骨材②", "443" }, g2);
        Assert.Equal(new[]
        {
            "粗骨材①", "粗骨材②", "粗骨材③", "細骨材①", "細骨材②", "細骨材③", "水", "セメント",
            "混和材①", "混和材②", "混和剤①", "混和剤②", "混和剤③",
        }, retsuMei);
    }

    [Fact]
    public void 未使用のビンがあっても配合表の列の名前は区分の中のビン番号順で決まり帳票と同じ()
    {
        // 粗骨材①（ビン 1）を未使用にすると一覧には出ないが、ビン 2 は粗骨材②のまま（帳票の列も粗骨材②）
        DbAccess.Execute("UPDATE M_BIN SET SHIYO_FLG = 0 WHERE BIN_NO = 1");
        string g2 = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            g2 = Cell(frm, 2, "colHaigoRetsuMei");
        });

        Assert.Equal("粗骨材②", g2);
    }

    [Fact]
    public void 新規の状態では容積割増が初期値で単位量の一覧は使用中のビンが空欄で並ぶ()
    {
        string warimashi = "";
        int gyoSu = 0;
        bool isKuran = false;
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            warimashi = StaHelper.GetControl<TextBox>(frm, "txtYosekiWarimashi").Text;
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
            gyoSu = dgv.Rows.Count;
            isKuran = dgv.Rows.Cast<DataGridViewRow>().All(r =>
                DbAccess.ToStr(r.Cells["colHaigoRyo"].Value) == "" && DbAccess.ToStr(r.Cells["colTanniRyo"].Value) == "");
        });

        Assert.Equal("1.015", warimashi);
        Assert.Equal(DbInit.YOSEKI_WARIMASHI_SHOKICHI, decimal.Parse(warimashi));
        Assert.Equal(13, gyoSu);
        Assert.True(isKuran);
    }

    [Fact]
    public void 反映するとビンの比率で分けた配合表単位量が出る()
    {
        string? error = "未実行";
        string[] tanni = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            Gyo(frm, 1).Cells["colHaigoRyo"].Value = "984";
            Gyo(frm, 4).Cells["colHaigoRyo"].Value = "843";
            Gyo(frm, 8).Cells["colHaigoRyo"].Value = "302";
            error = frm.HaneiMeisai();
            tanni = new[] { 1, 2, 3, 4, 5, 6, 8 }.Select(b => Cell(frm, b, "colTanniRyo")).ToArray();
        });

        Assert.Null(error);
        Assert.Equal(new[] { "541", "443", "", "337", "295", "211", "302" }, tanni);
    }

    [Fact]
    public void 反映はDBに書かず反映しないで単位量を変えると登録の前のチェックで止める()
    {
        string? maeRiyu = null;
        string? atoRiyu = "未実行";
        string g1 = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("A04163");
            Gyo(frm, 1).Cells["colHaigoRyo"].Value = "1000";
            maeRiyu = FrmHaigo.GetHaneiMachigaiRiyu(frm.GetMeisaiData());
            frm.HaneiMeisai();
            atoRiyu = FrmHaigo.GetHaneiMachigaiRiyu(frm.GetMeisaiData());
            g1 = Cell(frm, 1, "colTanniRyo");
        });

        Assert.Equal(FrmHaigo.MSG_HANEI_MAE, maeRiyu);
        Assert.Null(atoRiyu);
        // 合計 1000 を 55・45 で分ける
        Assert.Equal("550", g1);
        Assert.Equal(541m, DbAccess.ToDecimal(FrmHaigo.GetMeisai("A04163").Select("BIN_NO = 1")[0]["TANNI_RYO"]));
    }

    /// <summary>単位量の一覧の入力した単位量を全部空欄にする</summary>
    private static void ClearHaigoRyo(FrmHaigo frm)
    {
        var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
        foreach (DataGridViewRow r in dgv.Rows)
        {
            r.Cells["colHaigoRyo"].Value = "";
        }
    }

    /// <summary>単位量の一覧の配合表単位量が全部空欄か</summary>
    private static bool IsTanniRyoKuran(FrmHaigo frm)
    {
        var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
        return dgv.Rows.Cast<DataGridViewRow>().All(r => DbAccess.ToStr(r.Cells["colTanniRyo"].Value) == "");
    }

    [Fact]
    public void 単位量が全部空欄で反映してもエラーにせず配合表単位量を全部空欄にする()
    {
        string? error = "未実行";
        bool isKuran = false;
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            error = frm.HaneiMeisai();
            isKuran = IsTanniRyoKuran(frm);
        });

        Assert.Null(error);
        Assert.True(isKuran);
    }

    [Fact]
    public void 出荷実績がない配合は単位量を全部空欄にして反映し登録すると単位量なしの配合に戻せる()
    {
        string? haneiError = "未実行";
        string? riyu = "未実行";
        bool isKuran = false;
        long maeKensu = 0;
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            // 単位量ありの配合を新しく登録する
            StaHelper.GetControl<TextBox>(frm, "txtHaigoNo").Text = "Z00001";
            StaHelper.GetControl<TextBox>(frm, "txtYobikata").Text = "普通 18-8-20 N";
            Gyo(frm, 1).Cells["colHaigoRyo"].Value = "984";
            Gyo(frm, 8).Cells["colHaigoRyo"].Value = "302";
            frm.HaneiMeisai();
            frm.TorokuJikko();
            maeKensu = FrmHaigo.GetTanniKensu("Z00001");

            // 全部空欄にして反映し、登録する
            ClearHaigoRyo(frm);
            haneiError = frm.HaneiMeisai();
            isKuran = IsTanniRyoKuran(frm);
            riyu = frm.GetTorokuMeisaiRiyu();
            if (riyu == null)
            {
                frm.TorokuJikko();
            }
        });

        Assert.Equal(3, maeKensu);
        Assert.Null(haneiError);
        Assert.True(isKuran);
        Assert.Null(riyu);
        Assert.Equal(0, FrmHaigo.GetTanniKensu("Z00001"));
        Assert.True(FrmHaigo.IsSonzai("Z00001"));
    }

    [Fact]
    public void 出荷実績がある配合は単位量を全部空欄にして反映できても登録の前のチェックで止める()
    {
        string? haneiError = "未実行";
        string? riyu = null;
        long maeKensu = FrmHaigo.GetTanniKensu("A04163");
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("A04163");
            ClearHaigoRyo(frm);
            haneiError = frm.HaneiMeisai();
            riyu = frm.GetTorokuMeisaiRiyu();
        });

        Assert.Null(haneiError);
        Assert.NotNull(riyu);
        Assert.Contains("出荷実績", riyu);
        Assert.Equal(maeKensu, FrmHaigo.GetTanniKensu("A04163"));
    }

    [Fact]
    public void 比率の合計が100でない区分に入力して反映するとエラーで一覧は変えない()
    {
        DbAccess.Execute("UPDATE M_BIN SET HIRITSU = 40 WHERE BIN_NO = 2");
        string? error = null;
        string g1 = "x";
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            Gyo(frm, 1).Cells["colHaigoRyo"].Value = "300";
            error = frm.HaneiMeisai();
            g1 = Cell(frm, 1, "colTanniRyo");
        });

        Assert.NotNull(error);
        Assert.Contains("粗骨材", error);
        Assert.Equal("", g1);
    }

    [Fact]
    public void 単位量はビンの桁を減らしても保存値の桁で表示し何も変えずに登録しても値が変わらない()
    {
        DbAccess.Execute("UPDATE M_BIN SET KEIRYO_KETA = 0 WHERE BIN_NO = 11");
        string tanni = "";
        string? error = "未実行";
        string? riyu = "未実行";
        decimal? hozon = null;
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("A04163");
            int idx = Gyo(frm, 11).Index;
            tanni = Cell(frm, 11, "colHaigoRyo");
            error = frm.GetGyoError(idx, out _);
            var meisai = frm.GetMeisaiData();
            hozon = meisai.Single(g => g.BinNo == 11).HaigoRyo;
            riyu = FrmHaigo.GetHaneiMachigaiRiyu(meisai);
        });

        Assert.Equal("3.02", tanni);
        Assert.Null(error);
        Assert.Equal(3.020m, hozon);
        Assert.Null(riyu);
    }

    [Fact]
    public void 単位量で新しく打った値はビンの桁を超えるとエラー()
    {
        DbAccess.Execute("UPDATE M_BIN SET KEIRYO_KETA = 0 WHERE BIN_NO = 11");
        string? error = null;
        string? haneiError = null;
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("A04163");
            var row = Gyo(frm, 11);
            row.Cells["colHaigoRyo"].Value = "3.03";
            error = frm.GetGyoError(row.Index, out _);
            haneiError = frm.HaneiMeisai();
        });

        Assert.NotNull(error);
        Assert.Equal(error, haneiError);
    }
}

/// <summary>
/// 前の版の DB から移した配合を、配合情報の画面で登録し直す
/// （前の版は計量ビンマスタに比率がなく、骨材の混合比率は配合ごとに KONGO_HIRITSU に控えてある）
/// </summary>
[Collection("DB")]
public sealed class FrmHaigoIkoTests : IDisposable
{
    private readonly string _dir;
    private readonly string _oldPath;

    public FrmHaigoIkoTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaHaigoIkoTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _oldPath = DbAccess.DbPath;
        DbAccess.DbPath = Path.Combine(_dir, "shukka.db");
        MakeMaeNoBanDb();
    }

    public void Dispose()
    {
        DbAccess.DbPath = _oldPath;
        try
        {
            Directory.Delete(_dir, true);
        }
        catch (IOException)
        {
            // 一時フォルダの削除に失敗してもテストの結果には関係しない
        }
    }

    /// <summary>
    /// 前の版の M_BIN（比率がない）と M_HAIGO_TANNI（入力した単位量がない）を作り、起動時の移行をする。
    /// 配合 X001: 細骨材① 420（混合比率 50）、細骨材② 410（50）、セメント 300
    /// </summary>
    private static void MakeMaeNoBanDb()
    {
        DbAccess.Execute(
            "CREATE TABLE M_BIN (BIN_NO INTEGER NOT NULL PRIMARY KEY, ZAIRYO_KBN INTEGER NOT NULL, ZAIRYO_MEI TEXT NOT NULL, " +
            "KEIRYO_KETA INTEGER NOT NULL DEFAULT 0, TANNI_KETA INTEGER NOT NULL DEFAULT 1, SHIYO_FLG INTEGER NOT NULL DEFAULT 1)");
        var bins = new (int No, int Kbn, string Mei)[]
        {
            (4, ZairyoKbn.SAIKOTSUZAI, "細骨材①"), (5, ZairyoKbn.SAIKOTSUZAI, "細骨材②"), (8, ZairyoKbn.CEMENT, "セメント"),
        };
        foreach (var (no, kbn, mei) in bins)
        {
            DbAccess.Execute("INSERT INTO M_BIN (BIN_NO, ZAIRYO_KBN, ZAIRYO_MEI) VALUES (@NO, @KBN, @MEI)",
                DbAccess.P("@NO", no), DbAccess.P("@KBN", kbn), DbAccess.P("@MEI", mei));
        }
        DbAccess.Execute(
            "CREATE TABLE M_HAIGO_TANNI (HAIGO_NO TEXT NOT NULL, BIN_NO INTEGER NOT NULL, TANNI_RYO REAL, KONGO_HIRITSU REAL, " +
            "PRIMARY KEY (HAIGO_NO, BIN_NO))");
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 4, 420, 50)");
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 5, 410, 50)");
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 8, 300, NULL)");

        DbInit.Init();
        DbAccess.Execute("INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOSEKI_WARIMASHI, BIKO) VALUES ('X001', '普通 21-8-20 N', 1.0, '')");
    }

    /// <summary>X001 の単位量（ビン番号順に「ビン 配合表単位量 混合比率」）</summary>
    private static string[] GetTanni()
    {
        return DbAccess.Query("SELECT BIN_NO, TANNI_RYO, KONGO_HIRITSU FROM M_HAIGO_TANNI WHERE HAIGO_NO = 'X001' ORDER BY BIN_NO")
            .Rows.Cast<DataRow>()
            .Select(r => DbAccess.ToStr(r["BIN_NO"]) + " " + DbAccess.ToDecimal(r["TANNI_RYO"]) + " " + DbAccess.ToDecimal(r["KONGO_HIRITSU"]))
            .ToArray();
    }

    private static readonly string[] MAE_NO_TANNI = { "4 420 50", "5 410 50", "8 300 " };

    [Fact]
    public void 移した配合の備考だけを直して登録すると骨材の混合比率と配合表単位量は変わらない()
    {
        Assert.Equal(MAE_NO_TANNI, GetTanni());
        string? riyu = "未実行";
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("X001");
            StaHelper.GetControl<TextBox>(frm, "txtBiko").Text = "備考を直した";
            riyu = frm.GetTorokuMeisaiRiyu();
            if (riyu == null)
            {
                frm.TorokuJikko();
            }
        });

        Assert.Null(riyu);
        Assert.Equal("備考を直した", DbAccess.Scalar("SELECT BIKO FROM M_HAIGO WHERE HAIGO_NO = 'X001'"));
        Assert.Equal(MAE_NO_TANNI, GetTanni());
    }

    [Fact]
    public void 移した配合で反映しても骨材の混合比率と配合表単位量は変わらずそのまま登録できる()
    {
        string? haneiError = "未実行";
        string? riyu = "未実行";
        string[] tanni = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("X001");
            haneiError = frm.HaneiMeisai();
            tanni = frm.GetMeisaiData().Select(g => g.BinNo + " " + g.TanniRyo + " " + g.KongoHiritsu).ToArray();
            riyu = frm.GetTorokuMeisaiRiyu();
            if (riyu == null)
            {
                frm.TorokuJikko();
            }
        });

        Assert.Null(haneiError);
        Assert.Equal(MAE_NO_TANNI, tanni);
        Assert.Null(riyu);
        Assert.Equal(MAE_NO_TANNI, GetTanni());
    }
}
