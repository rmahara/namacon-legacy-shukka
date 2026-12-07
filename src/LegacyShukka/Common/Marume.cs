namespace LegacyShukka.Common;

/// <summary>
/// 数値の丸め（四捨五入）
/// </summary>
public static class Marume
{
    /// <summary>
    /// 四捨五入する（MidpointRounding.AwayFromZero）。
    /// 例: Round(2.25m, 1) = 2.3、Round(-0.5m, 0) = -1
    /// </summary>
    /// <param name="value">値</param>
    /// <param name="keta">小数の桁数（0 以上）</param>
    /// <returns>丸めた値</returns>
    public static decimal Round(decimal value, int keta)
    {
        return Math.Round(value, keta, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// 四捨五入する。null は null のまま返す
    /// </summary>
    /// <param name="value">値（null 可）</param>
    /// <param name="keta">小数の桁数（0 以上）</param>
    /// <returns>丸めた値。value が null なら null</returns>
    public static decimal? Round(decimal? value, int keta)
    {
        if (value == null)
        {
            return null;
        }
        return Round(value.Value, keta);
    }
}
