using LegacyShukka.Common;

namespace LegacyShukka.Report;

/// <summary>
/// 計量印字記録の順算（出荷指示配合値 → 設定値）と逆算（計量値 → 逆算した配合値）。
/// 途中の値（× 容積割増、× 練量、÷ 練量など）は丸めずに持ち、丸めの行だけ KEIRYO_KETA に丸める（四捨五入）。
/// 表面水補正値は補正する量（表面水補正 − 補正する前の値）
/// </summary>
public static partial class TanniryoCalc
{
    /// <summary>順算の結果（15列）</summary>
    private sealed record JunsanKekka(
        decimal?[] YosekiHosho,
        decimal?[] Marume,
        IReadOnlyList<TanniryoBatchGyo> HyomensuiHoseiChi,
        IReadOnlyList<TanniryoBatchGyo> HyomensuiHosei,
        IReadOnlyList<TanniryoBatchGyo> YoryoHenko,
        IReadOnlyList<TanniryoBatchGyo> SetteiChi,
        IReadOnlyList<TanniryoBatchGyo> SetteiTanni);

    /// <summary>逆算の結果（15列）</summary>
    private sealed record GyakusanKekka(
        IReadOnlyList<TanniryoBatchGyo> YoryoHenko,
        IReadOnlyList<TanniryoBatchGyo> HyomensuiHoseiChi,
        IReadOnlyList<TanniryoBatchGyo> HyomensuiHosei,
        IReadOnlyList<TanniryoBatchGyo> Marume,
        IReadOnlyList<TanniryoBatchGyo> YosekiHosho,
        IReadOnlyList<TanniryoBatchGyo> Marume2,
        decimal?[] HaigoChi);

    /// <summary>計算に使う列（使用中で計の列でない列）</summary>
    private static IEnumerable<TanniryoRetsuJoho> KeisanRetsu(IReadOnlyList<TanniryoRetsuJoho> retsu)
    {
        return retsu.Where(r => !r.IsKei && r.Shiyo);
    }

    /// <summary>
    /// 表面水補正値 ＝ 表面水補正 − 補正する前の値（順算は丸め、逆算は容量変更）。表面水補正がない列は空欄
    /// </summary>
    private static decimal?[] HoseiChi(decimal?[] hosei, IReadOnlyList<decimal?> mae)
    {
        return hosei.Select((h, i) => h - mae[i]).ToArray();
    }

    /// <summary>練量が使える値（正の数）なら返す</summary>
    private static decimal? Neri(TanniryoBatchGyo b)
    {
        return b.NeriRyo is decimal n && n > 0m ? n : null;
    }

    // ============================================================
    // 順算
    // ============================================================

    /// <summary>
    /// 順算。容積保証 ＝ 出荷指示配合値 × 容積割増、丸め（容積保証）、表面水補正値、
    /// 表面水補正 ＝ 丸め ＋ 表面水補正値、容量変更 ＝（表面水補正、ない列は丸め）× 練量、設定値 ＝ 丸め（容量変更）、
    /// 設定値単位量 ＝ 設定値 ÷ 練量 ÷ 容積割増
    /// </summary>
    /// <param name="retsu">15列の列情報</param>
    /// <param name="shiji">出荷指示配合値（15列）</param>
    /// <param name="hyomensui">表面水率のバッチの行（練量もここから使う）</param>
    /// <param name="warimashi">容積割増。正の数でなければ null（順算はすべて空欄）</param>
    private static JunsanKekka Junsan(IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] shiji,
        IReadOnlyList<TanniryoBatchGyo> hyomensui, decimal? warimashi)
    {
        var yoseki = new decimal?[RETSU_SU];
        var sosaban = new decimal?[RETSU_SU];
        foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu))
        {
            if (shiji[r.Index] is decimal s && warimashi is decimal w)
            {
                yoseki[r.Index] = s * w;
                sosaban[r.Index] = Marume.Round(s * w, r.KeiryoKeta);
            }
        }

        var hoseiChi = new List<TanniryoBatchGyo>();
        var hosei = new List<TanniryoBatchGyo>();
        var yoryo = new List<TanniryoBatchGyo>();
        var settei = new List<TanniryoBatchGyo>();
        var setteiTanni = new List<TanniryoBatchGyo>();
        foreach (TanniryoBatchGyo b in hyomensui)
        {
            decimal?[] h = HyomensuiHosei(retsu, sosaban, b.Atai);
            decimal?[] y = new decimal?[RETSU_SU];
            decimal?[] st = new decimal?[RETSU_SU];
            decimal?[] tn = new decimal?[RETSU_SU];
            foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu))
            {
                if ((h[r.Index] ?? sosaban[r.Index]) is not decimal moto || Neri(b) is not decimal n)
                {
                    continue;
                }
                y[r.Index] = moto * n;
                st[r.Index] = Marume.Round(moto * n, r.KeiryoKeta);
                tn[r.Index] = st[r.Index] / n / warimashi;
            }
            hoseiChi.Add(b with { Atai = HoseiChi(h, sosaban) });
            hosei.Add(b with { Atai = h });
            yoryo.Add(b with { Atai = y });
            settei.Add(b with { Atai = st });
            setteiTanni.Add(b with { Atai = tn });
        }
        return new JunsanKekka(yoseki, sosaban, hoseiChi, hosei, yoryo, settei, setteiTanni);
    }

    /// <summary>
    /// 順算の表面水補正（1バッチ分）。骨材 ＝ 丸め ×（1 ＋ 表面水率 ÷ 100）、
    /// 水 ＝ 丸め − 骨材の表面水（丸め × 表面水率 ÷ 100）の合計。
    /// 表面水率が空欄の骨材は 0% とする。セメント・混和材・混和剤は空欄（容量変更は丸めから）
    /// </summary>
    private static decimal?[] HyomensuiHosei(IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] sosaban, IReadOnlyList<decimal?> ritsu)
    {
        var hosei = new decimal?[RETSU_SU];
        decimal hyomensuiKei = 0m;
        foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu).Where(r => ZairyoKbn.IsKotsuzai(r.ZairyoKbn)))
        {
            if (sosaban[r.Index] is decimal s)
            {
                decimal h = ritsu[r.Index] ?? 0m;
                hosei[r.Index] = s * (1m + h / 100m);
                hyomensuiKei += s * h / 100m;
            }
        }
        foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu).Where(r => r.ZairyoKbn == ZairyoKbn.MIZU))
        {
            if (sosaban[r.Index] is decimal s)
            {
                hosei[r.Index] = s - hyomensuiKei;
            }
        }
        return hosei;
    }

    // ============================================================
    // 逆算
    // ============================================================

    /// <summary>
    /// 逆算。容量変更 ＝ 計量値 ÷ 練量、表面水補正値、表面水補正 ＝ 容量変更 ＋ 表面水補正値、丸め、容積保証 ＝ 丸めた値 ÷ 容積割増、丸め、
    /// 逆算した配合値 ＝ 丸め（2つ目の丸めの値を練量で重み付けした平均）
    /// </summary>
    /// <param name="retsu">15列の列情報</param>
    /// <param name="keiryo">計量値のバッチの行</param>
    /// <param name="hyomensui">表面水率のバッチの行（計量値の行と同じバッチの並び）</param>
    /// <param name="warimashi">容積割増。正の数でなければ null（容積保証から後は空欄）</param>
    private static GyakusanKekka Gyakusan(IReadOnlyList<TanniryoRetsuJoho> retsu, IReadOnlyList<TanniryoBatchGyo> keiryo,
        IReadOnlyList<TanniryoBatchGyo> hyomensui, decimal? warimashi)
    {
        var yoryo = new List<TanniryoBatchGyo>();
        var hoseiChi = new List<TanniryoBatchGyo>();
        var hosei = new List<TanniryoBatchGyo>();
        var marume = new List<TanniryoBatchGyo>();
        var yoseki = new List<TanniryoBatchGyo>();
        var marume2 = new List<TanniryoBatchGyo>();
        foreach (TanniryoBatchGyo b in keiryo)
        {
            decimal?[] y = new decimal?[RETSU_SU];
            if (Neri(b) is decimal n)
            {
                foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu))
                {
                    y[r.Index] = b.Atai[r.Index] / n;
                }
            }
            IReadOnlyList<decimal?> ritsu = hyomensui.First(g => g.BatchNo == b.BatchNo).Atai;
            decimal?[] h = GyakuHyomensuiHosei(retsu, y, ritsu);
            decimal?[] m = new decimal?[RETSU_SU];
            decimal?[] ys = new decimal?[RETSU_SU];
            decimal?[] m2 = new decimal?[RETSU_SU];
            foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu))
            {
                m[r.Index] = Marume.Round(h[r.Index] ?? y[r.Index], r.KeiryoKeta);
                ys[r.Index] = m[r.Index] / warimashi;
                m2[r.Index] = Marume.Round(ys[r.Index], r.KeiryoKeta);
            }
            yoryo.Add(b with { Atai = y });
            hoseiChi.Add(b with { Atai = HoseiChi(h, y) });
            hosei.Add(b with { Atai = h });
            marume.Add(b with { Atai = m });
            yoseki.Add(b with { Atai = ys });
            marume2.Add(b with { Atai = m2 });
        }
        return new GyakusanKekka(yoryo, hoseiChi, hosei, marume, yoseki, marume2, GyakusanHaigo(retsu, marume2));
    }

    /// <summary>
    /// 逆算の表面水補正（1バッチ分）。骨材 ＝ 容量変更 ÷（1 ＋ 表面水率 ÷ 100）、
    /// 水 ＝ 容量変更 ＋ 骨材から除いた表面水（容量変更 − 表面水補正）の合計。表面水率が空欄の骨材は 0% とする
    /// </summary>
    private static decimal?[] GyakuHyomensuiHosei(IReadOnlyList<TanniryoRetsuJoho> retsu, decimal?[] yoryo, IReadOnlyList<decimal?> ritsu)
    {
        var hosei = new decimal?[RETSU_SU];
        decimal modoshi = 0m;
        foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu).Where(r => ZairyoKbn.IsKotsuzai(r.ZairyoKbn)))
        {
            if (yoryo[r.Index] is decimal y)
            {
                decimal kotsuzai = y / (1m + (ritsu[r.Index] ?? 0m) / 100m);
                hosei[r.Index] = kotsuzai;
                modoshi += y - kotsuzai;
            }
        }
        foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu).Where(r => r.ZairyoKbn == ZairyoKbn.MIZU))
        {
            if (yoryo[r.Index] is decimal y)
            {
                hosei[r.Index] = y + modoshi;
            }
        }
        return hosei;
    }

    /// <summary>
    /// 逆算した配合値 ＝ 丸め（Σ（2つ目の丸めの値 × 練量）÷ Σ 練量、KEIRYO_KETA）。値のあるバッチだけで計算する
    /// </summary>
    private static decimal?[] GyakusanHaigo(IReadOnlyList<TanniryoRetsuJoho> retsu, IReadOnlyList<TanniryoBatchGyo> marume2)
    {
        var haigo = new decimal?[RETSU_SU];
        foreach (TanniryoRetsuJoho r in KeisanRetsu(retsu))
        {
            var atai = marume2.Where(b => b.Atai[r.Index] != null && Neri(b) != null)
                .Select(b => (Atai: b.Atai[r.Index]!.Value, Neri: Neri(b)!.Value)).ToList();
            if (atai.Count > 0)
            {
                haigo[r.Index] = Marume.Round(atai.Sum(a => a.Atai * a.Neri) / atai.Sum(a => a.Neri), r.KeiryoKeta);
            }
        }
        return haigo;
    }
}
