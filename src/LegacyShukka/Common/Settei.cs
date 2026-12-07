using System.Globalization;

namespace LegacyShukka.Common;

/// <summary>
/// 設定（M_SETTEI）の読み書き。値は文字列で保存している
/// </summary>
public static class Settei
{
    /// <summary>帳票の会社名</summary>
    public const string KEY_KAISHA_MEI = "KAISHA_MEI";

    /// <summary>帳票（納入書）の工場名</summary>
    public const string KEY_KOJO_MEI = "KOJO_MEI";

    /// <summary>合否判定基準のキーの頭。後ろに材料区分（1〜6）を付ける。例: HANTEI_KIJUN_1</summary>
    public const string KEY_HANTEI_KIJUN = "HANTEI_KIJUN_";

    /// <summary>差（%）の小数桁</summary>
    public const string KEY_GOSA_INJI_KETA = "GOSA_INJI_KETA";

    /// <summary>材料区分の最小値（1 セメント）</summary>
    public const int ZAIRYO_KBN_MIN = 1;

    /// <summary>材料区分の最大値（6 混和剤）</summary>
    public const int ZAIRYO_KBN_MAX = 6;

    /// <summary>
    /// 値を文字列で返す。キーがない・NULL のときは defaultValue
    /// </summary>
    public static string GetString(string key, string defaultValue = "")
    {
        object? value = DbAccess.Scalar(
            "SELECT SETTEI_CHI FROM M_SETTEI WHERE SETTEI_KEY = @SETTEI_KEY",
            DbAccess.P("@SETTEI_KEY", key));
        if (value == null || value == DBNull.Value)
        {
            return defaultValue;
        }
        return DbAccess.ToStr(value);
    }

    /// <summary>
    /// 値を decimal で返す。キーがない・数値でないときは defaultValue
    /// </summary>
    public static decimal GetDecimal(string key, decimal defaultValue)
    {
        string s = GetString(key);
        if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d))
        {
            return d;
        }
        return defaultValue;
    }

    /// <summary>
    /// 値を int で返す。キーがない・整数でないときは defaultValue
    /// </summary>
    public static int GetInt(string key, int defaultValue)
    {
        string s = GetString(key);
        if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
        {
            return i;
        }
        return defaultValue;
    }

    /// <summary>
    /// 値を保存する（なければ追加、あれば更新）
    /// </summary>
    public static void SetValue(string key, string value)
    {
        DbAccess.Execute(
            "INSERT INTO M_SETTEI (SETTEI_KEY, SETTEI_CHI) VALUES (@SETTEI_KEY, @SETTEI_CHI) " +
            "ON CONFLICT(SETTEI_KEY) DO UPDATE SET SETTEI_CHI = excluded.SETTEI_CHI",
            DbAccess.P("@SETTEI_KEY", key),
            DbAccess.P("@SETTEI_CHI", value));
    }

    /// <summary>帳票の会社名</summary>
    public static string KaishaMei => GetString(KEY_KAISHA_MEI);

    /// <summary>帳票（納入書）の工場名</summary>
    public static string KojoMei => GetString(KEY_KOJO_MEI);

    /// <summary>差（%）の小数桁。既定 0</summary>
    public static int GosaInjiKeta => GetInt(KEY_GOSA_INJI_KETA, 0);

    /// <summary>
    /// 材料区分ごとの合否判定基準（±%）を返す
    /// </summary>
    /// <param name="zairyoKbn">材料区分 1 セメント、2 混和材、3 水、4 細骨材、5 粗骨材、6 混和剤</param>
    public static decimal GetHanteiKijun(int zairyoKbn)
    {
        CheckZairyoKbn(zairyoKbn);
        return GetDecimal(KEY_HANTEI_KIJUN + zairyoKbn.ToString(CultureInfo.InvariantCulture), 0m);
    }

    /// <summary>
    /// 材料区分ごとの合否判定基準（±%）を保存する
    /// </summary>
    /// <param name="zairyoKbn">材料区分 1〜6</param>
    /// <param name="kijun">基準（%）</param>
    public static void SetHanteiKijun(int zairyoKbn, decimal kijun)
    {
        CheckZairyoKbn(zairyoKbn);
        SetValue(KEY_HANTEI_KIJUN + zairyoKbn.ToString(CultureInfo.InvariantCulture), kijun.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// 合否判定基準を全区分まとめて返す（キー: 材料区分 1〜6）
    /// </summary>
    public static IReadOnlyDictionary<int, decimal> GetHanteiKijunAll()
    {
        var dic = new Dictionary<int, decimal>();
        for (int kbn = ZAIRYO_KBN_MIN; kbn <= ZAIRYO_KBN_MAX; kbn++)
        {
            dic[kbn] = GetHanteiKijun(kbn);
        }
        return dic;
    }

    private static void CheckZairyoKbn(int zairyoKbn)
    {
        if (zairyoKbn < ZAIRYO_KBN_MIN || zairyoKbn > ZAIRYO_KBN_MAX)
        {
            throw new ArgumentOutOfRangeException(nameof(zairyoKbn), zairyoKbn, "材料区分は 1〜6 です。");
        }
    }
}
