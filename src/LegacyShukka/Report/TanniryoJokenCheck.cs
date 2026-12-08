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
    /// 出荷No の範囲をチェックする。入力した方は「001」「001-01」「001-01-02」（出荷No、出荷No-枝番、出荷No-枝番-伝票No）の形であること。
    /// 両方入力したときは開始が終了より後でないこと。帳票の SQL（TanniryoCalc.GetDenpyoList）は伝票のキーの文字（出荷No-枝番-累計台数）の先頭を
    /// それぞれの入力の長さだけ切り出して比べるので、ここでも短い方の長さまでを文字コード順で比べる
    /// （例: 開始「002-01」・終了「002」は 002-01 の伝票が出るのでエラーにしない）。
    /// エラーならメッセージ、問題なければ null
    /// </summary>
    public static string? CheckShukkaNo(string? from, string? to)
    {
        foreach (string? s in new[] { from, to })
        {
            if (!string.IsNullOrWhiteSpace(s) && !IsShukkaNoKatachi(s.Trim()))
            {
                return "出荷No は 001、001-01、001-01-02 の形（出荷No、出荷No-枝番、出荷No-枝番-伝票No）で入力してください。";
            }
        }
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to))
        {
            return null;
        }
        string kaishi = from.Trim();
        string shuryo = to.Trim();
        int nagasa = Math.Min(kaishi.Length, shuryo.Length);
        if (string.CompareOrdinal(kaishi, 0, shuryo, 0, nagasa) > 0)
        {
            return "出荷No の開始が終了より後になっています。";
        }
        return null;
    }

    /// <summary>「001」「001-01」「001-01-02」の形か（数字3桁、続けて「-」と数字2桁（100 以上は3桁）を2つまで）</summary>
    private static bool IsShukkaNoKatachi(string s)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(s, @"^[0-9]{3}(-[0-9]{2,3}){0,2}$");
    }
}
