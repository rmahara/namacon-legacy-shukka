using System.Drawing;

namespace LegacyShukka.Report;

/// <summary>納入書の文字の種類（大きさが違う）</summary>
public enum NonyushoMojiShurui
{
    /// <summary>タイトル</summary>
    Title,
    /// <summary>宛先</summary>
    Atesaki,
    /// <summary>項目名（納入場所など）</summary>
    Komoku,
    /// <summary>小さい見出し（呼び方・配合表の列見出し）</summary>
    Midashi,
    /// <summary>値</summary>
    Atai,
}

/// <summary>
/// 納入書の枠1つ（または枠のない文字）
/// </summary>
/// <param name="Rect">位置（1/100 インチ）</param>
/// <param name="Moji">書く文字（空欄は ""）</param>
/// <param name="Shurui">文字の種類</param>
/// <param name="Yoko">横の寄せ</param>
/// <param name="IsWaku">true: 枠の罫線を引く</param>
public sealed record NonyushoSeru(RectangleF Rect, string Moji, NonyushoMojiShurui Shurui, StringAlignment Yoko, bool IsWaku);

/// <summary>
/// レディーミクストコンクリート納入書の紙面のレイアウト計算（A5 横、1伝票1ページ）。Graphics を使わないのでテストできる。
/// 単位はすべて 1/100 インチ（PrintDocument の既定の単位）、文字の大きさはポイント。
/// 紙面の並び（上から）: タイトル → 宛先と No.・納入年月日 → 表（製造会社名〜備考）→ 荷受職員認印・出荷係の枠
/// </summary>
public sealed class NonyushoLayout
{
    // ============================================================
    // 紙と余白
    // ============================================================

    /// <summary>A5 横の幅（210mm）</summary>
    public const float A5_YOKO_HABA = 827f;
    /// <summary>A5 横の高さ（148mm）</summary>
    public const float A5_YOKO_TAKASA = 583f;
    /// <summary>左右の余白（約 9mm）</summary>
    public const float YOHAKU_YOKO = 35f;
    /// <summary>上下の余白（約 8mm）</summary>
    public const float YOHAKU_TATE = 30f;
    /// <summary>枠の中の文字の左右の余白</summary>
    public const float SERU_YOHAKU = 3f;

    // ============================================================
    // 文字の大きさ（ポイント）
    // ============================================================

    public const float TITLE_FONT_SIZE = 14f;
    public const float ATESAKI_FONT_SIZE = 12f;
    public const float KOMOKU_FONT_SIZE = 8f;
    public const float MIDASHI_FONT_SIZE = 7f;
    public const float ATAI_FONT_SIZE = 9f;
    /// <summary>入りきらない文字を小さくするときの下限</summary>
    public const float FONT_SIZE_MIN = 5f;

    // ============================================================
    // 高さ
    // ============================================================

    public const float TITLE_TAKASA = 36f;
    /// <summary>右上の No.・納入年月日の1行の高さ</summary>
    public const float UE_GYO_TAKASA = 22f;
    /// <summary>タイトルと右上の枠の間</summary>
    public const float TITLE_ATO_SUKIMA = 4f;
    /// <summary>右上の枠と表の間</summary>
    public const float HYO_MAE_SUKIMA = 8f;
    /// <summary>表の1行の高さ</summary>
    public const float GYO_TAKASA = 28f;
    /// <summary>呼び方・配合表の見出しの行の高さ</summary>
    public const float MIDASHI_GYO_TAKASA = 22f;
    /// <summary>備考の行の高さ（2行書く）</summary>
    public const float BIKO_TAKASA = 40f;
    /// <summary>表と認印の枠の間</summary>
    public const float INKAN_MAE_SUKIMA = 10f;
    /// <summary>認印の枠の見出しの高さ</summary>
    public const float INKAN_MIDASHI_TAKASA = 18f;
    /// <summary>認印の枠の、印を押す所の高さ</summary>
    public const float INKAN_TAKASA = 50f;

    // ============================================================
    // 横
    // ============================================================

    /// <summary>表の左端の項目名の幅</summary>
    public const float KOMOKU_HABA = 120f;
    /// <summary>右上の No.・納入年月日の枠の幅（項目名と値）</summary>
    public const float UE_KOMOKU_HABA = 90f;
    public const float UE_ATAI_HABA = 170f;
    /// <summary>宛先と右上の枠の間</summary>
    public const float ATESAKI_SUKIMA = 20f;
    /// <summary>運搬車番号・納入容積の値の幅</summary>
    public const float ATAI_HABA = 150f;
    /// <summary>納入時刻・累計の項目名の幅</summary>
    public const float KOMOKU2_HABA = 90f;
    /// <summary>納入時刻の「発」「着」の幅</summary>
    public const float HATSU_CHAKU_HABA = 30f;
    /// <summary>納入時刻の発の時刻の幅</summary>
    public const float HATSU_JIKOKU_HABA = 90f;
    /// <summary>呼び方の5つの列の幅の割合（コンクリートの種類、呼び強度、スランプ、粗骨材の最大寸法、セメントの種類）</summary>
    public static readonly float[] YOBIKATA_WARIAI = { 150f, 100f, 100f, 137f, 150f };
    /// <summary>認印の枠1つの幅</summary>
    public const float INKAN_HABA = 110f;

    /// <summary>タイトル</summary>
    public const string TITLE = "レディーミクストコンクリート納入書";

    /// <summary>呼び方の列見出し</summary>
    private static readonly string[] YOBIKATA_MIDASHI =
    {
        "コンクリートの種類による記号", "呼び強度", "スランプ(cm)", "粗骨材の最大寸法(mm)", "セメントの種類による記号",
    };

    // ============================================================
    // 計算結果
    // ============================================================

    /// <summary>紙全体</summary>
    public RectangleF Kami { get; private init; }

    /// <summary>余白を除いた紙面</summary>
    public RectangleF Naka { get; private init; }

    /// <summary>表の外枠（太線で囲む）</summary>
    public RectangleF HyoRect { get; private init; }

    /// <summary>右上の No.・納入年月日の外枠（太線で囲む）</summary>
    public RectangleF UeRect { get; private init; }

    /// <summary>宛先の下線の Y と左右</summary>
    public RectangleF AtesakiRect { get; private init; }

    /// <summary>枠と文字（描く順）</summary>
    public IReadOnlyList<NonyushoSeru> Seru { get; private init; } = Array.Empty<NonyushoSeru>();

    private NonyushoLayout()
    {
    }

    /// <summary>
    /// 紙面のレイアウトを計算する。紙が A5 横より大きいときは左上の A5 横の範囲に収める
    /// </summary>
    /// <param name="kami">紙全体の矩形（1/100 インチ）</param>
    /// <param name="data">1伝票分の印字する文字列</param>
    public static NonyushoLayout Keisan(RectangleF kami, NonyushoData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var a5 = new RectangleF(kami.Left, kami.Top, Math.Min(kami.Width, A5_YOKO_HABA), Math.Min(kami.Height, A5_YOKO_TAKASA));
        var naka = RectangleF.FromLTRB(a5.Left + YOHAKU_YOKO, a5.Top + YOHAKU_TATE, a5.Right - YOHAKU_YOKO, a5.Bottom - YOHAKU_TATE);
        var seru = new List<NonyushoSeru>();

        // タイトル
        var titleRect = new RectangleF(naka.Left, naka.Top, naka.Width, TITLE_TAKASA);
        seru.Add(new NonyushoSeru(titleRect, TITLE, NonyushoMojiShurui.Title, StringAlignment.Center, false));

        // 右上: No.・納入年月日（2行の枠）。左: 宛先
        float ueTop = titleRect.Bottom + TITLE_ATO_SUKIMA;
        var ueRect = new RectangleF(naka.Right - UE_KOMOKU_HABA - UE_ATAI_HABA, ueTop, UE_KOMOKU_HABA + UE_ATAI_HABA, UE_GYO_TAKASA * 2);
        AddKomokuAtai(seru, ueRect.Left, ueTop, UE_GYO_TAKASA, UE_KOMOKU_HABA, ueRect.Right, "No.", data.DenpyoNo);
        AddKomokuAtai(seru, ueRect.Left, ueTop + UE_GYO_TAKASA, UE_GYO_TAKASA, UE_KOMOKU_HABA, ueRect.Right, "納入年月日", data.NonyuBi);
        var atesakiRect = RectangleF.FromLTRB(naka.Left, ueTop, ueRect.Left - ATESAKI_SUKIMA, ueRect.Bottom);
        seru.Add(new NonyushoSeru(atesakiRect, data.Atesaki, NonyushoMojiShurui.Atesaki, StringAlignment.Near, false));

        // 表
        float hyoTop = ueRect.Bottom + HYO_MAE_SUKIMA;
        float y = hyoTop;
        float right = naka.Right;
        float left = naka.Left;

        AddKomokuAtai(seru, left, y, GYO_TAKASA, KOMOKU_HABA, right, "製造会社名・工場名", JoinKaisha(data.KaishaMei, data.KojoMei));
        y += GYO_TAKASA;
        AddKomokuAtai(seru, left, y, GYO_TAKASA, KOMOKU_HABA, right, "納入場所", data.NonyuBasho);
        y += GYO_TAKASA;
        AddUnpanNonyuJikoku(seru, left, y, right, data);
        y += GYO_TAKASA;
        AddNonyuYoseki(seru, left, y, right, data);
        y += GYO_TAKASA;
        y = AddYobikata(seru, left, y, right, data);
        y = AddHaigoHyo(seru, left, y, right, data);
        AddHi(seru, left, y, right, data);
        y += GYO_TAKASA;
        AddBiko(seru, left, y, right, data);
        y += BIKO_TAKASA;
        var hyoRect = RectangleF.FromLTRB(left, hyoTop, right, y);

        // 荷受職員認印・出荷係（右下の空欄の枠）
        float inkanTop = hyoRect.Bottom + INKAN_MAE_SUKIMA;
        AddInkan(seru, right - INKAN_HABA * 2, inkanTop, "荷受職員認印");
        AddInkan(seru, right - INKAN_HABA, inkanTop, "出荷係");

        return new NonyushoLayout
        {
            Kami = kami,
            Naka = naka,
            HyoRect = hyoRect,
            UeRect = ueRect,
            AtesakiRect = atesakiRect,
            Seru = seru,
        };
    }

    /// <summary>文字の種類ごとの大きさ（ポイント）</summary>
    public static float GetFontSize(NonyushoMojiShurui shurui)
    {
        return shurui switch
        {
            NonyushoMojiShurui.Title => TITLE_FONT_SIZE,
            NonyushoMojiShurui.Atesaki => ATESAKI_FONT_SIZE,
            NonyushoMojiShurui.Komoku => KOMOKU_FONT_SIZE,
            NonyushoMojiShurui.Midashi => MIDASHI_FONT_SIZE,
            _ => ATAI_FONT_SIZE,
        };
    }

    /// <summary>
    /// 文字列の幅の見積り（1/100 インチ）。帳票のフォント（MS Gothic、等幅）は全角が文字の大きさと同じ幅、半角がその半分
    /// </summary>
    public static float MojiHabaMitsumori(string moji, float fontSize)
    {
        ArgumentNullException.ThrowIfNull(moji);
        float zenkaku = fontSize * 100f / 72f;
        return moji.Sum(c => IsHankaku(c) ? zenkaku / 2f : zenkaku);
    }

    private static bool IsHankaku(char c)
    {
        return c <= '~' || (c >= '｡' && c <= 'ﾟ');
    }

    // ============================================================
    // 行ごとの枠
    // ============================================================

    /// <summary>項目名の枠と、右端までの値の枠</summary>
    private static void AddKomokuAtai(List<NonyushoSeru> seru, float left, float top, float takasa, float komokuHaba, float right, string komoku, string atai)
    {
        seru.Add(Komoku(new RectangleF(left, top, komokuHaba, takasa), komoku));
        seru.Add(Atai(RectangleF.FromLTRB(left + komokuHaba, top, right, top + takasa), atai, StringAlignment.Near));
    }

    /// <summary>運搬車番号と納入時刻（発・着）</summary>
    private static void AddUnpanNonyuJikoku(List<NonyushoSeru> seru, float left, float y, float right, NonyushoData data)
    {
        float x = left;
        seru.Add(Komoku(new RectangleF(x, y, KOMOKU_HABA, GYO_TAKASA), "運搬車番号"));
        x += KOMOKU_HABA;
        seru.Add(Atai(new RectangleF(x, y, ATAI_HABA, GYO_TAKASA), data.ShaBan, StringAlignment.Near));
        x += ATAI_HABA;
        seru.Add(Komoku(new RectangleF(x, y, KOMOKU2_HABA, GYO_TAKASA), "納入時刻"));
        x += KOMOKU2_HABA;
        seru.Add(Komoku(new RectangleF(x, y, HATSU_CHAKU_HABA, GYO_TAKASA), "発", StringAlignment.Center));
        x += HATSU_CHAKU_HABA;
        seru.Add(Atai(new RectangleF(x, y, HATSU_JIKOKU_HABA, GYO_TAKASA), data.HatsuJikoku, StringAlignment.Center));
        x += HATSU_JIKOKU_HABA;
        seru.Add(Komoku(new RectangleF(x, y, HATSU_CHAKU_HABA, GYO_TAKASA), "着", StringAlignment.Center));
        x += HATSU_CHAKU_HABA;
        seru.Add(Atai(RectangleF.FromLTRB(x, y, right, y + GYO_TAKASA), data.ChakuJikoku, StringAlignment.Center));
    }

    /// <summary>納入容積と累計（m³）</summary>
    private static void AddNonyuYoseki(List<NonyushoSeru> seru, float left, float y, float right, NonyushoData data)
    {
        float x = left;
        seru.Add(Komoku(new RectangleF(x, y, KOMOKU_HABA, GYO_TAKASA), "納入容積"));
        x += KOMOKU_HABA;
        seru.Add(Atai(new RectangleF(x, y, ATAI_HABA, GYO_TAKASA), TsukeruTanni(data.NonyuYoseki), StringAlignment.Near));
        x += ATAI_HABA;
        seru.Add(Komoku(new RectangleF(x, y, KOMOKU2_HABA, GYO_TAKASA), "累計"));
        x += KOMOKU2_HABA;
        seru.Add(Atai(RectangleF.FromLTRB(x, y, right, y + GYO_TAKASA), TsukeruTanni(data.Ruikei), StringAlignment.Near));
    }

    /// <summary>呼び方（見出しと値の2段）。返り値は次の行の上端</summary>
    private static float AddYobikata(List<NonyushoSeru> seru, float left, float y, float right, NonyushoData data)
    {
        float takasa = MIDASHI_GYO_TAKASA + GYO_TAKASA;
        seru.Add(Komoku(new RectangleF(left, y, KOMOKU_HABA, takasa), "呼び方"));
        string[] atai = { data.YobikataKigo, data.YobiKyodo, data.Slump, data.SaidaiSunpo, data.CementKigo };
        float goukei = YOBIKATA_WARIAI.Sum();
        float haba = right - left - KOMOKU_HABA;
        float x = left + KOMOKU_HABA;
        for (int i = 0; i < YOBIKATA_WARIAI.Length; i++)
        {
            // 最後の列は右端まで（割合の足し算の誤差で右端からずれないように）
            float r = i == YOBIKATA_WARIAI.Length - 1 ? right : x + haba * YOBIKATA_WARIAI[i] / goukei;
            seru.Add(Midashi(RectangleF.FromLTRB(x, y, r, y + MIDASHI_GYO_TAKASA), YOBIKATA_MIDASHI[i]));
            seru.Add(Atai(RectangleF.FromLTRB(x, y + MIDASHI_GYO_TAKASA, r, y + takasa), atai[i], StringAlignment.Center));
            x = r;
        }
        return y + takasa;
    }

    /// <summary>配合表（kg/m³）。13列の見出しと配合計画値の2段。返り値は次の行の上端</summary>
    private static float AddHaigoHyo(List<NonyushoSeru> seru, float left, float y, float right, NonyushoData data)
    {
        float takasa = MIDASHI_GYO_TAKASA + GYO_TAKASA;
        seru.Add(Komoku(new RectangleF(left, y, KOMOKU_HABA, takasa), "配合表(kg/m³)"));
        int su = data.HaigoRetsu.Count;
        float haba = (right - left - KOMOKU_HABA) / Math.Max(1, su);
        for (int i = 0; i < su; i++)
        {
            float x = left + KOMOKU_HABA + haba * i;
            float r = i == su - 1 ? right : left + KOMOKU_HABA + haba * (i + 1);
            seru.Add(Midashi(RectangleF.FromLTRB(x, y, r, y + MIDASHI_GYO_TAKASA), data.HaigoRetsu[i].Midashi));
            seru.Add(Atai(RectangleF.FromLTRB(x, y + MIDASHI_GYO_TAKASA, r, y + takasa), data.HaigoRetsu[i].Atai, StringAlignment.Far));
        }
        return y + takasa;
    }

    /// <summary>水セメント比、水結合材比、細骨材率、スラッジ固形分率（項目名と値の4組）</summary>
    private static void AddHi(List<NonyushoSeru> seru, float left, float y, float right, NonyushoData data)
    {
        var kumi = new (string Komoku, string Atai)[]
        {
            ("水セメント比(%)", data.MizuCementHi),
            ("水結合材比(%)", data.MizuKetsugozaiHi),
            ("細骨材率(%)", data.SaikotsuzaiRitsu),
            ("スラッジ固形分率(%)", data.SludgeKokeibunRitsu),
        };
        float haba = (right - left) / kumi.Length;
        for (int i = 0; i < kumi.Length; i++)
        {
            float x = left + haba * i;
            float r = i == kumi.Length - 1 ? right : left + haba * (i + 1);
            seru.Add(Komoku(new RectangleF(x, y, KOMOKU_HABA, GYO_TAKASA), kumi[i].Komoku));
            seru.Add(Atai(RectangleF.FromLTRB(x + KOMOKU_HABA, y, r, y + GYO_TAKASA), kumi[i].Atai, StringAlignment.Far));
        }
    }

    /// <summary>備考（2行）</summary>
    private static void AddBiko(List<NonyushoSeru> seru, float left, float y, float right, NonyushoData data)
    {
        seru.Add(Komoku(new RectangleF(left, y, KOMOKU_HABA, BIKO_TAKASA), "備考"));
        seru.Add(new NonyushoSeru(RectangleF.FromLTRB(left + KOMOKU_HABA, y, right, y + BIKO_TAKASA), "", NonyushoMojiShurui.Atai, StringAlignment.Near, true));
        int gyoSu = Math.Max(1, data.Biko.Count);
        float gyoTakasa = BIKO_TAKASA / gyoSu;
        for (int i = 0; i < data.Biko.Count; i++)
        {
            var r = RectangleF.FromLTRB(left + KOMOKU_HABA, y + gyoTakasa * i, right, y + gyoTakasa * (i + 1));
            seru.Add(new NonyushoSeru(r, data.Biko[i], NonyushoMojiShurui.Atai, StringAlignment.Near, false));
        }
    }

    /// <summary>認印の枠（見出しと、印を押す空欄）</summary>
    private static void AddInkan(List<NonyushoSeru> seru, float left, float top, string midashi)
    {
        seru.Add(Komoku(new RectangleF(left, top, INKAN_HABA, INKAN_MIDASHI_TAKASA), midashi, StringAlignment.Center));
        seru.Add(Atai(new RectangleF(left, top + INKAN_MIDASHI_TAKASA, INKAN_HABA, INKAN_TAKASA), "", StringAlignment.Center));
    }

    // ============================================================
    // 補助
    // ============================================================

    private static NonyushoSeru Komoku(RectangleF r, string moji, StringAlignment yoko = StringAlignment.Near)
    {
        return new NonyushoSeru(r, moji, NonyushoMojiShurui.Komoku, yoko, true);
    }

    private static NonyushoSeru Midashi(RectangleF r, string moji)
    {
        return new NonyushoSeru(r, moji, NonyushoMojiShurui.Midashi, StringAlignment.Center, true);
    }

    private static NonyushoSeru Atai(RectangleF r, string moji, StringAlignment yoko)
    {
        return new NonyushoSeru(r, moji, NonyushoMojiShurui.Atai, yoko, true);
    }

    /// <summary>会社名と工場名を空白でつなぐ（どちらかが空欄ならもう一方だけ）</summary>
    private static string JoinKaisha(string kaishaMei, string kojoMei)
    {
        return string.Join("　", new[] { kaishaMei, kojoMei }.Where(s => !string.IsNullOrEmpty(s)));
    }

    /// <summary>値に単位（m³）を付ける。空欄は空欄のまま</summary>
    private static string TsukeruTanni(string atai)
    {
        return atai == "" ? "" : atai + " m³";
    }
}
