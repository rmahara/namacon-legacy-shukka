using System.Globalization;

namespace LegacyShukka.Report;

/// <summary>
/// 単位量計量印字記録 出力条件の入力チェック（画面から呼ぶ。テストできるように画面と分けている）
/// </summary>
public static class TanniryoJokenCheck
{
    /// <summary>差（%）の小数桁の最小値</summary>
    public const int GOSA_KETA_MIN = 0;

    /// <summary>差（%）の小数桁の最大値</summary>
    public const int GOSA_KETA_MAX = 2;

    /// <summary>
    /// 合否判定基準（±%）を読む。0 以上の数値（小数可）なら true
    /// </summary>
    /// <param name="text">入力</param>
    /// <param name="kijun">読んだ値</param>
    public static bool TryParseKijun(string? text, out decimal kijun)
    {
        kijun = 0m;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        // 符号・桁区切り・指数は受け付けない（マイナスはここで弾く）
        const NumberStyles STYLE = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
        if (!decimal.TryParse(text, STYLE, CultureInfo.InvariantCulture, out decimal d) || d < 0m)
        {
            return false;
        }
        kijun = d;
        return true;
    }

    /// <summary>
    /// 差（%）の小数桁を読む。0〜2 の整数なら true
    /// </summary>
    /// <param name="text">入力</param>
    /// <param name="keta">読んだ値</param>
    public static bool TryParseGosaKeta(string? text, out int keta)
    {
        keta = 0;
        const NumberStyles STYLE = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
        if (!int.TryParse(text, STYLE, CultureInfo.InvariantCulture, out int i) || i < GOSA_KETA_MIN || i > GOSA_KETA_MAX)
        {
            return false;
        }
        keta = i;
        return true;
    }

    /// <summary>
    /// 出荷日の範囲をチェックする。エラーならメッセージ、問題なければ null
    /// </summary>
    public static string? CheckShukkaBi(DateTime from, DateTime to)
    {
        if (from.Date > to.Date)
        {
            return "出荷日の開始が終了より後になっています。";
        }
        return null;
    }

    /// <summary>
    /// 出荷No の範囲をチェックする（どちらかが空欄ならチェックしない）。エラーならメッセージ、問題なければ null。
    /// 比べ方は DB（SQLite の文字列の比較）と同じ文字コード順
    /// </summary>
    public static string? CheckShukkaNo(string? from, string? to)
    {
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
        {
            return null;
        }
        if (string.CompareOrdinal(from.Trim(), to.Trim()) > 0)
        {
            return "出荷No の開始が終了より後になっています。";
        }
        return null;
    }
}
