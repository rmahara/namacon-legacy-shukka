using System.Data;

namespace LegacyShukka.Common;

/// <summary>
/// 画面の共通処理（メッセージ、入力チェックとフォーカス移動、コンボボックス、一覧）
/// </summary>
public static class GamenUtil
{
    // ============================================================
    // メッセージ
    // ============================================================

    /// <summary>
    /// 入力エラーを出して、その欄にフォーカスを移す。常に false を返す
    /// （例: return GamenUtil.ShowNyuryokuError(this, "～を入力してください。", txtXxx);）
    /// </summary>
    public static bool ShowNyuryokuError(Form owner, string msg, Control? ctl)
    {
        MessageBox.Show(owner, msg, owner.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        if (ctl != null && ctl.CanFocus)
        {
            ctl.Focus();
            if (ctl is TextBox txt)
            {
                txt.SelectAll();
            }
        }
        return false;
    }

    /// <summary>お知らせを出す</summary>
    public static void ShowInfo(Form owner, string msg)
    {
        MessageBox.Show(owner, msg, owner.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    /// <summary>
    /// 確認を出す。「はい」なら true。
    /// isDefaultNo が true のとき（削除など）は「いいえ」を既定のボタンにする
    /// </summary>
    public static bool Confirm(Form owner, string msg, bool isDefaultNo = false)
    {
        var defaultButton = isDefaultNo ? MessageBoxDefaultButton.Button2 : MessageBoxDefaultButton.Button1;
        return MessageBox.Show(owner, msg, owner.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, defaultButton)
            == DialogResult.Yes;
    }

    /// <summary>
    /// 例外を知らせる。利用者向けのメッセージの下に、例外のメッセージ（詳細）を出す
    /// </summary>
    public static void ShowException(Form owner, string msg, Exception ex)
    {
        MessageBox.Show(owner, msg + "\n\n詳細: " + ex.Message, owner.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    // ============================================================
    // 入力チェック（エラーならメッセージを出してフォーカスを移し、false を返す）
    // ============================================================

    /// <summary>文字列の入力チェック（必須、桁）</summary>
    public static bool CheckMojiretsu(Form owner, TextBox txt, string komoku, bool isHissu, int maxLength)
    {
        if (!NyuryokuCheck.IsHissu(txt.Text))
        {
            return !isHissu || ShowNyuryokuError(owner, komoku + "を入力してください。", txt);
        }
        if (!NyuryokuCheck.IsKetaNai(txt.Text, maxLength))
        {
            return ShowNyuryokuError(owner, komoku + "は " + maxLength + " 文字以内で入力してください。", txt);
        }
        return true;
    }

    /// <summary>コードの入力チェック（必須、半角英数字とハイフン、桁）</summary>
    public static bool CheckCode(Form owner, TextBox txt, string komoku, int maxLength)
    {
        if (!CheckMojiretsu(owner, txt, komoku, true, maxLength))
        {
            return false;
        }
        if (!NyuryokuCheck.IsCode(txt.Text))
        {
            return ShowNyuryokuError(owner, komoku + "は半角英数字とハイフンで入力してください。", txt);
        }
        return true;
    }

    /// <summary>数値の入力チェック（必須、数値、整数部と小数部の桁）</summary>
    public static bool CheckSuchi(Form owner, TextBox txt, string komoku, bool isHissu, int seisuKeta, int shosuKeta)
    {
        if (!NyuryokuCheck.IsHissu(txt.Text))
        {
            return !isHissu || ShowNyuryokuError(owner, komoku + "を入力してください。", txt);
        }
        if (!NyuryokuCheck.IsSuchi(txt.Text, seisuKeta, shosuKeta))
        {
            return ShowNyuryokuError(owner, komoku + "は" + SuchiKetaSetsumei(seisuKeta, shosuKeta) + "で入力してください。", txt);
        }
        return true;
    }

    /// <summary>日付の入力チェック（必須、yyyy-MM-dd、年は NyuryokuCheck.DATE_NEN_MIN～DATE_NEN_MAX）</summary>
    public static bool CheckDate(Form owner, TextBox txt, string komoku, bool isHissu)
    {
        if (!NyuryokuCheck.IsHissu(txt.Text))
        {
            return !isHissu || ShowNyuryokuError(owner, komoku + "を入力してください。", txt);
        }
        if (!NyuryokuCheck.IsDate(txt.Text))
        {
            return ShowNyuryokuError(owner, komoku + "は yyyy-MM-dd の形（例: 2026-12-01）で、年は " +
                NyuryokuCheck.DATE_NEN_MIN + "～" + NyuryokuCheck.DATE_NEN_MAX + " で入力してください。", txt);
        }
        return true;
    }

    /// <summary>時刻の入力チェック（必須、HH:mm）</summary>
    public static bool CheckTime(Form owner, TextBox txt, string komoku, bool isHissu)
    {
        if (!NyuryokuCheck.IsHissu(txt.Text))
        {
            return !isHissu || ShowNyuryokuError(owner, komoku + "を入力してください。", txt);
        }
        if (!NyuryokuCheck.IsTime(txt.Text))
        {
            return ShowNyuryokuError(owner, komoku + "は HH:mm の形（例: 08:30）で入力してください。", txt);
        }
        return true;
    }

    /// <summary>コンボボックスの選択チェック（必須）</summary>
    public static bool CheckCombo(Form owner, ComboBox cbo, string komoku)
    {
        if (cbo.SelectedIndex < 0 || cbo.SelectedValue == null || DbAccess.ToStr(cbo.SelectedValue) == "")
        {
            return ShowNyuryokuError(owner, komoku + "を選んでください。", cbo);
        }
        return true;
    }

    /// <summary>「整数3桁・小数2桁以内の数値」のような説明を作る</summary>
    public static string SuchiKetaSetsumei(int seisuKeta, int shosuKeta)
    {
        return shosuKeta > 0
            ? "整数 " + seisuKeta + " 桁、小数 " + shosuKeta + " 桁以内の数値"
            : seisuKeta + " 桁以内の整数";
    }

    // ============================================================
    // コンボボックス・一覧
    // ============================================================

    /// <summary>
    /// コンボボックスに DataTable をつなぐ。未選択（SelectedIndex = -1）の状態にする
    /// </summary>
    public static void BindCombo(ComboBox cbo, DataTable dt, string valueMember, string displayMember)
    {
        cbo.DataSource = null;
        cbo.DisplayMember = displayMember;
        cbo.ValueMember = valueMember;
        cbo.DataSource = dt;
        cbo.SelectedIndex = -1;
    }

    /// <summary>
    /// コンボボックスを値で選ぶ。見つからないときは未選択にする
    /// </summary>
    public static void SelectCombo(ComboBox cbo, string value)
    {
        if (value == "")
        {
            cbo.SelectedIndex = -1;
            return;
        }
        cbo.SelectedValue = value;
        if (cbo.SelectedValue == null || DbAccess.ToStr(cbo.SelectedValue) != value)
        {
            cbo.SelectedIndex = -1;
        }
    }

    /// <summary>
    /// 一覧（読み取り専用）で、列 colName の値が keyValue の行を選ぶ。見つからなければ選択を外す
    /// </summary>
    public static void SelectIchiranRow(DataGridView dgv, string colName, string keyValue)
    {
        dgv.ClearSelection();
        foreach (DataGridViewRow row in dgv.Rows)
        {
            if (DbAccess.ToStr(row.Cells[colName].Value) == keyValue)
            {
                dgv.CurrentCell = row.Cells[colName];
                row.Selected = true;
                return;
            }
        }
    }

    /// <summary>
    /// 編集する一覧のセルにフォーカスを移して編集を始める
    /// </summary>
    public static void FocusCell(DataGridView dgv, int rowIndex, string colName)
    {
        dgv.Focus();
        dgv.CurrentCell = dgv.Rows[rowIndex].Cells[colName];
        dgv.BeginEdit(true);
    }

    /// <summary>
    /// 編集する一覧のセルに、保存されている数値を表示する。
    /// 小数桁はビンの桁 keta と値の実際の小数桁の大きい方（ビンの桁を減らしても値を丸めて表示しない）。
    /// 表示した文字列を Tag に残し、変更したかどうかの判定（GetKyoyoShosuKeta）に使う
    /// </summary>
    public static void SetSuchiCell(DataGridViewCell cell, decimal? value, int keta)
    {
        string text = NyuryokuCheck.FormatSuchi(value, NyuryokuCheck.GetHyojiKeta(value, keta));
        cell.Value = text;
        cell.Tag = text;
    }

    /// <summary>
    /// 入力チェックで許す小数桁。SetSuchiCell で表示したまま変更していない値は、表示した桁まで許す。
    /// 新しく打った値はビンの桁 keta まで
    /// </summary>
    /// <param name="cell">セル</param>
    /// <param name="text">セルの文字列（前後の空白を除いたもの）</param>
    /// <param name="keta">ビンの小数桁</param>
    public static int GetKyoyoShosuKeta(DataGridViewCell cell, string text, int keta)
    {
        if (cell.Tag is string moto && moto != "" && moto == text)
        {
            return Math.Max(keta, NyuryokuCheck.GetShosuKeta(NyuryokuCheck.ToDecimal(text)));
        }
        return keta;
    }

    // ============================================================
    // 日付（DateTimePicker）
    // ============================================================

    /// <summary>yyyy-MM-dd の文字列（DB の値）を日付にする。日付でなければ null</summary>
    public static DateTime? ToHizuke(object? value)
    {
        string s = DbAccess.ToStr(value);
        if (DateTime.TryParseExact(s, NyuryokuCheck.DATE_FORMAT, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out DateTime d))
        {
            return d;
        }
        return null;
    }

    /// <summary>日付を yyyy-MM-dd の文字列（DB に入れる形）にする</summary>
    public static string ToHizukeMojiretsu(DateTime hizuke)
    {
        return hizuke.ToString(NyuryokuCheck.DATE_FORMAT, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>日付を DateTimePicker の MinDate〜MaxDate に収める（年を打ち間違えた実績があっても例外にしない）</summary>
    public static DateTime GetHaniNaiHizuke(DateTimePicker dtp, DateTime hizuke)
    {
        if (hizuke < dtp.MinDate)
        {
            return dtp.MinDate;
        }
        return hizuke > dtp.MaxDate ? dtp.MaxDate : hizuke;
    }

    /// <summary>DateTimePicker に日付を入れる（MinDate〜MaxDate に収める）</summary>
    public static void SetHizuke(DateTimePicker dtp, DateTime hizuke)
    {
        dtp.Value = GetHaniNaiHizuke(dtp, hizuke.Date);
    }

    /// <summary>
    /// 編集する一覧のセルを、入力できない見た目（灰色・読み取り専用）にする
    /// </summary>
    public static void SetCellReadOnly(DataGridViewCell cell)
    {
        cell.ReadOnly = true;
        cell.Style.BackColor = SystemColors.Control;
    }
}
