using System.Globalization;
using System.Text.RegularExpressions;

namespace LegacyShukka.Common;

/// <summary>
/// 入力チェックの補助。画面の入力欄の文字列を調べるだけで、メッセージは出さない。
/// メッセージとフォーカス移動は GamenUtil の Check～ を使う
/// </summary>
public static class NyuryokuCheck
{
    /// <summary>日付の書式</summary>
    public const string DATE_FORMAT = "yyyy-MM-dd";

    /// <summary>時刻の書式</summary>
    public const string TIME_FORMAT = "HH:mm";

    // 時刻（00:00～23:59）
    private static readonly Regex TimeRegex = new(@"^([01][0-9]|2[0-3]):[0-5][0-9]$", RegexOptions.Compiled);

    // コード（半角英数字とハイフン）
    private static readonly Regex CodeRegex = new(@"^[0-9A-Za-z\-]+$", RegexOptions.Compiled);

    /// <summary>入力されているか（空白だけは未入力とみなす）</summary>
    public static bool IsHissu(string text)
    {
        return !string.IsNullOrWhiteSpace(text);
    }

    /// <summary>文字数が maxLength 以内か</summary>
    public static bool IsKetaNai(string text, int maxLength)
    {
        return text.Trim().Length <= maxLength;
    }

    /// <summary>
    /// 数値か（マイナス不可）。整数部 seisuKeta 桁以内、小数部 shosuKeta 桁以内。
    /// 全角数字は不可（[0-9] だけを数字とみなす）
    /// </summary>
    public static bool IsSuchi(string text, int seisuKeta, int shosuKeta)
    {
        string pattern = shosuKeta > 0
            ? "^[0-9]{1," + seisuKeta + @"}(\.[0-9]{1," + shosuKeta + "})?$"
            : "^[0-9]{1," + seisuKeta + "}$";
        return Regex.IsMatch(text.Trim(), pattern);
    }

    /// <summary>整数か（マイナス不可、keta 桁以内）</summary>
    public static bool IsSeisu(string text, int keta)
    {
        return IsSuchi(text, keta, 0);
    }

    /// <summary>日付の年の下限（年の打ち間違いを弾く。出力条件画面の DateTimePicker は 1753 年より前を扱えない）</summary>
    public const int DATE_NEN_MIN = 2000;

    /// <summary>日付の年の上限</summary>
    public const int DATE_NEN_MAX = 2099;

    /// <summary>日付（yyyy-MM-dd）として正しく、年が DATE_NEN_MIN～DATE_NEN_MAX か</summary>
    public static bool IsDate(string text)
    {
        return DateTime.TryParseExact(text.Trim(), DATE_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)
            && d.Year >= DATE_NEN_MIN && d.Year <= DATE_NEN_MAX;
    }

    /// <summary>時刻（HH:mm）として正しいか</summary>
    public static bool IsTime(string text)
    {
        return TimeRegex.IsMatch(text.Trim());
    }

    /// <summary>コード（半角英数字とハイフン）か</summary>
    public static bool IsCode(string text)
    {
        return CodeRegex.IsMatch(text.Trim());
    }

    /// <summary>入力欄の文字列を decimal にする（チェック済みの値に使う）</summary>
    public static decimal ToDecimal(string text)
    {
        return decimal.Parse(text.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
    }

    /// <summary>入力欄の文字列を decimal? にする（空欄は null）</summary>
    public static decimal? ToDecimalOrNull(string text)
    {
        return IsHissu(text) ? ToDecimal(text) : null;
    }

    /// <summary>入力欄の文字列を int にする（チェック済みの値に使う）</summary>
    public static int ToInt(string text)
    {
        return int.Parse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture);
    }

    /// <summary>入力欄の文字列を int? にする（空欄は null）</summary>
    public static int? ToIntOrNull(string text)
    {
        return IsHissu(text) ? ToInt(text) : null;
    }

    /// <summary>
    /// 小数桁 keta の書式文字列を返す（0 → "0"、3 → "0.000"）
    /// </summary>
    public static string KetaFormat(int keta)
    {
        return keta <= 0 ? "0" : "0." + new string('0', keta);
    }

    /// <summary>
    /// 値の実際の小数桁。末尾の 0 は数えない（6.150 → 2、3.074 → 3、615 → 0、null → 0）
    /// </summary>
    public static int GetShosuKeta(decimal? value)
    {
        if (!value.HasValue)
        {
            return 0;
        }
        int keta = 0;
        decimal d = Math.Abs(value.Value);
        while (d != decimal.Truncate(d))
        {
            d *= 10m;
            keta++;
        }
        return keta;
    }

    /// <summary>
    /// 表示の小数桁。ビンの桁 keta と、値の実際の小数桁の大きい方
    /// （ビンの桁を減らしても、保存されている値を丸めて表示しない）
    /// </summary>
    public static int GetHyojiKeta(decimal? value, int keta)
    {
        return Math.Max(keta, GetShosuKeta(value));
    }

    /// <summary>数値を小数桁 keta で文字列にする（null は空文字）</summary>
    public static string FormatSuchi(decimal? value, int keta)
    {
        return value.HasValue ? value.Value.ToString(KetaFormat(keta), CultureInfo.InvariantCulture) : "";
    }
}
