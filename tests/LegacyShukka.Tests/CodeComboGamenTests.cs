using System.Data;
using System.Reflection;
using System.Windows.Forms;
using LegacyShukka.Common;
using LegacyShukka.Shukka;

namespace LegacyShukka.Tests;

/// <summary>
/// 出荷予定・出荷実績の、契約コード・配合番号の入力欄とコンボボックスの連動。
/// 主催者の指示「番号を手入力したらコンボが選ばれる。コンボから選んだら、コード欄に値が入り固定される」。
/// 画面ごと・欄ごとに確かめる。期待するコードはサンプルデータを決め打ちせず DB から読む。
/// 出荷実績の契約・配合は予定から引き継ぐ表示だけの欄なので、手入力の確認は出荷予定だけで行う
/// </summary>
[Collection("DB")]
public sealed class CodeComboGamenTests : GamenTestBase
{
    private const string YOTEI = nameof(FrmYotei);
    private const string JISSEKI = nameof(FrmJisseki);
    private const string KEIYAKU = "Keiyaku";
    private const string HAIGO = "Haigo";

    /// <summary>マスタにないコード</summary>
    private const string MITOROKU_CD = "ZZ999";

    /// <summary>手入力できる欄（出荷予定の新規）</summary>
    public static TheoryData<string, string> NyuryokuRan => new()
    {
        { YOTEI, KEIYAKU },
        { YOTEI, HAIGO },
    };

    public static TheoryData<string, string> Ran => new()
    {
        { YOTEI, KEIYAKU },
        { YOTEI, HAIGO },
        { JISSEKI, KEIYAKU },
        { JISSEKI, HAIGO },
    };

    [Theory]
    [MemberData(nameof(NyuryokuRan))]
    public void コードを手入力して確定するとコンボで同じコードが選ばれる(string gamen, string ran)
    {
        string code = GetMasterCode(ran, 1);
        string sentaku = "";
        string text = "";
        Run(gamen, ran, (frm, txt, cbo, rendo) =>
        {
            txt.Text = code;
            CodeComboRendoTests.Hassei(txt, "OnLeave", EventArgs.Empty);
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
            text = txt.Text;
        });

        Assert.Equal(code, sentaku);
        Assert.Equal(code, text);
    }

    [Theory]
    [MemberData(nameof(NyuryokuRan))]
    public void 小文字や空白つきで入力しても選ばれてコード欄がマスタの表記になる(string gamen, string ran)
    {
        string code = GetMasterCode(ran, -1);
        Assert.NotEqual(code, code.ToLowerInvariant());
        string sentaku = "";
        string text = "";
        Run(gamen, ran, (frm, txt, cbo, rendo) =>
        {
            txt.Text = "  " + code.ToLowerInvariant() + " ";
            CodeComboRendoTests.Hassei(txt, "OnKeyDown", new KeyEventArgs(Keys.Enter));
            sentaku = DbAccess.ToStr(cbo.SelectedValue);
            text = txt.Text;
        });

        Assert.Equal(code, sentaku);
        Assert.Equal(code, text);
    }

    [Theory]
    [MemberData(nameof(NyuryokuRan))]
    public void コンボから選ぶとコード欄にそのコードが入る(string gamen, string ran)
    {
        string code = GetMasterCode(ran, -1);
        string text = "";
        Run(gamen, ran, (frm, txt, cbo, rendo) =>
        {
            txt.Text = MITOROKU_CD;
            rendo.Kakutei();
            cbo.SelectedIndex = cbo.Items.Count - 1;
            text = txt.Text;
        });

        Assert.Equal(code, text);
    }

    [Theory]
    [MemberData(nameof(NyuryokuRan))]
    public void 未登録のコードはコンボが未選択になり登録はエラーになる(string gamen, string ran)
    {
        int index = 0;
        string text = "";
        string? error = null;
        Run(gamen, ran, (frm, txt, cbo, rendo) =>
        {
            cbo.SelectedIndex = 0;
            txt.Text = MITOROKU_CD;
            CodeComboRendoTests.Hassei(txt, "OnLeave", EventArgs.Empty);
            index = cbo.SelectedIndex;
            text = txt.Text;
            error = rendo.GetError();
        });

        Assert.Equal(-1, index);
        Assert.Equal(MITOROKU_CD, text);
        Assert.Equal("未登録の" + GetKomoku(ran) + "です（" + MITOROKU_CD + "）。", error);
    }

    [Theory]
    [MemberData(nameof(Ran))]
    public void 一覧の行を選んだあとと新規のあとでコード欄とコンボが食い違わない(string gamen, string ran)
    {
        var (key, rowCode) = GetIchiranGyo(gamen, ran);
        string text1 = "";
        string sentaku1 = "";
        string? error1 = "未実行";
        string text2 = "x";
        int index2 = 0;
        Run(gamen, ran, (frm, txt, cbo, rendo) =>
        {
            // 未登録のコードを打って食い違った状態から、一覧の行を選ぶ
            txt.Text = MITOROKU_CD;
            rendo.Kakutei();
            SelectGyo(frm, key);
            text1 = txt.Text;
            sentaku1 = DbAccess.ToStr(cbo.SelectedValue);
            error1 = rendo.GetError();
            ShowShinki(frm);
            text2 = txt.Text;
            index2 = cbo.SelectedIndex;
        });

        Assert.Equal(rowCode, text1);
        Assert.Equal(rowCode, sentaku1);
        Assert.Null(error1);
        Assert.Equal("", text2);
        Assert.Equal(-1, index2);
    }

    [Theory]
    [MemberData(nameof(Ran))]
    public void 開いたときはコード欄が空でコンボは未選択(string gamen, string ran)
    {
        string text = "x";
        int index = 0;
        Run(gamen, ran, (frm, txt, cbo, rendo) =>
        {
            text = txt.Text;
            index = cbo.SelectedIndex;
        });

        Assert.Equal("", text);
        Assert.Equal(-1, index);
    }

    [Theory]
    [MemberData(nameof(NyuryokuRan))]
    public void コード欄は読み取り専用にせずタブ順はコード欄の次にコンボ(string gamen, string ran)
    {
        bool isReadOnly = true;
        int tabTxt = -1;
        int tabCbo = -1;
        int txtRight = 0;
        int cboLeft = 0;
        int txtTop = 0;
        int cboTop = 0;
        ImeMode ime = ImeMode.NoControl;
        StaHelper.Run(() =>
        {
            using Form frm = CreateGamen(gamen);
            var txt = StaHelper.GetControl<TextBox>(frm, GetTxtName(ran));
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cbo" + ran);
            isReadOnly = txt.ReadOnly;
            tabTxt = txt.TabIndex;
            tabCbo = cbo.TabIndex;
            txtRight = txt.Right;
            cboLeft = cbo.Left;
            txtTop = txt.Top;
            cboTop = cbo.Top;
            ime = txt.ImeMode;
        });

        Assert.False(isReadOnly);
        Assert.Equal(tabTxt + 1, tabCbo);
        // 同じ行で、コード欄の右にコンボ
        Assert.True(txtRight < cboLeft, "コード欄の右端 " + txtRight + "、コンボの左端 " + cboLeft);
        Assert.True(Math.Abs(txtTop - cboTop) <= 3, "コード欄の上端 " + txtTop + "、コンボの上端 " + cboTop);
        Assert.Equal(ImeMode.Disable, ime);
    }

    [Fact]
    public void 出荷実績の契約と配合は予定の値を出すだけで入力できない()
    {
        bool[] readOnly = Array.Empty<bool>();
        bool[] enabled = Array.Empty<bool>();
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            readOnly = new[]
            {
                StaHelper.GetControl<TextBox>(frm, "txtKeiyakuCd").ReadOnly,
                StaHelper.GetControl<TextBox>(frm, "txtHaigoNo").ReadOnly,
            };
            enabled = new[]
            {
                StaHelper.GetControl<ComboBox>(frm, "cboKeiyaku").Enabled,
                StaHelper.GetControl<ComboBox>(frm, "cboHaigo").Enabled,
            };
        });

        Assert.Equal(new[] { true, true }, readOnly);
        Assert.Equal(new[] { false, false }, enabled);
    }

    [Fact]
    public void 出荷実績で予定を選ぶと契約と配合のコード欄にも引き継ぐ()
    {
        // 開いたときは実績がある最新の日を選ぶので、その日の予定の2番目を選ぶ
        var yotei = FrmJisseki.GetYoteiList(FrmJisseki.GetSaishinShukkaBi()).Rows[1];
        string keiyaku = "";
        string haigo = "";
        StaHelper.Run(() =>
        {
            using var frm = new FrmJisseki();
            frm.ShokiHyoji();
            var cboYotei = StaHelper.GetControl<ComboBox>(frm, "cboShukkaNoEdaban");
            cboYotei.SelectedIndex = 1;
            // 利用者が選んだときのイベント（SelectionChangeCommitted）を起こす
            typeof(ComboBox).GetMethod("OnSelectionChangeCommitted", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(cboYotei, new object[] { EventArgs.Empty });
            keiyaku = StaHelper.GetControl<TextBox>(frm, "txtKeiyakuCd").Text;
            haigo = StaHelper.GetControl<TextBox>(frm, "txtHaigoNo").Text;
        });

        Assert.Equal(DbAccess.ToStr(yotei["KEIYAKU_CD"]), keiyaku);
        Assert.Equal(DbAccess.ToStr(yotei["HAIGO_NO"]), haigo);
    }

    // ============================================================
    // 補助
    // ============================================================

    /// <summary>
    /// 画面を作って開いたときの表示をし、欄（ran）の入力欄・コンボボックス・連動を渡して処理を動かす
    /// </summary>
    private static void Run(string gamen, string ran, Action<Form, TextBox, ComboBox, CodeComboRendo> action)
    {
        StaHelper.Run(() =>
        {
            using Form frm = CreateGamen(gamen);
            ShokiHyoji(frm);
            var txt = StaHelper.GetControl<TextBox>(frm, GetTxtName(ran));
            var cbo = StaHelper.GetControl<ComboBox>(frm, "cbo" + ran);
            action(frm, txt, cbo, GetRendo(frm, ran));
        });
    }

    private static Form CreateGamen(string gamen) => gamen == YOTEI ? new FrmYotei() : new FrmJisseki();

    private static void ShokiHyoji(Form frm)
    {
        if (frm is FrmYotei yotei)
        {
            yotei.ShokiHyoji();
        }
        else
        {
            ((FrmJisseki)frm).ShokiHyoji();
        }
    }

    /// <summary>一覧の行を選んで入力欄に表示する</summary>
    private static void SelectGyo(Form frm, string key)
    {
        if (frm is FrmYotei yotei)
        {
            // 出荷予定のキーは「出荷日|出荷No-枝番」
            string[] k = key.Split('|');
            yotei.SelectYotei(YoteiKey.Parse(k[0], k[1])!);
        }
        else
        {
            StaHelper.ClickIchiranGyoData(frm, "DENPYO_KEY", key);
        }
    }

    /// <summary>「新規」を押したときの状態にする</summary>
    private static void ShowShinki(Form frm)
    {
        if (frm is FrmYotei yotei)
        {
            yotei.ShowShinki();
        }
        else
        {
            ((FrmJisseki)frm).ShowShinki();
        }
    }

    private static string GetTxtName(string ran) => ran == KEIYAKU ? "txtKeiyakuCd" : "txtHaigoNo";

    private static string GetKomoku(string ran) => ran == KEIYAKU ? "契約コード" : "配合番号";

    private static string GetCodeRetsu(string ran) => ran == KEIYAKU ? "KEIYAKU_CD" : "HAIGO_NO";

    /// <summary>画面の連動（private のフィールド _keiyakuRendo / _haigoRendo）を取り出す</summary>
    private static CodeComboRendo GetRendo(Form frm, string ran)
    {
        string name = ran == KEIYAKU ? "_keiyakuRendo" : "_haigoRendo";
        var field = frm.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException(name + " が見つかりません。");
        return (CodeComboRendo)field.GetValue(frm)!;
    }

    /// <summary>マスタのコード（index 番目。負の数は後ろから数える）</summary>
    private static string GetMasterCode(string ran, int index)
    {
        DataTable dt = ran == KEIYAKU ? ComboList.GetKeiyakuList() : ComboList.GetHaigoList();
        int i = index >= 0 ? index : dt.Rows.Count + index;
        return DbAccess.ToStr(dt.Rows[i][GetCodeRetsu(ran)]);
    }

    /// <summary>開いたときの一覧の最後の行のキー（予定は「出荷日|出荷No-枝番」、実績は伝票のキーの文字）と、その行の欄のコード</summary>
    private static (string Key, string Code) GetIchiranGyo(string gamen, string ran)
    {
        DataTable dt = gamen == YOTEI ? FrmYotei.GetIchiran() : FrmJisseki.GetIchiran(FrmJisseki.GetSaishinShukkaBi());
        DataRow row = dt.Rows[dt.Rows.Count - 1];
        string key = gamen == YOTEI
            ? DbAccess.ToStr(row["SHUKKA_BI"]) + "|" + DbAccess.ToStr(row["YOTEI_BANGOU"])
            : DbAccess.ToStr(row["DENPYO_KEY"]);
        return (key, DbAccess.ToStr(row[GetCodeRetsu(ran)]));
    }
}
