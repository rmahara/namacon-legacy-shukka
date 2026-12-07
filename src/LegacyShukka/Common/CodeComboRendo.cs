using System.ComponentModel;

namespace LegacyShukka.Common;

/// <summary>
/// コードの入力欄（テキスト）とコンボボックス（コード＋名称）を連動させる。
/// ・コード欄に手入力して確定（フォーカスが外れたとき、または Enter）すると、同じコードの項目をコンボで選ぶ。
///   大文字小文字と前後の空白は無視して照合し、コード欄はマスタの表記に直す。
///   マスタにないコードのときは、コンボを未選択にしてコード欄の入力は残す（登録のときに Check でエラーにする）
/// ・コンボから選ぶと、コード欄にそのコードが入る（ほかの処理でコンボを変えたときも同じ）
/// 使い方: 画面のコンストラクターで InitializeComponent の後に
///   _keiyakuRendo = new CodeComboRendo(txtKeiyakuCd, cboKeiyaku, "契約コード");
/// として、一覧の行を表示するときは SetCode、空にするときは Clear、入力チェックは Check を呼ぶ。
/// コンボボックスの一覧は今までどおり GamenUtil.BindCombo でつなぐ（ValueMember の値をコードとして使う）
/// </summary>
public sealed class CodeComboRendo
{
    private readonly TextBox _txt;
    private readonly ComboBox _cbo;

    /// <summary>エラーのメッセージに出す項目名（「契約コード」など）</summary>
    private readonly string _komoku;

    /// <summary>
    /// コード欄とコンボを合わせている間は true。
    /// 合わせるためにコンボを変えたときのイベントで、コード欄を書き換え直さない（イベントが呼び合わないようにする）
    /// </summary>
    private bool _isRendoChu;

    public CodeComboRendo(TextBox txt, ComboBox cbo, string komoku)
    {
        ArgumentNullException.ThrowIfNull(txt);
        ArgumentNullException.ThrowIfNull(cbo);
        _txt = txt;
        _cbo = cbo;
        _komoku = komoku;
        _txt.Leave += txt_Leave;
        _txt.KeyDown += txt_KeyDown;
        _cbo.SelectedIndexChanged += cbo_SelectedIndexChanged;
    }

    /// <summary>選んでいる項目のコード（未選択なら空文字）</summary>
    public string Code => _cbo.SelectedIndex < 0 ? "" : DbAccess.ToStr(_cbo.SelectedValue);

    /// <summary>コード欄に入力があるのに、マスタにない（コンボが未選択）か</summary>
    public bool IsMitoroku => _txt.Text.Trim() != "" && _cbo.SelectedIndex < 0;

    // ============================================================
    // イベント
    // ============================================================

    private void txt_Leave(object? sender, EventArgs e)
    {
        Kakutei();
    }

    private void txt_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
        {
            return;
        }
        Kakutei();
        // Enter の音（ビープ）を鳴らさない
        e.SuppressKeyPress = true;
    }

    private void cbo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_isRendoChu)
        {
            return;
        }
        // コンボから選んだとき（ほかの処理で選び直したときも）、コード欄をそのコードにする
        _isRendoChu = true;
        try
        {
            _txt.Text = Code;
        }
        finally
        {
            _isRendoChu = false;
        }
    }

    // ============================================================
    // 処理
    // ============================================================

    /// <summary>
    /// コード欄の入力を確定して、同じコードの項目をコンボで選ぶ。
    /// 見つかればコード欄をマスタの表記に直す。見つからなければコンボを未選択にして入力を残す（前後の空白は除く）
    /// </summary>
    public void Kakutei()
    {
        string nyuryoku = _txt.Text.Trim();
        int index = FindIndex(nyuryoku);
        _isRendoChu = true;
        try
        {
            _cbo.SelectedIndex = index;
            _txt.Text = index < 0 ? nyuryoku : Code;
        }
        finally
        {
            _isRendoChu = false;
        }
    }

    /// <summary>
    /// コードを入れて、その項目をコンボで選ぶ（一覧の行を表示するとき）
    /// </summary>
    public void SetCode(string code)
    {
        _txt.Text = code;
        Kakutei();
    }

    /// <summary>コード欄を空にして、コンボを未選択にする</summary>
    public void Clear()
    {
        SetCode("");
    }

    /// <summary>
    /// 入力のエラーのメッセージ。エラーがなければ null。
    /// 調べる前にコード欄の入力を確定する（打ち替えてすぐ登録したときも、打った値で調べる）
    /// </summary>
    public string? GetError()
    {
        Kakutei();
        if (_txt.Text == "")
        {
            return _komoku + "を入力するか、一覧から選んでください。";
        }
        if (IsMitoroku)
        {
            return "未登録の" + _komoku + "です（" + _txt.Text + "）。";
        }
        return null;
    }

    /// <summary>
    /// 入力チェック。エラーならメッセージを出してコード欄にフォーカスを移し、false を返す
    /// </summary>
    public bool Check(Form owner)
    {
        string? error = GetError();
        return error == null || GamenUtil.ShowNyuryokuError(owner, error, _txt);
    }

    /// <summary>
    /// コードの項目の位置。表記が同じ項目を先に探し、なければ大文字小文字を無視して探す。見つからなければ -1
    /// </summary>
    private int FindIndex(string code)
    {
        if (code == "")
        {
            return -1;
        }
        int kouho = -1;
        for (int i = 0; i < _cbo.Items.Count; i++)
        {
            string value = GetItemCode(_cbo.Items[i]);
            if (value == code)
            {
                return i;
            }
            if (kouho < 0 && string.Equals(value, code, StringComparison.OrdinalIgnoreCase))
            {
                kouho = i;
            }
        }
        return kouho;
    }

    /// <summary>コンボの項目のコード（ValueMember の値。DataRowView などから取り出す）</summary>
    private string GetItemCode(object? item)
    {
        if (item == null)
        {
            return "";
        }
        if (_cbo.ValueMember == "")
        {
            return DbAccess.ToStr(item);
        }
        PropertyDescriptor? prop = TypeDescriptor.GetProperties(item).Find(_cbo.ValueMember, true);
        return DbAccess.ToStr(prop?.GetValue(item));
    }
}
