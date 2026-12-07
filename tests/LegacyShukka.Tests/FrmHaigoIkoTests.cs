using System.Data;
using System.Windows.Forms;
using LegacyShukka.Common;
using LegacyShukka.Master;

namespace LegacyShukka.Tests;

/// <summary>
/// 前の版の DB から移した配合を、配合情報の画面で登録し直す
/// （前の版も混合比率は配合ごとに KONGO_HIRITSU に控えてある。いまはそれが配合で入力する比率になる）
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
    /// 配合 X001: 細骨材① 420（混合比率 50）、細骨材② 410（50）、セメント 300（比率はテストで変えられる）
    /// </summary>
    private static void MakeMaeNoBanDb(string hiritsu4 = "50", string hiritsu5 = "50")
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
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 4, 420, " + hiritsu4 + ")");
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 5, 410, " + hiritsu5 + ")");
        DbAccess.Execute("INSERT INTO M_HAIGO_TANNI (HAIGO_NO, BIN_NO, TANNI_RYO, KONGO_HIRITSU) VALUES ('X001', 8, 300, NULL)");

        DbInit.Init();
        DbAccess.Execute("INSERT INTO M_HAIGO (HAIGO_NO, YOBIKATA, YOSEKI_WARIMASHI, BIKO) VALUES ('X001', '普通 21-8-20 N', 1.0, '')");
    }

    /// <summary>
    /// X001 の単位量（ビン番号順に「ビン 配合表単位量 混合比率」）。
    /// 数値は TEXT で桁ごと控えるので、画面から登録すると比率は表示の桁（50.0）で入る。値として比べるため末尾の 0 は落とす
    /// </summary>
    private static string[] GetTanni()
    {
        return DbAccess.Query("SELECT BIN_NO, TANNI_RYO, KONGO_HIRITSU FROM M_HAIGO_TANNI WHERE HAIGO_NO = 'X001' ORDER BY BIN_NO")
            .Rows.Cast<DataRow>()
            .Select(r => DbAccess.ToStr(r["BIN_NO"]) + " " + Atai(r["TANNI_RYO"]) + " " + Atai(r["KONGO_HIRITSU"]))
            .ToArray();
    }

    private static string Atai(object value)
    {
        return DbAccess.ToDecimal(value)?.ToString("0.##########", System.Globalization.CultureInfo.InvariantCulture) ?? "";
    }

    private static readonly string[] MAE_NO_TANNI = { "4 420 50", "5 410 50", "8 300 " };

    [Fact]
    public void 移した配合の備考だけを直して登録すると混合比率と配合表単位量は変わらない()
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
    public void 前の版で比率0を控えた配合は起動時に比率を空欄にし備考だけを直して登録できる()
    {
        // 最初の版は比率 0 を登録できた。いまの入力チェック（0 より大きい）では登録し直せなくなるので、起動時に空欄にする
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(DbAccess.DbPath);
        MakeMaeNoBanDb("0", "100");
        Assert.Equal(new[] { "4 420 ", "5 410 100", "8 300 " }, GetTanni());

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
        Assert.Equal(new[] { "4 420 ", "5 410 100", "8 300 " }, GetTanni());
    }

    [Fact]
    public void 移した配合で1行だけ直して反映すると配合表単位量が変わる行を確認で知らせる()
    {
        string? kakunin = "未実行";
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("X001");
            TanniGyo(frm, 8).Cells["colHaigoRyo"].Value = "305";
            kakunin = frm.GetHaneiKakuninMsg();
        });

        Assert.Equal("配合表単位量が変わる行があります（細骨材① 420→415、細骨材② 410→415）。反映しますか？", kakunin);
    }

    [Fact]
    public void 新規の配合は配合表単位量が空欄なので反映の確認を出さない()
    {
        string? kakunin = "未実行";
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            TanniGyo(frm, 4).Cells["colHaigoRyo"].Value = "800";
            TanniGyo(frm, 4).Cells["colHiritsu"].Value = "50";
            TanniGyo(frm, 5).Cells["colHiritsu"].Value = "50";
            TanniGyo(frm, 8).Cells["colHaigoRyo"].Value = "300";
            kakunin = frm.GetHaneiKakuninMsg();
        });

        Assert.Null(kakunin);
    }

    [Fact]
    public void 反映でビンを読めなければ例外にして配合表単位量の一覧は変えない()
    {
        Exception? reigai = null;
        string[] tanni = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("X001");
            TanniGyo(frm, 8).Cells["colHaigoRyo"].Value = "305";
            DbAccess.Execute("ALTER TABLE M_BIN RENAME TO M_BIN_YOMENAI");
            reigai = Record.Exception(() => frm.HaneiMeisai());
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
            tanni = dgv.Rows.Cast<DataGridViewRow>().Select(r => DbAccess.ToStr(r.Cells["colTanniRyo"].Value)).ToArray();
        });

        Assert.NotNull(reigai);
        Assert.Equal(new[] { "420", "410", "300" }, tanni);
    }

    private static DataGridViewRow TanniGyo(FrmHaigo frm, int binNo)
    {
        var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
        return dgv.Rows.Cast<DataGridViewRow>().Single(r => DbAccess.ToStr(r.Cells["colBinNo"].Value) == binNo.ToString());
    }

    [Fact]
    public void 移した配合の比率は配合の比率の列に出る()
    {
        string[] hiritsu = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("X001");
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
            hiritsu = dgv.Rows.Cast<DataGridViewRow>().Select(r => DbAccess.ToStr(r.Cells["colHiritsu"].Value)).ToArray();
        });

        Assert.Equal(new[] { "50.0", "50.0", "" }, hiritsu);
    }

    [Fact]
    public void 移した配合で反映すると控えてある比率で分け直して登録できる()
    {
        // 入力した単位量は移行で配合表単位量を写したもの（420、410）。比率 50・50 で合計 830 を分け直す
        string? haneiError = "未実行";
        string? riyu = "未実行";
        string[] tanni = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigo();
            frm.ShokiHyoji();
            frm.SelectHaigo("X001");
            haneiError = frm.HaneiMeisai();
            // 比率は画面の表示（50.0）から読むので、DB の値（50）と同じ書き方にそろえて比べる
            tanni = frm.GetMeisaiData().Select(g => g.BinNo + " " + g.TanniRyo + " " + g.Hiritsu?.ToString("0.#")).ToArray();
            riyu = frm.GetTorokuMeisaiRiyu();
            if (riyu == null)
            {
                frm.TorokuJikko();
            }
        });

        string[] kitai = { "4 415 50", "5 415 50", "8 300 " };
        Assert.Null(haneiError);
        Assert.Equal(kitai, tanni);
        Assert.Null(riyu);
        Assert.Equal(kitai, GetTanni());
    }
}
