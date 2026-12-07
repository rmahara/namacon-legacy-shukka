namespace LegacyShukka.Report;

// ============================================================
// 単位量計量印字記録の計算に使う入力と結果のモデル
// 計算は TanniryoCalc.Keisan、DB からの読み込みは TanniryoCalc.Yomikomi
// ============================================================

/// <summary>
/// 計量ビン1つ分の情報（M_BIN の1行）
/// </summary>
/// <param name="BinNo">ビン番号 1〜13（貯蔵ビンの並び。帳票の列は材料区分で決まる）</param>
/// <param name="ZairyoKbn">材料区分 1 セメント、2 混和材、3 水、4 細骨材、5 粗骨材、6 混和剤</param>
/// <param name="ZairyoMei">材料名（そのビンに入れている実際の材料名。帳票の列見出しには使わない）</param>
/// <param name="KeiryoKeta">計量値の小数桁。設定値・計量値・配合計画値・出荷指示配合値と、帳票の丸めの行・逆算した配合値の桁はこれ。単位量〔A〕〔B〕・設定値単位量はこれより1桁多い</param>
/// <param name="Shiyo">true: 使用、false: 未使用（帳票の列に入れない）</param>
/// <param name="BinKigo">ビン記号（例: S1）。帳票の列見出しの2行目に出す</param>
public sealed record BinJoho(int BinNo, int ZairyoKbn, string ZairyoMei, int KeiryoKeta, bool Shiyo, string BinKigo = "");

/// <summary>
/// 配合ごとのビン番号と帳票の列の対応（TanniryoCalc.GetBinRetsu の結果）
/// </summary>
/// <param name="Retsu">ビン番号 → 帳票の列の位置（0〜14）</param>
/// <param name="AfureBinNo">区分の列の数を超えて列に入らなかったビンの番号</param>
public sealed record BinRetsuTaio(IReadOnlyDictionary<int, int> Retsu, IReadOnlyList<int> AfureBinNo);

/// <summary>
/// 配合表単位量1行分（M_HAIGO_TANNI の1行）
/// </summary>
/// <param name="BinNo">ビン番号</param>
/// <param name="TanniRyo">配合計画値（単位量 kg/m³）</param>
/// <param name="ShijiRyo">出荷指示配合値（T_YOTEI_SHIJI.SHIJI_RYO）。null なら配合計画値（TanniRyo）を使う</param>
public sealed record HaigoTanniJoho(int BinNo, decimal? TanniRyo, decimal? ShijiRyo = null);

/// <summary>
/// 動荷重1行分（T_DOKAJU の1行。1バッチ×1ビン）
/// </summary>
/// <param name="BatchNo">バッチ数（T_DOKAJU.BATCH_NO。その伝票の中の番号。1〜）</param>
/// <param name="BinNo">ビン番号</param>
/// <param name="NeriRyo">そのバッチの練量（m³）</param>
/// <param name="SetteiChi">設定値</param>
/// <param name="KeiryoChi">計量値</param>
/// <param name="HyomensuiRitsu">表面水率（%）。骨材のみ</param>
/// <param name="KeiryoJikoku">そのバッチの計量時刻（HH:mm）。帳票のヘッダーの「時刻」に出す</param>
public sealed record DokajuJoho(int BatchNo, int BinNo, decimal? NeriRyo, decimal? SetteiChi, decimal? KeiryoChi, decimal? HyomensuiRitsu,
    string KeiryoJikoku = "");

/// <summary>
/// 帳票ヘッダーの情報（1出荷分）
/// </summary>
/// <param name="ShukkaBi">出荷日付（yyyy-MM-dd）</param>
/// <param name="ShukkaNo">出荷No-枝番（予定のキー。例: 001-01）。出荷日と合わせて出荷指示配合値を読むのに使う</param>
/// <param name="SekoshaMei">施工者名</param>
/// <param name="GenbaMei">現場名</param>
/// <param name="HaigoNo">配合番号</param>
/// <param name="Yobikata">呼び方</param>
/// <param name="ShaBan">車番</param>
/// <param name="SeizoRyo">製造量（m³）</param>
/// <param name="RuikeiDaisu">累計台数（その予定の何台目か）</param>
/// <param name="HatsuJikoku">発時刻（HH:mm）</param>
/// <param name="YosekiWarimashi">容積割増（例: 1.018）</param>
public sealed record TanniryoHeader(
    string ShukkaBi,
    string ShukkaNo,
    string SekoshaMei,
    string GenbaMei,
    string HaigoNo,
    string Yobikata,
    string ShaBan,
    decimal? SeizoRyo,
    int? RuikeiDaisu,
    string HatsuJikoku,
    decimal? YosekiWarimashi)
{
    /// <summary>伝票番号（出荷No-枝番-累計台数。例: 001-01-02）。累計台数がなければ出荷No-枝番</summary>
    public string DenpyoNo => RuikeiDaisu is int daisu
        ? ShukkaNo + "-" + daisu.ToString("00", System.Globalization.CultureInfo.InvariantCulture)
        : ShukkaNo;
}

/// <summary>
/// 計算の入力（1出荷分）。DB なしで組み立てればテストできる
/// </summary>
/// <param name="Header">ヘッダー情報（製造量と容積割増を計算に使う）</param>
/// <param name="Bins">計量ビン（M_BIN）</param>
/// <param name="HaigoTanni">配合表単位量（M_HAIGO_TANNI。その出荷の配合番号の分）と出荷指示配合値（T_YOTEI_SHIJI）</param>
/// <param name="Dokaju">動荷重（T_DOKAJU。その出荷の分）</param>
/// <param name="HanteiKijun">合否判定基準（±%）。キーは材料区分 1〜6</param>
/// <param name="GosaInjiKeta">差（%）の小数桁</param>
public sealed record TanniryoNyuryoku(
    TanniryoHeader Header,
    IReadOnlyList<BinJoho> Bins,
    IReadOnlyList<HaigoTanniJoho> HaigoTanni,
    IReadOnlyList<DokajuJoho> Dokaju,
    IReadOnlyDictionary<int, decimal> HanteiKijun,
    int GosaInjiKeta);

/// <summary>
/// 帳票の列1つ分の情報（15列）
/// </summary>
/// <param name="Index">列の位置 0〜14</param>
/// <param name="BinNo">ビン番号。細骨材計・粗骨材計の列と、ビンが入らない列（その配合で使わない列）は null</param>
/// <param name="ZairyoKbn">材料区分。計の列は 4（細骨材）または 5（粗骨材）。ビンが入らない列は 0</param>
/// <param name="Midashi">列見出し（配合表の列の名前。TanniryoCalc.GetRetsuMei。例: 粗骨材①、細骨材計）</param>
/// <param name="IsKei">細骨材計・粗骨材計の列なら true</param>
/// <param name="Shiyo">使用中なら true。false の列はすべて空欄</param>
/// <param name="KeiryoKeta">その列の小数桁（ビンの計量値の小数桁）。丸めの行・逆算した配合値などに使う。〔A〕〔B〕はこれより1桁多い</param>
/// <param name="BinKigo">ビン記号（例: S1）。計の列とビンが入らない列は空文字</param>
public sealed record TanniryoRetsuJoho(
    int Index,
    int? BinNo,
    int ZairyoKbn,
    string Midashi,
    bool IsKei,
    bool Shiyo,
    int KeiryoKeta,
    string BinKigo = "");

/// <summary>
/// 骨材の値を1つにまとめて出す（セルを結合する）範囲。細骨材・粗骨材ごとに1つ
/// </summary>
/// <param name="Kaishi">結合する最初の列（印字する列 TanniryoKekka.HyojiRetsu の添字）</param>
/// <param name="Su">結合する列の数</param>
/// <param name="KeiRetsu">結合したセルに出す値の列（15列の中の計の列の位置）</param>
public sealed record TanniryoKetsugo(int Kaishi, int Su, int KeiRetsu);

/// <summary>
/// バッチごとの行（表面水率、設定値、計量値）
/// </summary>
/// <param name="BatchNo">バッチ数（その伝票の中の番号）</param>
/// <param name="NeriRyo">練量（m³）</param>
/// <param name="Atai">15列の値。値がない所は null</param>
public sealed record TanniryoBatchGyo(int BatchNo, decimal? NeriRyo, IReadOnlyList<decimal?> Atai);

/// <summary>
/// 帳票の行の種類（印字行 TanniryoInjiGyo の判別に使う）。上から順の並び
/// </summary>
public enum TanniryoGyoShubetsu
{
    // ---- 順算（配合計画値 → 設定値）----
    /// <summary>配合計画値〔単位量〕</summary>
    HaigoKeikakuChi,
    /// <summary>出荷指示配合値</summary>
    ShukkaShijiChi,
    /// <summary>容積保証（出荷指示配合値 × 容積割増。バッチごと）</summary>
    YosekiHosho,
    /// <summary>丸め（容積保証を計量値の桁に丸めた値。バッチごと）</summary>
    Marume,
    /// <summary>表面水補正（%）。骨材の表面水率（バッチごと）</summary>
    HyomensuiRitsu,
    /// <summary>表面水補正値（補正する量。骨材はプラス、水はマイナス。バッチごと）</summary>
    HyomensuiHoseiChi,
    /// <summary>表面水補正（骨材は表面水を足し、水は骨材の表面水の合計を引く。バッチごと）</summary>
    HyomensuiHosei,
    /// <summary>容量変更（× 練量。バッチごと）</summary>
    YoryoHenko,
    /// <summary>設定値（容量変更を計量値の桁に丸めた値。バッチごと）</summary>
    SetteiChi,
    /// <summary>設定値単位量（設定値 ÷ 練量 ÷ 容積割増。バッチごと）</summary>
    SetteiTanni,

    // ---- 判定 ----
    /// <summary>設定値の単位量〔A〕（骨材は区分ごとに結合）</summary>
    TanniA,
    /// <summary>計量値（バッチごと）</summary>
    KeiryoChi,
    /// <summary>運搬車1台分計量値計</summary>
    KeiryoKei,
    /// <summary>運搬車1台平均単位量〔B〕（骨材は区分ごとに結合）</summary>
    TanniB,
    /// <summary>差（B－A）÷A×100</summary>
    Sa,
    /// <summary>合否判定基準（「合否判定基準を印字する」がオフなら印字しない）</summary>
    HanteiKijun,
    /// <summary>合否判定</summary>
    Hantei,

    // ---- 逆算（計量値 → 逆算した配合値）----
    /// <summary>容量変更（計量値 ÷ 練量。バッチごと）</summary>
    GyakuYoryoHenko,
    /// <summary>表面水補正値（補正する量。骨材はマイナス、水はプラス。バッチごと）</summary>
    GyakuHyomensuiHoseiChi,
    /// <summary>表面水補正（骨材から表面水を除き、水に戻す。バッチごと）</summary>
    GyakuHyomensuiHosei,
    /// <summary>丸め（表面水補正の後の値を計量値の桁に丸めた値。バッチごと）</summary>
    GyakuMarume,
    /// <summary>容積保証（丸めた値 ÷ 容積割増。バッチごと）</summary>
    GyakuYosekiHosho,
    /// <summary>丸め（容積保証を計量値の桁に丸めた値。バッチごと）</summary>
    GyakuMarume2,
    /// <summary>逆算した配合値〔単位量〕</summary>
    GyakusanHaigoChi,
}

/// <summary>
/// 帳票にそのまま印字する1行（文字列にした、印字する列 TanniryoKekka.HyojiRetsu の値）
/// </summary>
/// <param name="Shubetsu">行の種類</param>
/// <param name="Daimidashi">見出し（例: 「容量変更」「設定値の単位量〔A〕」）。バッチごとの行は全部のバッチの行に同じ見出しを持つ</param>
/// <param name="Shomidashi">見出しの右に添える文字（容量変更の「(2.00m3)」）。ない行は空文字</param>
/// <param name="BatchNo">バッチごとの行ならバッチ数（その伝票の中の番号）、それ以外は null</param>
/// <param name="Atai">印字する列ごとの印字文字列。空欄は null。結合する行は、結合する範囲の最初の列だけに値を入れる</param>
/// <param name="Tanni">単位（「kg/m3」「kg」「%」。ない行は空文字）</param>
/// <param name="IsKetsugo">骨材を区分ごとに結合する行（〔A〕〔B〕、差、合否判定基準、合否判定）なら true</param>
public sealed record TanniryoInjiGyo(
    TanniryoGyoShubetsu Shubetsu,
    string Daimidashi,
    string Shomidashi,
    int? BatchNo,
    IReadOnlyList<string?> Atai,
    string Tanni = "",
    bool IsKetsugo = false);

/// <summary>
/// 計算結果（1出荷分）。
/// 数値のプロパティはすべて15列（TanniryoCalc.RETSU_SU）の配列で、値がない所は null（0 と区別する）。
/// 列の位置は TanniryoCalc.GetBinRetsu（配合ごとに、材料区分の中で使うビンをビン番号の順に詰める）、計の列は TanniryoCalc.RETSU_SAIKOTSUZAI_KEI / RETSU_SOKOTSUZAI_KEI。
/// 帳票に出すのは使っている材料の列だけ（HyojiRetsu）。印字用の文字列がほしいときは ToInjiGyo を使う
/// </summary>
public sealed class TanniryoKekka
{
    /// <summary>ヘッダー情報</summary>
    public required TanniryoHeader Header { get; init; }

    /// <summary>15列の列情報（見出し、桁、使用有無）</summary>
    public required IReadOnlyList<TanniryoRetsuJoho> Retsu { get; init; }

    /// <summary>バッチごとの計量時刻（バッチ数の小さい順。ない所は空文字）</summary>
    public IReadOnlyList<string> BatchJikoku { get; init; } = Array.Empty<string>();

    // ---- 順算 ----

    /// <summary>配合計画値〔単位量〕</summary>
    public required IReadOnlyList<decimal?> HaigoKeikakuChi { get; init; }

    /// <summary>出荷指示配合値（指示がないビンは配合計画値）</summary>
    public required IReadOnlyList<decimal?> ShukkaShijiChi { get; init; }

    /// <summary>容積保証（出荷指示配合値 × 容積割増。丸める前。バッチによらず同じ値）</summary>
    public required IReadOnlyList<decimal?> YosekiHosho { get; init; }

    /// <summary>丸め（容積保証を KEIRYO_KETA に丸めた値。バッチによらず同じ値）</summary>
    public required IReadOnlyList<decimal?> JunsanMarume { get; init; }

    /// <summary>骨材の表面水率（%。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> HyomensuiRitsu { get; init; }

    /// <summary>表面水補正値（骨材 ＝ 丸め × 表面水率 ÷ 100、水 ＝ −骨材の表面水補正値の合計。骨材と水だけ。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> HyomensuiHoseiChi { get; init; }

    /// <summary>表面水補正（丸め ＋ 表面水補正値。骨材と水だけ。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> HyomensuiHosei { get; init; }

    /// <summary>容量変更（表面水補正（ない列は丸め）× 練量。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> YoryoHenko { get; init; }

    /// <summary>設定値の行に出す値（容量変更を KEIRYO_KETA に丸めた値。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> JunsanSetteiChi { get; init; }

    /// <summary>設定値単位量（設定値 ÷ 練量 ÷ 容積割増。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> SetteiTanni { get; init; }

    // ---- 判定 ----

    /// <summary>動荷重の設定値（T_DOKAJU.SETTEI_CHI。バッチごと）。〔A〕はこの値から出す</summary>
    public required IReadOnlyList<TanniryoBatchGyo> SetteiChi { get; init; }

    /// <summary>設定値の単位量〔A〕（小数桁は KEIRYO_KETA ＋1。計の列は丸めた後の各骨材の合計）</summary>
    public required IReadOnlyList<decimal?> TanniA { get; init; }

    /// <summary>計量値（バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> KeiryoChi { get; init; }

    /// <summary>運搬車1台分計量値計</summary>
    public required IReadOnlyList<decimal?> KeiryoKei { get; init; }

    /// <summary>運搬車1台平均単位量〔B〕（小数桁は KEIRYO_KETA ＋1。計の列は丸めた後の各骨材の合計）</summary>
    public required IReadOnlyList<decimal?> TanniB { get; init; }

    /// <summary>差（%）。丸めた後の値</summary>
    public required IReadOnlyList<decimal?> Sa { get; init; }

    /// <summary>合否判定基準（±%）。差を計算した列だけ</summary>
    public required IReadOnlyList<decimal?> HanteiKijun { get; init; }

    /// <summary>合否判定。true 合格、false 不合格、null 判定なし</summary>
    public required IReadOnlyList<bool?> Gohi { get; init; }

    // ---- 逆算 ----

    /// <summary>容量変更（計量値 ÷ 練量。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> GyakuYoryoHenko { get; init; }

    /// <summary>表面水補正値（骨材は除く表面水でマイナス、水は除いた分の合計でプラス。骨材と水だけ。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> GyakuHyomensuiHoseiChi { get; init; }

    /// <summary>表面水補正（容量変更 ＋ 表面水補正値。骨材と水だけ。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> GyakuHyomensuiHosei { get; init; }

    /// <summary>丸め（表面水補正の後の値（ない列は容量変更）を KEIRYO_KETA に丸めた値。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> GyakuMarume { get; init; }

    /// <summary>容積保証（丸めた値 ÷ 容積割増。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> GyakuYosekiHosho { get; init; }

    /// <summary>丸め（容積保証を KEIRYO_KETA に丸めた値。バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> GyakuMarume2 { get; init; }

    /// <summary>逆算した配合値〔単位量〕（2つ目の丸めの値を練量で重み付けした平均を KEIRYO_KETA に丸めた値）</summary>
    public required IReadOnlyList<decimal?> GyakusanHaigoChi { get; init; }

    /// <summary>差（%）の小数桁</summary>
    public required int GosaInjiKeta { get; init; }

    /// <summary>
    /// 警告（動荷重に値があるのに帳票に出していないビン。区分の列に入りきらないビン、計量ビンマスタで未使用のビン、計量ビンマスタにないビン）。ない時は空。
    /// 計算は止めない（そのビンの値は計の列にも入れない）。プレビューを開くときにメッセージで知らせる
    /// </summary>
    public IReadOnlyList<string> Keikoku { get; init; } = Array.Empty<string>();

    /// <summary>帳票に出す列（使っている材料の列だけ。計の列は出さない）。並びは15列の順</summary>
    public IReadOnlyList<TanniryoRetsuJoho> HyojiRetsu => Retsu.Where(r => r.Shiyo && !r.IsKei).ToList();

    /// <summary>骨材の値を区分ごとに1つにまとめて出す範囲（細骨材・粗骨材のうち使っている区分だけ）</summary>
    public IReadOnlyList<TanniryoKetsugo> KetsugoHani => TanniryoCalc.MakeKetsugoHani(HyojiRetsu);

    /// <summary>
    /// 帳票の上から順に、印字用の文字列にした行を返す（列は HyojiRetsu）。
    /// 丸めの行などの桁は列ごとの KEIRYO_KETA（〔A〕〔B〕・設定値単位量は KEIRYO_KETA ＋1）、途中の値（×容積割増、×練量、÷練量など）は小数4桁、
    /// 差は「+1%」「0%」「-1%」、基準は「±1%」、判定は「合格」「不合格」
    /// </summary>
    public IReadOnlyList<TanniryoInjiGyo> ToInjiGyo()
    {
        return TanniryoCalc.MakeInjiGyo(this);
    }
}
