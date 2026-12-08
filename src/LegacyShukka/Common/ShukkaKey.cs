using System.Globalization;
using Microsoft.Data.Sqlite;

namespace LegacyShukka.Common;

/// <summary>
/// 出荷予定のキー（出荷日＋出荷No＋枝番。設計書 5）。
/// 出荷No は出荷日ごとに 001 から、契約ごとに振る。枝番は同じ出荷日・同じ契約で配合が違う予定を 01、02… で分ける。
/// 画面・帳票には「出荷No-枝番」（例: 001-01）で出す
/// </summary>
/// <param name="ShukkaBi">出荷日（yyyy-MM-dd）</param>
/// <param name="ShukkaNo">出荷No（1～999）</param>
/// <param name="Edaban">枝番（1～99）</param>
public sealed record YoteiKey(string ShukkaBi, int ShukkaNo, int Edaban)
{
    /// <summary>出荷No の上限（3桁）</summary>
    public const int SHUKKA_NO_MAX = 999;

    /// <summary>枝番の上限（2桁）</summary>
    public const int EDABAN_MAX = 99;

    /// <summary>キーで1件を探す WHERE の条件（別名なし）</summary>
    public const string WHERE = "SHUKKA_BI = @SHUKKA_BI AND SHUKKA_NO = @SHUKKA_NO AND EDABAN = @EDABAN";

    /// <summary>「出荷No-枝番」（例: 001-01）</summary>
    public string Bangou => FormatBangou(ShukkaNo, Edaban);

    /// <summary>「出荷No-枝番」の文字にする（例: 1, 2 → 001-02）</summary>
    public static string FormatBangou(int shukkaNo, int edaban)
    {
        return shukkaNo.ToString("000", CultureInfo.InvariantCulture) + "-" + edaban.ToString("00", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// 出荷日と「出荷No-枝番」（例: 001-01）からキーを作る。形が違えば null
    /// </summary>
    public static YoteiKey? Parse(string shukkaBi, string? bangou)
    {
        int[]? su = ShukkaKeyHojo.ToSuji(bangou, 2);
        return su == null ? null : new YoteiKey(shukkaBi, su[0], su[1]);
    }

    /// <summary>キーのパラメータ（@SHUKKA_BI、@SHUKKA_NO、@EDABAN）に、hoka のパラメータを足して返す</summary>
    public SqliteParameter[] P(params SqliteParameter[] hoka)
    {
        var list = new List<SqliteParameter>
        {
            DbAccess.P("@SHUKKA_BI", ShukkaBi), DbAccess.P("@SHUKKA_NO", ShukkaNo), DbAccess.P("@EDABAN", Edaban),
        };
        list.AddRange(hoka);
        return list.ToArray();
    }

    /// <summary>キーで探す WHERE の条件（別名 alias の列）</summary>
    public static string Where(string alias)
    {
        return alias + ".SHUKKA_BI = @SHUKKA_BI AND " + alias + ".SHUKKA_NO = @SHUKKA_NO AND " + alias + ".EDABAN = @EDABAN";
    }

    /// <summary>2つのテーブル（別名 a と b）を予定のキーで結ぶ条件</summary>
    public static string On(string a, string b)
    {
        return a + ".SHUKKA_BI = " + b + ".SHUKKA_BI AND " + a + ".SHUKKA_NO = " + b + ".SHUKKA_NO AND " + a + ".EDABAN = " + b + ".EDABAN";
    }

    /// <summary>SQL で「出荷No-枝番」の文字を作る式（別名 alias の列）</summary>
    public static string BangouSql(string alias)
    {
        return "printf('%03d-%02d', " + alias + ".SHUKKA_NO, " + alias + ".EDABAN)";
    }
}

/// <summary>
/// 伝票（出荷実績）のキー（出荷日＋出荷No＋枝番＋累計台数。設計書 5）。累計台数はその予定（日・出荷No・枝番）の何台目か。
/// 画面・帳票の伝票No は累計台数の数字（例: 2。DenpyoNo）で、出荷No-枝番（例: 001-01）とは別の欄に出す。
/// 「出荷No-枝番-累計台数」（例: 001-01-02。Bangou）はキーの文字で、コンボボックスの値や行を探すのに使う（伝票No としては出さない）
/// </summary>
/// <param name="ShukkaBi">出荷日（yyyy-MM-dd）</param>
/// <param name="ShukkaNo">出荷No</param>
/// <param name="Edaban">枝番</param>
/// <param name="RuikeiDaisu">累計台数（その予定の何台目か）</param>
public sealed record DenpyoKey(string ShukkaBi, int ShukkaNo, int Edaban, int RuikeiDaisu)
{
    /// <summary>キーで1件を探す WHERE の条件（別名なし）</summary>
    public const string WHERE = YoteiKey.WHERE + " AND RUIKEI_DAISU = @RUIKEI_DAISU";

    /// <summary>親の予定のキー</summary>
    public YoteiKey Yotei => new(ShukkaBi, ShukkaNo, Edaban);

    /// <summary>キーの文字「出荷No-枝番-累計台数」（例: 001-01-02）。画面の値・サンプルデータに使う（伝票No としては出さない）</summary>
    public string Bangou => Yotei.Bangou + "-" + RuikeiDaisu.ToString("00", CultureInfo.InvariantCulture);

    /// <summary>伝票No（その予定の累計台数の数字。例: 2）</summary>
    public string DenpyoNo => RuikeiDaisu.ToString(CultureInfo.InvariantCulture);

    /// <summary>メッセージに出す伝票の名前（例: 出荷No 001-01 の伝票No 2）</summary>
    public string Hyoji => "出荷No " + Yotei.Bangou + " の伝票No " + DenpyoNo;

    /// <summary>予定のキーと累計台数から作る</summary>
    public static DenpyoKey Of(YoteiKey yotei, int ruikeiDaisu)
    {
        ArgumentNullException.ThrowIfNull(yotei);
        return new DenpyoKey(yotei.ShukkaBi, yotei.ShukkaNo, yotei.Edaban, ruikeiDaisu);
    }

    /// <summary>
    /// 出荷日とキーの文字（例: 001-01-02）からキーを作る。形が違えば null
    /// </summary>
    public static DenpyoKey? Parse(string shukkaBi, string? bangou)
    {
        int[]? su = ShukkaKeyHojo.ToSuji(bangou, 3);
        return su == null ? null : new DenpyoKey(shukkaBi, su[0], su[1], su[2]);
    }

    /// <summary>キーのパラメータ（@SHUKKA_BI、@SHUKKA_NO、@EDABAN、@RUIKEI_DAISU）に、hoka のパラメータを足して返す</summary>
    public SqliteParameter[] P(params SqliteParameter[] hoka)
    {
        return Yotei.P(new[] { DbAccess.P("@RUIKEI_DAISU", RuikeiDaisu) }.Concat(hoka).ToArray());
    }

    /// <summary>キーで探す WHERE の条件（別名 alias の列）</summary>
    public static string Where(string alias)
    {
        return YoteiKey.Where(alias) + " AND " + alias + ".RUIKEI_DAISU = @RUIKEI_DAISU";
    }

    /// <summary>2つのテーブル（別名 a と b）を伝票のキーで結ぶ条件</summary>
    public static string On(string a, string b)
    {
        return YoteiKey.On(a, b) + " AND " + a + ".RUIKEI_DAISU = " + b + ".RUIKEI_DAISU";
    }

    /// <summary>SQL でキーの文字「出荷No-枝番-累計台数」を作る式（別名 alias の列）</summary>
    public static string BangouSql(string alias)
    {
        return "printf('%03d-%02d-%02d', " + alias + ".SHUKKA_NO, " + alias + ".EDABAN, " + alias + ".RUIKEI_DAISU)";
    }

    /// <summary>SQL でメッセージに出す伝票の名前（Hyoji。例: 出荷No 001-01 の伝票No 2）を作る式（別名 alias の列）</summary>
    public static string HyojiSql(string alias)
    {
        return "printf('出荷No %03d-%02d の伝票No %d', " + alias + ".SHUKKA_NO, " + alias + ".EDABAN, " + alias + ".RUIKEI_DAISU)";
    }
}

/// <summary>キーの番号の文字を読む処理</summary>
internal static class ShukkaKeyHojo
{
    /// <summary>
    /// 「001-01」のような、ハイフンで区切った kosu 個の数字（どれも 1 以上）を読む。形が違えば null
    /// </summary>
    internal static int[]? ToSuji(string? bangou, int kosu)
    {
        string[] bubun = (bangou ?? "").Trim().Split('-');
        if (bubun.Length != kosu)
        {
            return null;
        }
        var su = new int[kosu];
        for (int i = 0; i < kosu; i++)
        {
            if (bubun[i].Length == 0 || !bubun[i].All(char.IsAsciiDigit)
                || !int.TryParse(bubun[i], NumberStyles.None, CultureInfo.InvariantCulture, out su[i]) || su[i] < 1)
            {
                return null;
            }
        }
        return su;
    }
}
