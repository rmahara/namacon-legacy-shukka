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
/// <param name="KeiryoKeta">設定値・計量値・配合計画値の小数桁</param>
/// <param name="TanniKeta">単位量（A、B、戻し量、戻し後）の小数桁</param>
/// <param name="Shiyo">true: 使用、false: 未使用（帳票の列に入れない）</param>
public sealed record BinJoho(int BinNo, int ZairyoKbn, string ZairyoMei, int KeiryoKeta, int TanniKeta, bool Shiyo);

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
/// <param name="KongoHiritsu">混合比率（%）。全部の材料で、配合情報で配合ごと・ビンごとに入力した比率。帳票では表示だけに使う</param>
public sealed record HaigoTanniJoho(int BinNo, decimal? TanniRyo, decimal? KongoHiritsu);

/// <summary>
/// 動荷重1行分（T_DOKAJU の1行。1バッチ×1ビン）
/// </summary>
/// <param name="BatchNo">バッチ数（T_DOKAJU.BATCH_NO。その伝票の中の番号。1〜）</param>
/// <param name="BinNo">ビン番号</param>
/// <param name="NeriRyo">そのバッチの練量（m³）</param>
/// <param name="SetteiChi">設定値</param>
/// <param name="KeiryoChi">計量値</param>
/// <param name="HyomensuiRitsu">表面水率（%）。骨材のみ</param>
public sealed record DokajuJoho(int BatchNo, int BinNo, decimal? NeriRyo, decimal? SetteiChi, decimal? KeiryoChi, decimal? HyomensuiRitsu);

/// <summary>
/// 帳票ヘッダーの情報（1出荷分）
/// </summary>
/// <param name="ShukkaBi">出荷日付（yyyy-MM-dd）</param>
/// <param name="ShukkaNo">出荷No</param>
/// <param name="SekoshaMei">施工者名</param>
/// <param name="GenbaMei">現場名</param>
/// <param name="HaigoNo">配合番号</param>
/// <param name="Yobikata">呼び方</param>
/// <param name="ShaBan">車番</param>
/// <param name="SeizoRyo">製造量（m³）</param>
/// <param name="RuikeiDaisu">累計台数</param>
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
    decimal? YosekiWarimashi);

/// <summary>
/// 計算の入力（1出荷分）。DB なしで組み立てればテストできる
/// </summary>
/// <param name="Header">ヘッダー情報（製造量と容積割増を計算に使う）</param>
/// <param name="Bins">計量ビン（M_BIN）</param>
/// <param name="HaigoTanni">配合表単位量（M_HAIGO_TANNI。その出荷の配合番号の分）</param>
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
/// <param name="KeiryoKeta">設定値・計量値・配合計画値の小数桁</param>
/// <param name="TanniKeta">単位量（A、B、戻し量、戻し後）の小数桁</param>
public sealed record TanniryoRetsuJoho(
    int Index,
    int? BinNo,
    int ZairyoKbn,
    string Midashi,
    bool IsKei,
    bool Shiyo,
    int KeiryoKeta,
    int TanniKeta);

/// <summary>
/// バッチごとの行（表面水率、設定値、計量値）
/// </summary>
/// <param name="BatchNo">バッチ数（その伝票の中の番号）</param>
/// <param name="NeriRyo">練量（m³）</param>
/// <param name="Atai">15列の値。値がない所は null</param>
public sealed record TanniryoBatchGyo(int BatchNo, decimal? NeriRyo, IReadOnlyList<decimal?> Atai);

/// <summary>
/// 帳票の行の種類（印字行 TanniryoInjiGyo の判別に使う）
/// </summary>
public enum TanniryoGyoShubetsu
{
    /// <summary>混合比率（全部の材料）</summary>
    KongoHiritsu,
    /// <summary>配合計画値（単位量）</summary>
    HaigoKeikakuChi,
    /// <summary>骨材の表面水率（バッチごと）</summary>
    HyomensuiRitsu,
    /// <summary>骨材の表面水率（平均値）</summary>
    HyomensuiRitsuHeikin,
    /// <summary>設定値（バッチごと）</summary>
    SetteiChi,
    /// <summary>設定計</summary>
    SetteiKei,
    /// <summary>設定値の単位量〔A〕</summary>
    TanniA,
    /// <summary>計量値（バッチごと）</summary>
    KeiryoChi,
    /// <summary>計量値計</summary>
    KeiryoKei,
    /// <summary>運搬車1台分平均単位量〔B〕</summary>
    TanniB,
    /// <summary>許容差: 差</summary>
    Sa,
    /// <summary>許容差: 合否判定基準（「合否判定基準を印字する」がオフなら印字しない）</summary>
    HanteiKijun,
    /// <summary>許容差: 合否の判定</summary>
    Hantei,
    /// <summary>骨材の表面水戻し量</summary>
    ModoshiRyo,
    /// <summary>骨材の表面水戻し後</summary>
    ModoshiGo,
    /// <summary>逆算後運搬車1台当り単位量</summary>
    GyakusanGo,
}

/// <summary>
/// 帳票にそのまま印字する1行（文字列にした15列）
/// </summary>
/// <param name="Shubetsu">行の種類</param>
/// <param name="Daimidashi">大見出し（例: 「設定値」「許容差 (B-A)÷A×100」）。同じ大見出しの行が続く</param>
/// <param name="Shomidashi">小見出し（例: 「1バッチ目 練量 2.25」「平均値」「差」）。ない行は空文字</param>
/// <param name="BatchNo">バッチごとの行ならバッチ数（その伝票の中の番号。小見出しの「nバッチ目」の n）、それ以外は null</param>
/// <param name="Atai">15列の印字文字列。空欄は null</param>
public sealed record TanniryoInjiGyo(
    TanniryoGyoShubetsu Shubetsu,
    string Daimidashi,
    string Shomidashi,
    int? BatchNo,
    IReadOnlyList<string?> Atai);

/// <summary>
/// 計算結果（1出荷分＝帳票1ページ分）。
/// 数値のプロパティはすべて15列（TanniryoCalc.RETSU_SU）の配列で、値がない所は null（0 と区別する）。
/// 列の位置は TanniryoCalc.GetBinRetsu（配合ごとに、材料区分の中で使うビンをビン番号の順に詰める）、計の列は TanniryoCalc.RETSU_SAIKOTSUZAI_KEI / RETSU_SOKOTSUZAI_KEI。
/// 印字用の文字列がほしいときは ToInjiGyo を使う
/// </summary>
public sealed class TanniryoKekka
{
    /// <summary>ヘッダー情報</summary>
    public required TanniryoHeader Header { get; init; }

    /// <summary>15列の列情報（見出し、桁、使用有無）</summary>
    public required IReadOnlyList<TanniryoRetsuJoho> Retsu { get; init; }

    /// <summary>1. 混合比率（%）。全部の材料の列に、配合情報で入力した比率を出す</summary>
    public required IReadOnlyList<decimal?> KongoHiritsu { get; init; }

    /// <summary>2. 配合計画値（単位量）</summary>
    public required IReadOnlyList<decimal?> HaigoKeikakuChi { get; init; }

    /// <summary>3. 骨材の表面水率（バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> HyomensuiRitsu { get; init; }

    /// <summary>3. 骨材の表面水率の平均値（小数1桁）</summary>
    public required IReadOnlyList<decimal?> HyomensuiRitsuHeikin { get; init; }

    /// <summary>4. 設定値（バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> SetteiChi { get; init; }

    /// <summary>5. 設定計</summary>
    public required IReadOnlyList<decimal?> SetteiKei { get; init; }

    /// <summary>6. 設定値の単位量〔A〕（計の列は丸めた後の各骨材の合計）</summary>
    public required IReadOnlyList<decimal?> TanniA { get; init; }

    /// <summary>7. 計量値（バッチごと）</summary>
    public required IReadOnlyList<TanniryoBatchGyo> KeiryoChi { get; init; }

    /// <summary>8. 計量値計</summary>
    public required IReadOnlyList<decimal?> KeiryoKei { get; init; }

    /// <summary>9. 運搬車1台分平均単位量〔B〕（計の列は丸めた後の各骨材の合計）</summary>
    public required IReadOnlyList<decimal?> TanniB { get; init; }

    /// <summary>10. 許容差の差（%）。丸めた後の値</summary>
    public required IReadOnlyList<decimal?> Sa { get; init; }

    /// <summary>10. 合否判定基準（±%）。差を計算した列だけ</summary>
    public required IReadOnlyList<decimal?> HanteiKijun { get; init; }

    /// <summary>10. 合否の判定。true 合格、false 不合格、null 判定なし</summary>
    public required IReadOnlyList<bool?> Gohi { get; init; }

    /// <summary>11. 骨材の表面水戻し量（骨材は負、水は正）</summary>
    public required IReadOnlyList<decimal?> ModoshiRyo { get; init; }

    /// <summary>12. 骨材の表面水戻し後</summary>
    public required IReadOnlyList<decimal?> ModoshiGo { get; init; }

    /// <summary>13. 逆算後運搬車1台当り単位量（表面水戻し後と同じ値）</summary>
    public required IReadOnlyList<decimal?> GyakusanGo { get; init; }

    /// <summary>差（%）の小数桁</summary>
    public required int GosaInjiKeta { get; init; }

    /// <summary>
    /// 警告（動荷重に値があるのに帳票に出していないビン。区分の列に入りきらないビンと、計量ビンマスタで未使用のビン）。ない時は空。
    /// 計算は止めない（そのビンの値は計の列にも入れない）。プレビューを開くときにメッセージで知らせる
    /// </summary>
    public IReadOnlyList<string> Keikoku { get; init; } = Array.Empty<string>();

    /// <summary>1件でも不合格があれば true</summary>
    public bool HasFugokaku => Gohi.Any(g => g == false);

    /// <summary>
    /// 帳票の上から順に、印字用の文字列にした行を返す。
    /// 桁は列ごとの KEIRYO_KETA / TANNI_KETA、差は「+1%」「0%」「-1%」、基準は「±1%」、判定は「合格」「不合格」
    /// </summary>
    public IReadOnlyList<TanniryoInjiGyo> ToInjiGyo()
    {
        return TanniryoCalc.MakeInjiGyo(this);
    }
}
