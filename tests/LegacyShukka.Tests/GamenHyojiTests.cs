using System.Windows.Forms;
using LegacyShukka.Common;
using LegacyShukka.Master;
using LegacyShukka.Report;
using LegacyShukka.Shukka;
using static LegacyShukka.Tests.TestData;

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
        Assert.Equal(6, IchiranGyoSu<FrmKeiyaku>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 配合情報の一覧()
    {
        Assert.Equal(5, IchiranGyoSu<FrmHaigo>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 計量ビンマスタの一覧()
    {
        Assert.Equal(13, IchiranGyoSu<FrmBin>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 出荷予定の一覧()
    {
        // 開いたときは日付のプルダウンで選んだ1日（今日の予定があれば今日、なければ一番新しい日）の予定だけ。サンプルは1日3件
        Assert.Equal(3, IchiranGyoSu<FrmYotei>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 出荷予定は開くと日付のプルダウンに予定がある日が並び初めの日の予定を出す()
    {
        string[] hizuke = Array.Empty<string>();
        string sentaku = "";
        string[] ichiranBi = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmYotei();
            frm.ShokiHyoji();
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cboHyojiBi");
            hizuke = cbo.Items.Cast<System.Data.DataRowView>().Select(r => DbAccess.ToStr(r["SHUKKA_BI"])).ToArray();
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
            ichiranBi = IchiranRetsu(StaHelper.GetControl<DataGridView>(frm, "dgvIchiran"), "colShukkaBi");
        });

        Assert.Equal(new[] { "2026-12-07", "2026-12-04", "2026-12-03", "2026-12-02", "2026-12-01" }, hizuke);
        Assert.Equal(FrmYotei.GetShokiHyojiBi(hizuke, DateTime.Today), sentaku);
        Assert.All(ichiranBi, hi => Assert.Equal(sentaku, hi));
    }

    [Fact]
    public void 出荷予定は日付を選ぶとその日の予定だけを出し新規の出荷日をその日にする()
    {
        string[] no = Array.Empty<string>();
        string[] ichiranBi = Array.Empty<string>();
        string shukkaBi = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmYotei();
            frm.ShokiHyoji();
            frm.SelectHyojiBi("2026-12-01");
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran");
            no = IchiranRetsu(dgv, "colShukkaNo");
            ichiranBi = IchiranRetsu(dgv, "colShukkaBi");
            shukkaBi = StaHelper.GetControl<TextBox>(frm, "txtShukkaBi").Text;
        });

        Assert.Equal(new[] { "001-01", "001-02", "002-01" }, no);
        Assert.All(ichiranBi, hi => Assert.Equal("2026-12-01", hi));
        Assert.Equal("2026-12-01", shukkaBi);
    }

    [Fact]
    public void 出荷予定を新しい日に登録すると日付のプルダウンにその日が入って選ばれる()
    {
        string sentaku = "";
        int hizukeSu = -1;
        string[] no = Array.Empty<string>();
        string shukkaNo = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmYotei();
            frm.ShokiHyoji();
            // 登録ボタンと同じ処理（登録 → 登録した予定を選ぶ）
            YoteiKey key = FrmYotei.SaveYotei(new FrmYotei.YoteiData
            {
                ShukkaBi = "2026-12-10", KeiyakuCd = "K002", HaigoNo = "A05301", YoteiSuryo = 5m, KaishiJikoku = "08:00",
            });
            frm.SelectYotei(key);
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cboHyojiBi");
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
            hizukeSu = cbo.Items.Count;
            no = IchiranRetsu(StaHelper.GetControl<DataGridView>(frm, "dgvIchiran"), "colShukkaNo");
            shukkaNo = StaHelper.GetControl<TextBox>(frm, "txtShukkaNo").Text;
        });

        Assert.Equal("2026-12-10", sentaku);
        Assert.Equal(6, hizukeSu);
        Assert.Equal(new[] { "001-01" }, no);
        Assert.Equal("001-01", shukkaNo);
    }

    [Fact]
    public void 出荷予定を削除してその日の予定がなくなると日付のプルダウンから外れ初めの日に戻る()
    {
        string[] hizuke = Array.Empty<string>();
        string sentaku = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmYotei();
            frm.ShokiHyoji();
            YoteiKey key = FrmYotei.SaveYotei(new FrmYotei.YoteiData
            {
                ShukkaBi = "2026-12-10", KeiyakuCd = "K002", HaigoNo = "A05301", YoteiSuryo = 5m, KaishiJikoku = "08:00",
            });
            frm.SelectYotei(key);
            // 削除ボタンと同じ処理（削除 → 一覧を出し直す）
            FrmYotei.DeleteYotei(key);
            frm.ShowSakujoGo();
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cboHyojiBi");
            hizuke = cbo.Items.Cast<System.Data.DataRowView>().Select(r => DbAccess.ToStr(r["SHUKKA_BI"])).ToArray();
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
        });

        Assert.DoesNotContain("2026-12-10", hizuke);
        Assert.Equal(FrmYotei.GetShokiHyojiBi(hizuke, DateTime.Today), sentaku);
    }

    [Fact]
    public void 出荷実績の一覧()
    {
        // 開いたときは実績がある最新の日（2026-12-07）の伝票だけ
        Assert.Equal(7, IchiranGyoSu<FrmJisseki>(frm => frm.ShokiHyoji(), "dgvIchiran"));
    }

    [Fact]
    public void 出荷実績は開くと実績がある最新の日の伝票が発時刻順に並び新規入力の状態()
    {
        DateTime hi = default;
        string[] no = Array.Empty<string>();
        string[] yotei = Array.Empty<string>();
        string[] tojitsu = Array.Empty<string>();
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
            yotei = IchiranRetsu(dgv, "colYoteiBangou");
            tojitsu = IchiranRetsu(dgv, "colTojitsuRuikeiDaisu");
            sentakuSu = dgv.SelectedRows.Count;
            shukkaNo = StaHelper.GetControl<TextBox>(frm, "txtShukkaNo").Text;
            // 新規のときは予定を選べる（伝票No は予定から自動で決まる）
            isReadOnly = !StaHelper.GetControl<ComboBox>(frm, "cboShukkaNoEdaban").Enabled;
            shukkaBi = StaHelper.GetControl<TextBox>(frm, "txtShukkaBi").Text;
        });

        Assert.Equal(new DateTime(2026, 12, 7), hi);
        // 伝票No は（日、出荷No、枝番）ごとの累計台数の数字。出荷No-枝番は別の列に出す
        Assert.Equal(new[] { "1", "1", "2", "2", "1", "3", "2" }, no);
        Assert.Equal(new[] { "001-01", "002-01", "001-01", "002-01", "003-01", "002-01", "003-01" }, yotei);
        // 当日伝票累計台数はその日の通し番号
        Assert.Equal(new[] { "1", "2", "3", "4", "5", "6", "7" }, tojitsu);
        Assert.Equal(0, sentakuSu);
        Assert.Equal("", shukkaNo);
        Assert.False(isReadOnly);
        Assert.Equal("2026-12-07", shukkaBi);
    }

    [Fact]
    public void 出荷実績は出荷日を変えるとその日の一覧を出し直す()
    {
        string[] no = Array.Empty<string>();
        string[] yotei = Array.Empty<string>();
        string[] jikoku = Array.Empty<string>();
        string[] sekosha = Array.Empty<string>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            StaHelper.GetControl<DateTimePicker>(frm, "dtpShukkaBi").Value = new DateTime(2026, 12, 1);
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran");
            no = IchiranRetsu(dgv, "colShukkaNo");
            yotei = IchiranRetsu(dgv, "colYoteiBangou");
            jikoku = IchiranRetsu(dgv, "colHatsuJikoku");
            sekosha = IchiranRetsu(dgv, "colSekoshaMei");
        });

        Assert.Equal(new[] { "1", "2", "1", "2", "1", "3", "2" }, no);
        Assert.Equal(new[] { "001-01", "001-01", "001-02", "001-02", "002-01", "001-02", "002-01" }, yotei);
        Assert.Equal(new[] { "08:20", "08:42", "09:00", "09:30", "09:45", "10:00", "10:15" }, jikoku);
        // 001-01 と 001-02 は同じ契約（K001）の配合違い
        Assert.Equal(new[] { "架空開発株式会社", "架空開発株式会社", "架空開発株式会社", "架空開発株式会社", "見本ハウス株式会社", "架空開発株式会社", "見本ハウス株式会社" }, sekosha);
    }

    [Fact]
    public void 出荷実績は一覧の行を選ぶと入力欄にその伝票を出す()
    {
        string shukkaNo = "";
        string yotei = "";
        string tojitsu = "";
        bool isReadOnly = false;
        string shaBan = "";
        string jikoku = "";
        string keiyaku = "";
        int sentaku = -1;
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 2));
            StaHelper.ClickIchiranGyoData(frm, "DENPYO_KEY", "003-01-01");
            shukkaNo = StaHelper.GetControl<TextBox>(frm, "txtShukkaNo").Text;
            yotei = DbAccess.ToStr(StaHelper.GetControl<ComboBox>(frm, "cboShukkaNoEdaban").SelectedValue);
            tojitsu = StaHelper.GetControl<TextBox>(frm, "txtTojitsuRuikeiDaisu").Text;
            // 登録済みの伝票は予定を変えられない
            isReadOnly = !StaHelper.GetControl<ComboBox>(frm, "cboShukkaNoEdaban").Enabled;
            shaBan = StaHelper.GetControl<TextBox>(frm, "txtShaBan").Text;
            jikoku = StaHelper.GetControl<TextBox>(frm, "txtHatsuJikoku").Text;
            keiyaku = DbAccess.ToStr(StaHelper.GetControl<ComboBox>(frm, "cboKeiyaku").SelectedValue);
            sentaku = StaHelper.GetControl<DataGridView>(frm, "dgvIchiran").SelectedRows[0].Index;
        });

        // 伝票No は数字、出荷No-枝番は予定の欄に出す。当日伝票累計台数は 12/02 の6台目
        Assert.Equal("1", shukkaNo);
        Assert.Equal("003-01", yotei);
        Assert.Equal("6", tojitsu);
        Assert.True(isReadOnly);
        Assert.Equal("208", shaBan);
        Assert.Equal("10:05", jikoku);
        Assert.Equal("K003", keiyaku);
        // 12/02 の伝票（001-01-01、001-01-02、002-01-01、001-01-03、002-01-02、003-01-01、003-01-02）の6番目
        Assert.Equal(5, sentaku);
    }

    [Fact]
    public void 出荷実績の新規で予定を選ぶと振る予定の伝票Noと当日伝票累計台数を出す()
    {
        string shukkaNo = "";
        string tojitsu = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 2));
            GamenUtil.SelectCombo(StaHelper.GetControl<ComboBox>(frm, "cboShukkaNoEdaban"), "001-01");
            frm.ChangeYotei();
            shukkaNo = StaHelper.GetControl<TextBox>(frm, "txtShukkaNo").Text;
            tojitsu = StaHelper.GetControl<TextBox>(frm, "txtTojitsuRuikeiDaisu").Text;
        });

        // 12/02 の 001-01 は 3 台目まで、その日の伝票は 7 件
        Assert.Equal("4", shukkaNo);
        Assert.Equal("8", tojitsu);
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
            StaHelper.ClickIchiranGyoData(frm, "DENPYO_KEY", "001-01-01");
            frm.ShowShinki();
            shukkaNo = StaHelper.GetControl<TextBox>(frm, "txtShukkaNo").Text;
            isReadOnly = !StaHelper.GetControl<ComboBox>(frm, "cboShukkaNoEdaban").Enabled;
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
            StaHelper.ClickIchiranGyoData(frm, "DENPYO_KEY", "002-01-01");
            sentaku = frm.IsShinki;
            frm.ShowShinki();
            shinki = frm.IsShinki;
            StaHelper.ClickIchiranGyoData(frm, "DENPYO_KEY", "002-01-01");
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
    public void 動荷重は開くと最新の出荷日に製造したバッチが計量時刻順に並び最初のバッチが出る()
    {
        DateTime hi = default;
        string[] ruikei = Array.Empty<string>();
        string[] batch = Array.Empty<string>();
        string[] shukka = Array.Empty<string>();
        string[] yotei = Array.Empty<string>();
        string[] jikoku = Array.Empty<string>();
        int meisaiSu = -1;
        string batchNo = "";
        string ruikeiBatchNo = "";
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
            ruikei = IchiranRetsu(dgv, "colBatchRuikeiBatchNo");
            batch = IchiranRetsu(dgv, "colBatchBatchNo");
            shukka = IchiranRetsu(dgv, "colBatchShukkaNo");
            yotei = IchiranRetsu(dgv, "colBatchYoteiBangou");
            jikoku = IchiranRetsu(dgv, "colBatchKeiryoJikoku");
            meisaiSu = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai").Rows.Count;
            batchNo = StaHelper.GetControl<TextBox>(frm, "txtBatchNo").Text;
            ruikeiBatchNo = StaHelper.GetControl<TextBox>(frm, "txtRuikeiBatchNo").Text;
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo");
            shukkaNo = DbAccess.ToStr(cbo.SelectedValue);
            isShukkaSentaku = cbo.Enabled;
            keiryoJikoku = StaHelper.GetControl<TextBox>(frm, "txtKeiryoJikoku").Text;
            neriRyo = StaHelper.GetControl<TextBox>(frm, "txtNeriRyo").Text;
        });

        Assert.Equal(new DateTime(2026, 12, 7), hi);
        // 当日累計バッチ数は伝票をまたいで 1〜13、バッチ数は伝票ごとに 1 から
        Assert.Equal(Enumerable.Range(1, 13).Select(n => n.ToString()).ToArray(), ruikei);
        Assert.Equal(new[] { "1", "2", "1", "2", "1", "2", "1", "2", "1", "2", "1", "1", "2" }, batch);
        // 伝票No は数字、出荷No-枝番は別の列
        Assert.Equal(new[] { "1", "1", "1", "1", "2", "2" }, shukka.Take(6).ToArray());
        Assert.Equal(new[] { "001-01", "001-01", "002-01", "002-01", "001-01", "001-01" }, yotei.Take(6).ToArray());
        Assert.Equal(new[] { "08:21", "08:25", "08:51", "08:55" }, jikoku.Take(4).ToArray());
        Assert.Equal(13, meisaiSu);
        Assert.Equal("1", batchNo);
        Assert.Equal("1", ruikeiBatchNo);
        Assert.Equal("001-01-01", shukkaNo);
        // 登録済みのバッチの伝票は変えられない（新規のときだけ選ぶ）
        Assert.False(isShukkaSentaku);
        Assert.Equal("08:21", keiryoJikoku);
        Assert.Equal("1.50", neriRyo);
    }

    [Fact]
    public void 動荷重は出荷日を変えるとその日のバッチを出し直す()
    {
        string[] ruikei = Array.Empty<string>();
        string batchNo = "";
        string shukkaNo = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            StaHelper.GetControl<DateTimePicker>(frm, "dtpShukkaBi").Value = new DateTime(2026, 12, 1);
            ruikei = IchiranRetsu(StaHelper.GetControl<DataGridView>(frm, "dgvBatch"), "colBatchRuikeiBatchNo");
            batchNo = StaHelper.GetControl<TextBox>(frm, "txtBatchNo").Text;
            shukkaNo = DbAccess.ToStr(StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo").SelectedValue);
        });

        Assert.Equal(Enumerable.Range(1, 13).Select(n => n.ToString()).ToArray(), ruikei);
        Assert.Equal("1", batchNo);
        Assert.Equal("001-01-01", shukkaNo);
    }

    [Fact]
    public void 動荷重は一覧のバッチを選ぶとそのバッチのビンごとの値と計量時刻と練量が出る()
    {
        string batchNo = "";
        bool isReadOnly = false;
        string ruikeiBatchNo = "";
        bool isRuikeiReadOnly = true;
        string shukkaNo = "";
        string keiryoJikoku = "";
        string cement = "";
        string sai1 = "";
        string kigo = "";
        int sentaku = -1;
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectBatch(Dk("2026-12-01", "001-01-02"), 1);
            var txt = StaHelper.GetControl<TextBox>(frm, "txtBatchNo");
            batchNo = txt.Text;
            isReadOnly = txt.ReadOnly;
            var txtRuikei = StaHelper.GetControl<TextBox>(frm, "txtRuikeiBatchNo");
            ruikeiBatchNo = txtRuikei.Text;
            isRuikeiReadOnly = txtRuikei.ReadOnly;
            shukkaNo = DbAccess.ToStr(StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo").SelectedValue);
            keiryoJikoku = StaHelper.GetControl<TextBox>(frm, "txtKeiryoJikoku").Text;
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            cement = DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "8")].Cells["colKeiryoChi"].Value);
            sai1 = DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "4")].Cells["colHyomensuiRitsu"].Value);
            kigo = DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "4")].Cells["colBinKigo"].Value);
            sentaku = StaHelper.GetControl<DataGridView>(frm, "dgvBatch").SelectedRows[0].Index;
        });

        // 001-01-02 のバッチ数 1 は当日累計バッチ数 3。バッチ数は変えられず、当日累計バッチ数は直せる
        Assert.Equal("1", batchNo);
        Assert.True(isReadOnly);
        Assert.Equal("3", ruikeiBatchNo);
        Assert.False(isRuikeiReadOnly);
        Assert.Equal("001-01-02", shukkaNo);
        Assert.Equal("08:33", keiryoJikoku);
        // 001-01-02 バッチ 1 のセメントの計量値 612、細骨材①（ビン記号 S1）の表面水率 2.5
        Assert.Equal("612", cement);
        Assert.Equal("2.5", sai1);
        Assert.Equal("S1", kigo);
        Assert.Equal(2, sentaku);
    }

    [Fact]
    public void 動荷重の新規バッチは当日累計がその日の最大の次でバッチ数が伝票の最大の次になり空欄が並ぶ()
    {
        string batchNo = "";
        bool isReadOnly = true;
        string ruikeiBatchNo = "";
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
            frm.SelectBatch(Dk("2026-12-01", "001-01-02"), 2);
            frm.ShowShinkiBatch();
            var txt = StaHelper.GetControl<TextBox>(frm, "txtBatchNo");
            batchNo = txt.Text;
            isReadOnly = txt.ReadOnly;
            ruikeiBatchNo = StaHelper.GetControl<TextBox>(frm, "txtRuikeiBatchNo").Text;
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo");
            isShukkaSentaku = cbo.Enabled;
            shukkaNo = DbAccess.ToStr(cbo.SelectedValue);
            shukkaSu = cbo.Items.Count;
            keiryoJikoku = StaHelper.GetControl<TextBox>(frm, "txtKeiryoJikoku").Text;
            neriRyo = StaHelper.GetControl<TextBox>(frm, "txtNeriRyo").Text;
            settei = DbAccess.ToStr(StaHelper.GetControl<DataGridView>(frm, "dgvMeisai").Rows[0].Cells["colSetteiChi"].Value);
            sentakuSu = StaHelper.GetControl<DataGridView>(frm, "dgvBatch").SelectedRows.Count;
        });

        // 2026-12-01 の当日累計バッチ数は 1〜13 を使っている。001-01-02 のバッチ数は 1、2
        Assert.Equal("3", batchNo);
        Assert.False(isReadOnly);
        Assert.Equal("14", ruikeiBatchNo);
        Assert.True(isShukkaSentaku);
        // 選んでいたバッチの伝票を初めから選んでおく。選べるのはその日の伝票
        Assert.Equal("001-01-02", shukkaNo);
        Assert.Equal(7, shukkaSu);
        Assert.Equal("", keiryoJikoku);
        Assert.Equal("", neriRyo);
        Assert.Equal("", settei);
        Assert.Equal(0, sentakuSu);
    }

    [Fact]
    public void 動荷重の新規で伝票を選び直すとバッチ数をその伝票の次の番号にする()
    {
        string batchNo = "";
        string ruikeiBatchNo = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 1));
            frm.SelectBatch(Dk("2026-12-01", "001-01-02"), 2);
            frm.ShowShinkiBatch();
            // 001-02-03 はバッチ数 1 だけ
            GamenUtil.SelectCombo(StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo"), "001-02-03");
            frm.ChangeShinkiShukka();
            batchNo = StaHelper.GetControl<TextBox>(frm, "txtBatchNo").Text;
            ruikeiBatchNo = StaHelper.GetControl<TextBox>(frm, "txtRuikeiBatchNo").Text;
        });

        Assert.Equal("2", batchNo);
        // 当日累計バッチ数は伝票によらず、その日の次の番号のまま
        Assert.Equal("14", ruikeiBatchNo);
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
            frm.SelectBatch(Dk("2026-12-01", "001-01-02"), 2);
            // 新規のバッチ（バッチ数 3、伝票 001-01-02）を入力している途中
            frm.ShowShinkiBatch();
            var meisai = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            meisai.Rows[0].Cells["colSetteiChi"].Value = "123";
            // 動荷重を読めなくしてから、一覧のバッチを選ぶ
            DbAccess.Execute("DROP TABLE T_DOKAJU");
            error = Record.Exception(() => frm.SelectBatch(Dk("2026-12-01", "001-01-01"), 1));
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
        Assert.Equal("3", batchNo);
        Assert.False(isReadOnly);
        Assert.True(isShukkaSentaku);
        Assert.Equal("001-01-02", shukkaNo);
        Assert.Equal("123", settei);
        Assert.Equal(0, sentakuSu);
    }

    [Fact]
    public void 動荷重はバッチのない日でも新規は1番から()
    {
        YoteiKey yotei = FrmYotei.SaveYotei(new FrmYotei.YoteiData
        {
            ShukkaBi = "2026-12-08", KeiyakuCd = "K001", HaigoNo = "A04163", YoteiSuryo = 10m, KaishiJikoku = "08:00",
        });
        FrmJisseki.SaveJisseki(new FrmJisseki.JissekiData
        {
            Yotei = yotei, ShaBan = "777", SeizoRyo = 3.75m, HatsuJikoku = "08:10",
        }, true);
        int batchSu = -1;
        string batchNo = "";
        string ruikeiBatchNo = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmDokaju();
            frm.ShokiHyoji();
            frm.ShowShukkaBi(new DateTime(2026, 12, 8));
            batchSu = StaHelper.GetControl<DataGridView>(frm, "dgvBatch").Rows.Count;
            GamenUtil.SelectCombo(StaHelper.GetControl<ComboBox>(frm, "cboShukkaNo"), "001-01-01");
            frm.ShowShinkiBatch();
            batchNo = StaHelper.GetControl<TextBox>(frm, "txtBatchNo").Text;
            ruikeiBatchNo = StaHelper.GetControl<TextBox>(frm, "txtRuikeiBatchNo").Text;
        });

        Assert.Equal(0, batchSu);
        Assert.Equal("1", batchNo);
        Assert.Equal("1", ruikeiBatchNo);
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
            frm.SelectBatch(Dk("2026-12-01", "001-01-01"), 1);
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            // セメントはビン 8、混和剤①はビン 11
            cement = Common.DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "8")].Cells["colSetteiChi"].Value);
            konwazai = Common.DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "11")].Cells["colSetteiChi"].Value);
        });

        Assert.Equal("614", cement);
        Assert.Equal("6.14", konwazai);
    }

    [Fact]
    public void 動荷重はビンの桁を減らしても保存値の桁で表示し何も変えずに登録しても値が変わらない()
    {
        // 混和剤①（ビン 11）の計量値の小数桁を 2 → 0 にする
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
            frm.SelectBatch(Dk("2026-12-01", "001-01-01"), 1);
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            int idx = GyoIndex(dgv, "11");
            settei = DbAccess.ToStr(dgv.Rows[idx].Cells["colSetteiChi"].Value);
            keiryo = DbAccess.ToStr(dgv.Rows[idx].Cells["colKeiryoChi"].Value);
            cement = DbAccess.ToStr(dgv.Rows[GyoIndex(dgv, "8")].Cells["colSetteiChi"].Value);
            error = frm.GetGyoError(idx, out _, out _);
            hozon = frm.GetMeisaiData().Single(g => g.BinNo == 11).SetteiChi;
            batchData = frm.GetBatchData();
        });

        // ビンの桁（0）と保存値の実際の小数桁（6.14 → 2、6.08 → 2）の大きい方で表示する
        Assert.Equal("6.14", settei);
        Assert.Equal("6.08", keiryo);
        // 小数のない値はビンの桁（0）のまま
        Assert.Equal("614", cement);
        Assert.Null(error);
        Assert.Equal(6.14m, hozon);
        // バッチ単位の値（計量時刻・練量）も表示したまま登録すれば変わらない
        Assert.NotNull(batchData);
        Assert.Equal(Dk("2026-12-01", "001-01-01"), batchData!.Key);
        Assert.Equal(1, batchData.BatchNo);
        Assert.Equal(1, batchData.RuikeiBatchNo);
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
            frm.SelectBatch(Dk("2026-12-01", "001-01-01"), 1);
            var dgv = StaHelper.GetControl<DataGridView>(frm, "dgvMeisai");
            int idx = GyoIndex(dgv, "11");
            dgv.Rows[idx].Cells["colSetteiChi"].Value = "6.132";
            error = frm.GetGyoError(idx, out _, out _);
        });

        Assert.NotNull(error);
    }

    [Fact]
    public void 出力条件は出荷日に1753年より前の日付があっても初期表示できる()
    {
        DbAccess.Execute("UPDATE T_JISSEKI SET SHUKKA_BI = '0206-12-01' WHERE " + DkWhere("2026-12-02", "003-01-01"));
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
