using System.Windows.Forms;
using LegacyShukka.Common;
using LegacyShukka.Master;
using LegacyShukka.Report;
using LegacyShukka.Shukka;

namespace LegacyShukka.Tests;

/// <summary>
/// 画面を STA スレッドで作り、開いたときの表示（ShokiHyoji）を一時 DB に対して動かす。
/// SQL が通ること、一覧・コンボボックスに件数どおり出ることを確かめる
/// </summary>
[Collection("DB")]
public sealed class GamenHyojiTests : GamenTestBase
{
    [Fact]
    public void 契約マスタの一覧()
    {
        Assert.Equal(3, IchiranGyoSu<FrmKeiyaku>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 配合情報の一覧()
    {
        Assert.Equal(3, IchiranGyoSu<FrmHaigo>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 計量ビンマスタの一覧()
    {
        Assert.Equal(13, IchiranGyoSu<FrmBin>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 出荷予定の一覧()
    {
        Assert.Equal(4, IchiranGyoSu<FrmYotei>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 出荷実績の一覧()
    {
        // 開いたときは実績がある最新の日（2026-12-02）の伝票だけ
        Assert.Equal(2, IchiranGyoSu<FrmJisseki>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 出荷実績は開くと実績がある最新の日の伝票が発時刻順に並び新規入力の状態()
    {
        DateTime hi = default;
        string[] no = Array.Empty<string>();
        int sentakuSu = -1;
        string shukkaNo = "x";
        bool isReadOnly = true;
        string shukkaBi = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            hi = StaHelper.GetControl<DateTimePicker>(frm, "dtpShukkaBi").Value.Date;
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran");
            no = IchiranRetsu(dgv, "colShukkaNo");
            sentakuSu = dgv.SelectedRows.Count;
            var txt = StaHelper.GetControl<TextBox>(frm, "txtShukkaNo");
            shukkaNo = txt.Text;
            isReadOnly = txt.ReadOnly;
            shukkaBi = StaHelper.GetControl<TextBox>(frm, "txtShukkaBi").Text;
        });

        Assert.Equal(new DateTime(2026, 12, 2), hi);
        Assert.Equal(new[] { "902-01", "903-01" }, no);
        Assert.Equal(0, sentakuSu);
        Assert.Equal("", shukkaNo);
        Assert.False(isReadOnly);
        Assert.Equal("2026-12-02", shukkaBi);
    }

    [Fact]
    public void 出荷実績は出荷日を変えるとその日の一覧を出し直す()
    {
        string[] no = Array.Empty<string>();
        string[] jikoku = Array.Empty<string>();
        string[] sekosha = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            StaHelper.GetControl<DateTimePicker>(frm, "dtpShukkaBi").Value = new DateTime(2026, 12, 1);
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran");
            no = IchiranRetsu(dgv, "colShukkaNo");
            jikoku = IchiranRetsu(dgv, "colHatsuJikoku");
            sekosha = IchiranRetsu(dgv, "colSekoshaMei");
        });

        Assert.Equal(new[] { "901-02", "901-03" }, no);
        Assert.Equal(new[] { "08:20", "08:42" }, jikoku);
        Assert.Equal(new[] { "架空開発株式会社", "架空開発株式会社" }, sekosha);
    }

    [Fact]
    public void 出荷実績は一覧の行を選ぶと入力欄にその伝票を出す()
    {
        string shukkaNo = "";
        bool isReadOnly = false;
        string shaBan = "";
        string jikoku = "";
        string keiyaku = "";
        int sentaku = -1;
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            frm.SelectShukka("903-01");
            var txt = StaHelper.GetControl<TextBox>(frm, "txtShukkaNo");
            shukkaNo = txt.Text;
            isReadOnly = txt.ReadOnly;
            shaBan = StaHelper.GetControl<TextBox>(frm, "txtShaBan").Text;
            jikoku = StaHelper.GetControl<TextBox>(frm, "txtHatsuJikoku").Text;
            keiyaku = DbAccess.ToStr(StaHelper.GetControl<ComboBox>(frm, "cboKeiyaku").SelectedValue);
            sentaku = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran").SelectedRows[0].Index;
        });

        Assert.Equal("903-01", shukkaNo);
        Assert.True(isReadOnly);
        Assert.Equal("208", shaBan);
        Assert.Equal("10:05", jikoku);
        Assert.Equal("K003", keiyaku);
        Assert.Equal(1, sentaku);
    }

    [Fact]
    public void 出荷実績の新規は選んでいる出荷日で入力を始める()
    {
        string shukkaNo = "x";
        bool isReadOnly = true;
        string shukkaBi = "";
        string shaBan = "x";
        int sentakuSu = -1;
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectShukka("901-02");
            frm.ShowShinki();
            var txt = StaHelper.GetControl<TextBox>(frm, "txtShukkaNo");
            shukkaNo = txt.Text;
            isReadOnly = txt.ReadOnly;
            shukkaBi = StaHelper.GetControl<TextBox>(frm, "txtShukkaBi").Text;
            shaBan = StaHelper.GetControl<TextBox>(frm, "txtShaBan").Text;
            sentakuSu = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran").SelectedRows.Count;
        });

        Assert.Equal("", shukkaNo);
        Assert.False(isReadOnly);
        Assert.Equal("2026-12-01", shukkaBi);
        Assert.Equal("", shaBan);
        Assert.Equal(0, sentakuSu);
    }

    [Fact]
    public void 出荷実績は新規の状態か一覧の伝票を表示している状態かを持つ()
    {
        bool kaishi = false;
        bool sentaku = true;
        bool shinki = false;
        bool hizukeHenko = false;
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            kaishi = frm.IsShinki;
            frm.SelectShukka("903-01");
            sentaku = frm.IsShinki;
            frm.ShowShinki();
            shinki = frm.IsShinki;
            frm.SelectShukka("903-01");
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            hizukeHenko = frm.IsShinki;
        });

        // 開いたとき・「新規」・日付を変えたときは新規、一覧の伝票を選ぶと更新
        Assert.True(kaishi);
        Assert.False(sentaku);
        Assert.True(shinki);
        Assert.True(hizukeHenko);
    }

    [Fact]
    public void 配合表単位量は配合を選ぶと使用中のビンが並ぶ()
    {
        int gyoSu = IchiranGyoSu<FrmHaigoTanni>(frm =>
        {
            frm.ShokiHyoji();
            frm.ShowTanni("A04163");
        }, "dgvTanni");

        Assert.Equal(13, gyoSu);
    }

    [Fact]
    public void 動荷重は開くと最新の出荷日に製造したバッチが計量時刻順に並び最初のバッチが出る()
    {
        DateTime hi = default;
        string[] batch = Array.Empty<string>();
        string[] shukka = Array.Empty<string>();
        string[] jikoku = Array.Empty<string>();
        int meisaiSu = -1;
        string batchNo = "";
        string shukkaNo = "";
        bool isShukkaSentaku = true;
        string keiryoJikoku = "";
        string neriRyo = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            hi = StaHelper.GetControl<DateTimePicker>(frm, "dtpShukkaBi").Value.Date;
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvBatch");
            batch = IchiranRetsu(dgv, "colBatchBatchNo");
            shukka = IchiranRetsu(dgv, "colBatchShukkaNo");
            jikoku = IchiranRetsu(dgv, "colBatchKeiryoJikoku");
            meisaiSu = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai").Rows.Count;
            batchNo = StaHelper.GetControl<TextBox>(frm, "txtBatchNo").Text;
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo");
            shukkaNo = DbAccess.ToStr(cbo.SelectedValue);
            isShukkaSentaku = cbo.Enabled;
            keiryoJikoku = StaHelper.GetControl<TextBox>(frm, "txtKeiryoJikoku").Text;
            neriRyo = StaHelper.GetControl<TextBox>(frm, "txtNeriRyo").Text;
        });

        Assert.Equal(new DateTime(2026, 12, 2), hi);
        Assert.Equal(new[] { "1", "2", "3" }, batch);
        Assert.Equal(new[] { "902-01", "902-01", "903-01" }, shukka);
        Assert.Equal(new[] { "09:01", "09:05", "09:58" }, jikoku);
        Assert.Equal(13, meisaiSu);
        Assert.Equal("1", batchNo);
        Assert.Equal("902-01", shukkaNo);
        // 登録済みのバッチの伝票は変えられない（新規のときだけ選ぶ）
        Assert.False(isShukkaSentaku);
        Assert.Equal("09:01", keiryoJikoku);
        Assert.Equal("1.50", neriRyo);
    }

    [Fact]
    public void 動荷重は出荷日を変えるとその日のバッチを出し直す()
    {
        string[] batch = Array.Empty<string>();
        string batchNo = "";
        string shukkaNo = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            StaHelper.GetControl<DateTimePicker>(frm, "dtpShukkaBi").Value = new DateTime(2026, 12, 1);
            batch = IchiranRetsu(StaHelper.GetControl<DataGridView>(frm, "dgvBatch"), "colBatchBatchNo");
            batchNo = StaHelper.GetControl<TextBox>(frm, "txtBatchNo").Text;
            shukkaNo = DbAccess.ToStr(StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo").SelectedValue);
        });

        Assert.Equal(new[] { "1", "2", "3", "4" }, batch);
        Assert.Equal("1", batchNo);
        Assert.Equal("901-02", shukkaNo);
    }

    [Fact]
    public void 動荷重は一覧のバッチを選ぶとそのバッチのビンごとの値と計量時刻と練量が出る()
    {
        string batchNo = "";
        bool isReadOnly = false;
        string shukkaNo = "";
        string keiryoJikoku = "";
        string cement = "";
        string sai1 = "";
        int sentaku = -1;
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectBatch("901-03", 3);
            var txt = StaHelper.GetControl<TextBox>(frm, "txtBatchNo");
            batchNo = txt.Text;
            isReadOnly = txt.ReadOnly;
            shukkaNo = DbAccess.ToStr(StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo").SelectedValue);
            keiryoJikoku = StaHelper.GetControl<TextBox>(frm, "txtKeiryoJikoku").Text;
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            cement = DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "8")].Cells["colKeiryoChi"].Value);
            sai1 = DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "4")].Cells["colHyomensuiRitsu"].Value);
            sentaku = StaHelper.GetControl<DataGridView>(frm, "dgvBatch").SelectedRows[0].Index;
        });

        Assert.Equal("3", batchNo);
        Assert.True(isReadOnly);
        Assert.Equal("901-03", shukkaNo);
        Assert.Equal("08:33", keiryoJikoku);
        // 901-03 バッチ 3 のセメントの計量値 614、細骨材①の表面水率 2.5
        Assert.Equal("614", cement);
        Assert.Equal("2.5", sai1);
        Assert.Equal(2, sentaku);
    }

    [Fact]
    public void 動荷重の新規バッチはその日の最大の次の番号で伝票を選べて空欄が並ぶ()
    {
        string batchNo = "";
        bool isReadOnly = true;
        bool isShukkaSentaku = false;
        string shukkaNo = "";
        int shukkaSu = -1;
        string keiryoJikoku = "x";
        string neriRyo = "x";
        string settei = "x";
        int sentakuSu = -1;
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectBatch("901-03", 4);
            frm.ShowShinkiBatch();
            var txt = StaHelper.GetControl<TextBox>(frm, "txtBatchNo");
            batchNo = txt.Text;
            isReadOnly = txt.ReadOnly;
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo");
            isShukkaSentaku = cbo.Enabled;
            shukkaNo = DbAccess.ToStr(cbo.SelectedValue);
            shukkaSu = cbo.Items.Count;
            keiryoJikoku = StaHelper.GetControl<TextBox>(frm, "txtKeiryoJikoku").Text;
            neriRyo = StaHelper.GetControl<TextBox>(frm, "txtNeriRyo").Text;
            settei = DbAccess.ToStr(StaHelper.GetControl<DataGridView>(frm, "dgvMeisai").Rows[0].Cells["colSetteiChi"].Value);
            sentakuSu = StaHelper.GetControl<DataGridView>(frm, "dgvBatch").SelectedRows.Count;
        });

        // 2026-12-01 は 901-02 が 1、2、901-03 が 3、4 を使っている
        Assert.Equal("5", batchNo);
        Assert.False(isReadOnly);
        Assert.True(isShukkaSentaku);
        // 選んでいたバッチの伝票を初めから選んでおく。選べるのはその日の伝票
        Assert.Equal("901-03", shukkaNo);
        Assert.Equal(2, shukkaSu);
        Assert.Equal("", keiryoJikoku);
        Assert.Equal("", neriRyo);
        Assert.Equal("", settei);
        Assert.Equal(0, sentakuSu);
    }

    [Fact]
    public void 動荷重でバッチを読む途中でDBの例外が出ても新規の入力の状態を変えない()
    {
        Exception? error = null;
        bool isShinki = false;
        string batchNo = "";
        bool isReadOnly = true;
        bool isShukkaSentaku = false;
        string shukkaNo = "";
        string settei = "";
        int sentakuSu = -1;
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectBatch("901-03", 4);
            // 新規のバッチ（番号 5、伝票 901-03）を入力している途中
            frm.ShowShinkiBatch();
            var meisai = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            meisai.Rows[0].Cells["colSetteiChi"].Value = "123";
            // 動荷重を読めなくしてから、一覧のバッチを選ぶ
            DbAccess.Execute("DROP TABLE T_DOKAJU");
            error = Record.Exception(() => frm.SelectBatch("901-02", 1));
            isShinki = frm.IsShinki;
            var txt = StaHelper.GetControl<TextBox>(frm, "txtBatchNo");
            batchNo = txt.Text;
            isReadOnly = txt.ReadOnly;
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo");
            isShukkaSentaku = cbo.Enabled;
            shukkaNo = DbAccess.ToStr(cbo.SelectedValue);
            settei = DbAccess.ToStr(meisai.Rows[0].Cells["colSetteiChi"].Value);
            sentakuSu = StaHelper.GetControl<DataGridView>(frm, "dgvBatch").SelectedRows.Count;
        });

        Assert.NotNull(error);
        // 画面は新規の入力の状態のまま（登録すると選んだバッチを入力途中の値で置き換える、という食い違いを作らない）
        Assert.True(isShinki);
        Assert.Equal("5", batchNo);
        Assert.False(isReadOnly);
        Assert.True(isShukkaSentaku);
        Assert.Equal("901-03", shukkaNo);
        Assert.Equal("123", settei);
        Assert.Equal(0, sentakuSu);
    }

    [Fact]
    public void 動荷重はバッチのない日でも新規は1番から()
    {
        FrmJisseki.SaveJisseki(new FrmJisseki.JissekiData
        {
            ShukkaNo = "904-01", ShukkaBi = "2026-12-04", YoteiNo = 4, KeiyakuCd = "K001", HaigoNo = "A04163",
            ShaBan = "777", SeizoRyo = 3.75m, RuikeiDaisu = 1, HatsuJikoku = "08:10",
        }, true);
        int batchSu = -1;
        string batchNo = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 4));
            batchSu = StaHelper.GetControl<DataGridView>(frm, "dgvBatch").Rows.Count;
            frm.ShowShinkiBatch();
            batchNo = StaHelper.GetControl<TextBox>(frm, "txtBatchNo").Text;
        });

        Assert.Equal(0, batchSu);
        Assert.Equal("1", batchNo);
    }

    [Fact]
    public void 動荷重の数値はビンの計量値の桁で表示する()
    {
        string cement = "";
        string konwazai = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectBatch("901-02", 1);
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            // セメントはビン 8、混和剤①はビン 11
            cement = Common.DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "8")].Cells["colSetteiChi"].Value);
            konwazai = Common.DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "11")].Cells["colSetteiChi"].Value);
        });

        Assert.Equal("615", cement);
        Assert.Equal("6.150", konwazai);
    }

    [Fact]
    public void 動荷重はビンの桁を減らしても保存値の桁で表示し何も変えずに登録しても値が変わらない()
    {
        // 混和剤①（ビン 11）の計量値の小数桁を 3 → 0 にする
        DbAccess.Execute("UPDATE M_BIN SET KEIRYO_KETA = 0 WHERE BIN_NO = 11");
        string settei = "";
        string keiryo = "";
        string cement = "";
        string? error = "未実行";
        decimal? hozon = null;
        FrmDokaju.BatchData? batchData = null;
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectBatch("901-02", 1);
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            int idx = GyoIndex(dgv, "11");
            settei = DbAccess.ToStr(dgv.Rows[idx].Cells["colSetteiChi"].Value);
            keiryo = DbAccess.ToStr(dgv.Rows[idx].Cells["colKeiryoChi"].Value);
            cement = DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "8")].Cells["colSetteiChi"].Value);
            error = frm.GetGyoError(idx, out _, out _);
            hozon = frm.GetMeisaiData().Single(g => g.BinNo == 11).SetteiChi;
            batchData = frm.GetBatchData();
        });

        // ビンの桁（0）と保存値の実際の小数桁（6.15 → 2、6.1 → 1）の大きい方で表示する
        Assert.Equal("6.15", settei);
        Assert.Equal("6.1", keiryo);
        // 小数のない値はビンの桁（0）のまま
        Assert.Equal("615", cement);
        Assert.Null(error);
        Assert.Equal(6.150m, hozon);
        // バッチ単位の値（計量時刻・練量）も表示したまま登録すれば変わらない
        Assert.NotNull(batchData);
        Assert.Equal("901-02", batchData!.ShukkaNo);
        Assert.Equal(1, batchData.BatchNo);
        Assert.Equal("08:12", batchData.KeiryoJikoku);
        Assert.Equal(2.00m, batchData.NeriRyo);
    }

    [Fact]
    public void 動荷重で新しく打った値はビンの桁を超えるとエラー()
    {
        DbAccess.Execute("UPDATE M_BIN SET KEIRYO_KETA = 0 WHERE BIN_NO = 11");
        string? error = null;
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectBatch("901-02", 1);
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            int idx = GyoIndex(dgv, "11");
            dgv.Rows[idx].Cells["colSetteiChi"].Value = "6.16";
            error = frm.GetGyoError(idx, out _, out _);
        });

        Assert.NotNull(error);
    }

    [Fact]
    public void 配合表単位量はビンの桁を減らしても保存値の桁で表示し何も変えずに登録しても値が変わらない()
    {
        DbAccess.Execute("UPDATE M_BIN SET KEIRYO_KETA = 0 WHERE BIN_NO = 11");
        string tanni = "";
        string? error = "未実行";
        decimal? hozon = null;
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigoTanni();
            frm.ShokiHyoji();
            frm.ShowTanni("A04163");
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
            int idx = GyoIndex(dgv, "11");
            tanni = DbAccess.ToStr(dgv.Rows[idx].Cells["colTanniRyo"].Value);
            error = frm.GetGyoError(idx, out _);
            hozon = frm.GetMeisai().Single(g => g.BinNo == 11).TanniRyo;
        });

        Assert.Equal("3.02", tanni);
        Assert.Null(error);
        Assert.Equal(3.020m, hozon);
    }

    [Fact]
    public void 配合表単位量で新しく打った値はビンの桁を超えるとエラー()
    {
        DbAccess.Execute("UPDATE M_BIN SET KEIRYO_KETA = 0 WHERE BIN_NO = 11");
        string? error = null;
        StaHelper.Run(() =>
        {
            using var frm = new FrmHaigoTanni();
            frm.ShokiHyoji();
            frm.ShowTanni("A04163");
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvTanni");
            int idx = GyoIndex(dgv, "11");
            dgv.Rows[idx].Cells["colTanniRyo"].Value = "3.03";
            error = frm.GetGyoError(idx, out _);
        });

        Assert.NotNull(error);
    }

    [Fact]
    public void 出力条件は出荷日に1753年より前の日付があっても初期表示できる()
    {
        DbAccess.Execute("UPDATE T_JISSEKI SET SHUKKA_BI = '0206-12-01' WHERE SHUKKA_NO = '903-01'");
        IReadOnlyList<string> errors = new[] { "未実行" };
        DateTime from = default;
        DateTime to = default;
        DateTime minDate = default;
        string kijun = "";
        string gosaKeta = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmTanniryoJoken();
            errors = frm.ShokiHyoji();
            var dtpFrom = StaHelper.GetControl<DateTimePicker>(frm, "dtpShukkaBiFrom");
            from = dtpFrom.Value.Date;
            minDate = dtpFrom.MinDate.Date;
            to = StaHelper.GetControl<DateTimePicker>(frm, "dtpShukkaBiTo").Value.Date;
            kijun = StaHelper.GetControl<TextBox>(frm, "txtKijun1").Text;
            gosaKeta = StaHelper.GetControl<TextBox>(frm, "txtGosaKeta").Text;
        });

        Assert.Empty(errors);
        // 選べる最小の日付に収める
        Assert.Equal(minDate, from);
        Assert.Equal(GetJissekiMaxBi(), to);
        Assert.Equal("1", kijun);
        Assert.Equal("0", gosaKeta);
    }

    [Fact]
    public void 出力条件は出荷日の初期表示に失敗しても合否判定基準と差の桁を表示する()
    {
        // 出荷実績を読めない状態にする
        DbAccess.Execute("DROP TABLE T_JISSEKI");
        IReadOnlyList<string> errors = Array.Empty<string>();
        string kijun = "";
        string gosaKeta = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmTanniryoJoken();
            errors = frm.ShokiHyoji();
            kijun = StaHelper.GetControl<TextBox>(frm, "txtKijun4").Text;
            gosaKeta = StaHelper.GetControl<TextBox>(frm, "txtGosaKeta").Text;
        });

        Assert.Single(errors);
        Assert.Equal("3", kijun);
        Assert.Equal("0", gosaKeta);
    }

    /// <summary>出荷実績の出荷日の最大（サンプルデータ）</summary>
    private static DateTime GetJissekiMaxBi()
    {
        string s = DbAccess.ToStr(DbAccess.Scalar("SELECT MAX(SHUKKA_BI) FROM T_JISSEKI"));
        return DateTime.ParseExact(s, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>一覧の列の表示文字列を上の行から順に返す（書式を付けた値）</summary>
    private static string[] IchiranRetsu(DataGridView dgv, string colName)
    {
        return dgv.Rows.Cast<DataGridViewRow>().Select(r => DbAccess.ToStr(r.Cells[colName].FormattedValue)).ToArray();
    }

    /// <summary>一覧（ビンごとの行）でビン番号の行の位置を返す</summary>
    private static int GyoIndex(DataGridView dgv, string binNo)
    {
        foreach (DataGridViewRow row in dgv.Rows)
        {
            if (DbAccess.ToStr(row.Cells["colBinNo"].Value) == binNo)
            {
                return row.Index;
            }
        }
        throw new InvalidOperationException("ビン " + binNo + " の行がありません。");
    }

    /// <summary>
    /// 画面を作って処理を動かし、一覧（gridName）の行数を返す
    /// </summary>
    private static int IchiranGyoSu<T>(Action<T> action, string gridName) where T : Form, new()
    {
        int rowCount = -1;
        StaHelper.Run(() =>
        {
            using var frm = new T();
            action(frm);
            rowCount = StaHelper.GetControl<DataGridView>(frm, gridName).Rows.Count;
        });
        return rowCount;
    }
}
