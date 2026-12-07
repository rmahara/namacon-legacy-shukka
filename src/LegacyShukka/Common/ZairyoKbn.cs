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

    // 区分のビン記号の頭の文字（添字が区分）。セメント C、混和材 F、水 W、細骨材 S、粗骨材 G、混和剤 AE
    private static readonly string[] KBN_KIGO = { "", "C", "F", "W", "S", "G", "AE" };

    /// <summary>区分のビン記号の頭の文字を返す（範囲外は空文字）。前の版の DB にビン記号を入れるときに使う</summary>
    public static string GetKigo(int kbn)
    {
        return kbn >= CEMENT && kbn <= Max ? KBN_KIGO[kbn] : "";
    }

    /// <summary>骨材（細骨材・粗骨材）か。表面水率は骨材だけ入力できる（混合比率は全部の材料で入力できる）</summary>
    public static bool IsKotsuzai(int kbn)
    {
        return kbn == SAIKOTSUZAI || kbn == SOKOTSUZAI;
    }
}
