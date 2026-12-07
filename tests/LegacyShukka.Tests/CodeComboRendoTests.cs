using System.Data;
using System.Reflection;
using System.Windows.Forms;
using LegacyShukka.Common;

namespace LegacyShukka.Tests;

/// <summary>
/// コードの入力欄とコンボボックスの連動（CodeComboRendo）。
/// DB を使わず、画面に置いた入力欄とコンボボックスで確かめる
/// </summary>
public class CodeComboRendoTests
{
    /// <summary>コンボボックスに出す一覧（ComboList と同じ形。コードと「コード　名称」）</summary>
    private static DataTable CreateList()
    {
        var dt = new DataTable();
        dt.Columns.Add("CD", typeof(string));
        dt.Columns.Add("HYOJI", typeof(string));
        dt.Rows.Add("K001", "K001　テスト現場1");
        dt.Rows.Add("K002", "K002　テスト現場2");
        dt.Rows.Add("K003", "K003　テスト現場3");
        return dt;
    }

    /// <summary>
    /// 画面に入力欄とコンボボックスを置き、連動させて処理を動かす
    /// </summary>
    private static void Run(Action<TextBox, ComboBox, CodeComboRendo> action)
    {
        StaHelper.Run(() =>
        {
            using var frm = new Form();
            var txt = new TextBox();
            var cbo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            frm.Controls.Add(txt);
            frm.Controls.Add(cbo);
            var rendo = new CodeComboRendo(txt, cbo, "契約コード");
            GamenUtil.BindCombo(cbo, CreateList(), "CD", "HYOJI");
            action(txt, cbo, rendo);
        });
    }

    [Fact]
    public void コードを確定するとコンボで同じコードが選ばれる()
    {
        string sentaku = "";
        string code = "";
        Run((txt, cbo, rendo) =>
        {
            txt.Text = "K002";
            rendo.Kakutei();
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
            code = rendo.Code;
        });

        Assert.Equal("K002", sentaku);
        Assert.Equal("K002", code);
    }

    [Fact]
    public void 小文字や前後の空白は無視して選びコード欄はマスタの表記に直す()
    {
        string sentaku = "";
        string text = "";
        Run((txt, cbo, rendo) =>
        {
            txt.Text = "  k003 ";
            rendo.Kakutei();
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
            text = txt.Text;
        });

        Assert.Equal("K003", sentaku);
        Assert.Equal("K003", text);
    }

    [Fact]
    public void コンボから選ぶとコード欄にそのコードが入る()
    {
        string text = "";
        Run((txt, cbo, rendo) =>
        {
            txt.Text = "K001";
            rendo.Kakutei();
            cbo.SelectedIndex = 2;
            text = txt.Text;
        });

        Assert.Equal("K003", text);
    }

    [Fact]
    public void 未登録のコードはコンボを未選択にして入力したコードを残しエラーを返す()
    {
        int index = 0;
        string text = "";
        string? error = null;
        bool isMitoroku = false;
        Run((txt, cbo, rendo) =>
        {
            // 先に選んでいた項目があっても外す
            cbo.SelectedIndex = 0;
            txt.Text = " K999 ";
            rendo.Kakutei();
            index = cbo.SelectedIndex;
            text = txt.Text;
            isMitoroku = rendo.IsMitoroku;
            error = rendo.GetError();
        });

        Assert.Equal(-1, index);
        Assert.Equal("K999", text);
        Assert.True(isMitoroku);
        Assert.Equal("未登録の契約コードです（K999）。", error);
    }

    [Fact]
    public void 空欄で確定するとコンボを未選択にして入力のエラーを返す()
    {
        int index = 0;
        string? error = null;
        Run((txt, cbo, rendo) =>
        {
            cbo.SelectedIndex = 1;
            txt.Text = "  ";
            rendo.Kakutei();
            index = cbo.SelectedIndex;
            error = rendo.GetError();
        });

        Assert.Equal(-1, index);
        Assert.Equal("契約コードを入力するか、一覧から選んでください。", error);
    }

    [Fact]
    public void 選べているときはエラーなし()
    {
        string? error = "未実行";
        Run((txt, cbo, rendo) =>
        {
            cbo.SelectedIndex = 0;
            error = rendo.GetError();
        });

        Assert.Null(error);
    }

    [Fact]
    public void エラーを調べる前にコード欄の入力を確定する()
    {
        // 入力欄を打ち替えて、まだ確定していない（フォーカスが外れていない）まま登録したとき
        string? error = "未実行";
        string sentaku = "";
        Run((txt, cbo, rendo) =>
        {
            cbo.SelectedIndex = 0;
            txt.Text = "k002";
            error = rendo.GetError();
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
        });

        Assert.Null(error);
        Assert.Equal("K002", sentaku);
    }

    [Fact]
    public void フォーカスが外れたときに確定する()
    {
        string sentaku = "";
        Run((txt, cbo, rendo) =>
        {
            txt.Text = "k001";
            Hassei(txt, "OnLeave", EventArgs.Empty);
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
        });

        Assert.Equal("K001", sentaku);
    }

    [Fact]
    public void Enterで確定する()
    {
        string sentaku = "";
        bool isSuppress = false;
        Run((txt, cbo, rendo) =>
        {
            txt.Text = "k002";
            var e = new KeyEventArgs(Keys.Enter);
            Hassei(txt, "OnKeyDown", e);
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
            isSuppress = e.SuppressKeyPress;
        });

        Assert.Equal("K002", sentaku);
        // Enter の音（ビープ）を鳴らさない
        Assert.True(isSuppress);
    }

    [Fact]
    public void Enter以外のキーでは確定しない()
    {
        int index = 0;
        Run((txt, cbo, rendo) =>
        {
            txt.Text = "K002";
            Hassei(txt, "OnKeyDown", new KeyEventArgs(Keys.A));
            index = cbo.SelectedIndex;
        });

        Assert.Equal(-1, index);
    }

    [Fact]
    public void コードを入れると両方がその項目になり空にすると両方が空になる()
    {
        string text1 = "";
        string sentaku1 = "";
        string text2 = "x";
        int index2 = 0;
        Run((txt, cbo, rendo) =>
        {
            rendo.SetCode("K003");
            text1 = txt.Text;
            sentaku1 = DbAccess.ToStr(cbo.SelectedValue);
            rendo.Clear();
            text2 = txt.Text;
            index2 = cbo.SelectedIndex;
        });

        Assert.Equal("K003", text1);
        Assert.Equal("K003", sentaku1);
        Assert.Equal("", text2);
        Assert.Equal(-1, index2);
    }

    [Fact]
    public void ほかの処理でコンボを変えてもコード欄が合う()
    {
        // 既存の処理（GamenUtil.SelectCombo や SelectedIndex = -1）でコンボを変えたとき
        string text1 = "";
        string text2 = "x";
        Run((txt, cbo, rendo) =>
        {
            GamenUtil.SelectCombo(cbo, "K002");
            text1 = txt.Text;
            cbo.SelectedIndex = -1;
            text2 = txt.Text;
        });

        Assert.Equal("K002", text1);
        Assert.Equal("", text2);
    }

    [Fact]
    public void 大文字小文字だけ違うコードがマスタに2つあるときは表記が同じ方を選ぶ()
    {
        string sentaku = "";
        StaHelper.Run(() =>
        {
            using var frm = new Form();
            var txt = new TextBox();
            var cbo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            frm.Controls.Add(txt);
            frm.Controls.Add(cbo);
            var rendo = new CodeComboRendo(txt, cbo, "配合番号");
            var dt = CreateList();
            dt.Rows.Add("k002", "k002　小文字のコード");
            GamenUtil.BindCombo(cbo, dt, "CD", "HYOJI");
            txt.Text = "k002";
            rendo.Kakutei();
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
        });

        Assert.Equal("k002", sentaku);
    }

    /// <summary>部品の protected のイベント発生メソッド（OnLeave など）を呼ぶ</summary>
    internal static void Hassei(Control ctl, string methodName, EventArgs e)
    {
        var method = typeof(Control).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException(methodName + " が見つかりません。");
        method.Invoke(ctl, new object[] { e });
    }
}
