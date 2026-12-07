namespace LegacyShukka.Common;

/// <summary>
/// 材料区分（M_BIN.ZAIRYO_KBN）。画面で使う
/// </summary>
public static class ZairyoKbn
{
    /// <summary>セメント</summary>
    public const int CEMENT = 1;

    /// <summary>混和材</summary>
    public const int KONWAZAI = 2;

    /// <summary>水</summary>
    public const int MIZU = 3;

    /// <summary>細骨材</summary>
    public const int SAIKOTSUZAI = 4;

    /// <summary>粗骨材</summary>
    public const int SOKOTSUZAI = 5;

    /// <summary>混和剤</summary>
    public const int KONWAZAI_EKI = 6;

    // 区分の名前（添字が区分）
    private static readonly string[] KBN_MEI = { "", "セメント", "混和材", "水", "細骨材", "粗骨材", "混和剤" };

    /// <summary>区分の最大値</summary>
    public static int Max => KBN_MEI.Length - 1;

    /// <summary>区分の名前を返す（範囲外は空文字）</summary>
    public static string GetMei(int kbn)
    {
        return kbn >= CEMENT && kbn <= Max ? KBN_MEI[kbn] : "";
    }

    /// <summary>骨材（細骨材・粗骨材）か。混合比率と表面水率は骨材だけ入力できる</summary>
    public static bool IsKotsuzai(int kbn)
    {
        return kbn == SAIKOTSUZAI || kbn == SOKOTSUZAI;
    }
}
