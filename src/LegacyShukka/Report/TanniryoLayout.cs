using System.Drawing;

namespace LegacyShukka.Report;

/// <summary>
/// 表の1行分の位置
/// </summary>
/// <param name="GyoNo">印字行の位置（0 始まり。印字行の一覧の添字）</param>
/// <param name="BlockNo">ブロックの番号（0 始まり）。同じ種類の行のまとまり（区切りは太い線）</param>
/// <param name="BlockNaiNo">ブロックの中での位置（0 始まり）</param>
/// <param name="PageNo">その伝票の中のページ（0 始まり）。行が1ページに入らないときは次のページに送る</param>
/// <param name="Top">上端</param>
/// <param name="Takasa">高さ</param>
public sealed record TanniryoGyoIchi(int GyoNo, int BlockNo, int BlockNaiNo, int PageNo, float Top, float Takasa)
{
    /// <summary>下端</summary>
    public float Bottom => Top + Takasa;
}

/// <summary>
/// 計量印字記録の紙面のレイアウト計算。Graphics を使わないのでテストできる。
/// 単位はすべて 1/100 インチ（PrintDocument の既定の単位）、文字の大きさはポイント。
/// A4 縦。紙面の並び（上から）: タイトル → ヘッダー（4行）→ 列見出し（材料の名前とビン記号の2段）→ 表の行。
/// 表の左は 材料（見出し）｜単位｜バッチ の欄、その右に使っている材料の列が並ぶ。
/// 行が多いときは行の高さと文字を TATE_BAIRITSU_MIN まで縮め、それでも入らないときはブロックの切れ目で次のページに送る
/// （1ページに入らないほど大きいブロックだけは、ブロックの途中で送る）
/// </summary>
public sealed class TanniryoLayout
{
    // ============================================================
    // 紙と余白
    // ============================================================

    /// <summary>A4 縦の幅（210mm）</summary>
    public const float A4_TATE_HABA = 827f;
    /// <summary>A4 縦の高さ（297mm）</summary>
    public const float A4_TATE_TAKASA = 1169f;
    /// <summary>左右の余白（約 10mm）</summary>
    public const float YOHAKU_YOKO = 40f;
    /// <summary>上下の余白（約 9mm）</summary>
    public const float YOHAKU_TATE = 35f;

    // ============================================================
    // 文字の大きさ（ポイント）
    // ============================================================

    /// <summary>タイトル</summary>
    public const float TITLE_FONT_SIZE = 14f;
    /// <summary>ヘッダー（出荷日付など）とページ・会社名</summary>
    public const float HEADER_FONT_SIZE = 9f;
    /// <summary>表（列見出し・見出し・値）の標準の大きさ。収まらないときは小さくする</summary>
    public const float HONBUN_FONT_SIZE = 8f;
    /// <summary>表の文字をこれより小さくしない</summary>
    public const float HONBUN_FONT_SIZE_MIN = 5f;

    // ============================================================
    // 高さ
    // ============================================================

    /// <summary>タイトルの帯（タイトル、ページ、会社名）</summary>
    public const float TITLE_TAKASA = 36f;
    /// <summary>ヘッダー1行の高さ</summary>
    public const float HEADER_GYO_TAKASA = 16f;
    /// <summary>ヘッダーの行数</summary>
    public const int HEADER_GYO_SU = 4;
    /// <summary>ヘッダーと表の間</summary>
    public const float HEADER_ATO_SUKIMA = 6f;
    /// <summary>列見出しの高さ（材料の名前とビン記号の2段）</summary>
    public const float MIDASHI_TAKASA = 30f;
    /// <summary>表の1行の標準の高さ</summary>
    public const float GYO_TAKASA = 13.5f;
    /// <summary>行が多いとき、行の高さと文字をこの割合まで縮める。これでも入らないときは次のページに送る</summary>
    public const float TATE_BAIRITSU_MIN = 0.8f;

    // ============================================================
    // 横
    // ============================================================

    /// <summary>材料（行の見出し）の欄の幅</summary>
    public const float ZAIRYO_HABA = 160f;
    /// <summary>単位の欄の幅</summary>
    public const float TANNI_HABA = 34f;
    /// <summary>バッチの欄の幅</summary>
    public const float BATCH_HABA = 18f;
    /// <summary>材料の列の幅の上限（列が少ないときに広げすぎない）</summary>
    public const float RETSU_HABA_MAX = 72f;
    /// <summary>セルの左右の余白</summary>
    public const float SERU_YOHAKU = 3f;

    // ============================================================
    // 計算式の説明（表の下。入らなければ次のページ）
    // ============================================================

    /// <summary>計算式の説明の文字の大きさ</summary>
    public const float SHIKI_FONT_SIZE = 7f;
    /// <summary>計算式の説明の1行の高さ</summary>
    public const float SHIKI_GYO_TAKASA = 11f;
    /// <summary>計算式の説明の見出し（「計算式」）の高さ</summary>
    public const float SHIKI_MIDASHI_TAKASA = 14f;
    /// <summary>表と計算式の説明の間</summary>
    public const float SHIKI_ATO_SUKIMA = 8f;
    /// <summary>計算式の説明を何列に分けて並べるか</summary>
    public const int SHIKI_RETSU_SU = 2;

    // ============================================================
    // 計算結果
    // ============================================================

    /// <summary>紙全体</summary>
    public RectangleF Kami { get; private init; }

    /// <summary>余白を除いた紙面</summary>
    public RectangleF Naka { get; private init; }

    /// <summary>タイトルの帯</summary>
    public RectangleF TitleRect { get; private init; }

    /// <summary>ヘッダー（4行）</summary>
    public RectangleF HeaderRect { get; private init; }

    /// <summary>列見出しの行（表の左端から右端まで）</summary>
    public RectangleF MidashiRect { get; private init; }

    /// <summary>単位の欄の左端</summary>
    public float TanniX { get; private init; }

    /// <summary>バッチの欄の左端</summary>
    public float BatchX { get; private init; }

    /// <summary>材料の列の左端（印字する列の順）</summary>
    public IReadOnlyList<float> RetsuX { get; private init; } = Array.Empty<float>();

    /// <summary>材料の列の幅（全部の列で同じ）</summary>
    public float RetsuHaba { get; private init; }

    /// <summary>表の右端</summary>
    public float HyoRight { get; private init; }

    /// <summary>列見出し（材料の名前とビン記号）の文字の大きさ</summary>
    public float RetsuMidashiFontSize { get; private init; }

    /// <summary>表の行の位置（印字行と同じ順）</summary>
    public IReadOnlyList<TanniryoGyoIchi> Gyo { get; private init; } = Array.Empty<TanniryoGyoIchi>();

    /// <summary>その伝票のページ数（計算式の説明だけのページも含む）</summary>
    public int PageSu { get; private init; }

    /// <summary>表の行があるページの数</summary>
    public int HyoPageSu { get; private init; }

    /// <summary>計算式の説明を置くページ（0 始まり）。説明を置かないときは -1</summary>
    public int ShikiPageNo { get; private init; } = -1;

    /// <summary>計算式の説明の矩形（見出しと全部の行）</summary>
    public RectangleF ShikiRect { get; private init; }

    /// <summary>ページごとの表の下端</summary>
    public IReadOnlyList<float> HyoBottom { get; private init; } = Array.Empty<float>();

    /// <summary>表の文字の大きさ（ポイント）。行が多いときや列が多いときは標準より小さい</summary>
    public float HonbunFontSize { get; private init; }

    /// <summary>ブロックの数</summary>
    public int BlockSu { get; private init; }

    // ============================================================
    // 計算
    // ============================================================

    /// <summary>
    /// レイアウトを計算する
    /// </summary>
    /// <param name="kami">紙全体（1/100 インチ）。通常は PrintPageEventArgs.PageBounds</param>
    /// <param name="gyo">印字する行（合否判定基準を印字しないときは除いたもの）</param>
    /// <param name="retsu">印字する列（TanniryoKekka.HyojiRetsu）</param>
    /// <param name="shikiSu">計算式の説明の数（TanniryoCalc.KEISAN_SHIKI.Count）。0 なら説明を置かない</param>
    public static TanniryoLayout Keisan(RectangleF kami, IReadOnlyList<TanniryoInjiGyo> gyo, IReadOnlyList<TanniryoRetsuJoho> retsu,
        int shikiSu = 0)
    {
        ArgumentNullException.ThrowIfNull(gyo);
        ArgumentNullException.ThrowIfNull(retsu);

        RectangleF naka = RectangleF.FromLTRB(kami.Left + YOHAKU_YOKO, kami.Top + YOHAKU_TATE, kami.Right - YOHAKU_YOKO, kami.Bottom - YOHAKU_TATE);
        var titleRect = new RectangleF(naka.Left, naka.Top, naka.Width, TITLE_TAKASA);
        var headerRect = new RectangleF(naka.Left, titleRect.Bottom, naka.Width, HEADER_GYO_TAKASA * HEADER_GYO_SU);

        float retsuLeft = naka.Left + ZAIRYO_HABA + TANNI_HABA + BATCH_HABA;
        float retsuHaba = retsu.Count == 0 ? RETSU_HABA_MAX : Math.Min(RETSU_HABA_MAX, (naka.Right - retsuLeft) / retsu.Count);
        var retsuX = Enumerable.Range(0, retsu.Count).Select(i => retsuLeft + retsuHaba * i).ToList();
        float hyoRight = retsuLeft + retsuHaba * retsu.Count;
        var midashiRect = RectangleF.FromLTRB(naka.Left, headerRect.Bottom + HEADER_ATO_SUKIMA, hyoRight, headerRect.Bottom + HEADER_ATO_SUKIMA + MIDASHI_TAKASA);

        int[] blockNo = MakeBlockNo(gyo);
        float aki = naka.Bottom - midashiRect.Bottom;
        float hitsuyo = gyo.Count * GYO_TAKASA;
        float tateBairitsu = hitsuyo <= aki ? 1f : Math.Max(TATE_BAIRITSU_MIN, aki / hitsuyo);
        float yokoBairitsu = YokoBairitsu(gyo.SelectMany(g => g.Atai), retsuHaba);
        var (gyoIchi, hyoBottom) = MakeGyoIchi(blockNo, midashiRect.Bottom, naka.Bottom, GYO_TAKASA * tateBairitsu);
        int hyoPageSu = Math.Max(1, hyoBottom.Count);
        float saigo = hyoBottom.Count == 0 ? midashiRect.Bottom : hyoBottom[^1];
        var (shikiPage, shikiRect) = MakeShiki(naka, midashiRect.Top, saigo, hyoPageSu, shikiSu);

        return new TanniryoLayout
        {
            Kami = kami,
            Naka = naka,
            TitleRect = titleRect,
            HeaderRect = headerRect,
            MidashiRect = midashiRect,
            TanniX = naka.Left + ZAIRYO_HABA,
            BatchX = naka.Left + ZAIRYO_HABA + TANNI_HABA,
            RetsuX = retsuX,
            RetsuHaba = retsuHaba,
            HyoRight = hyoRight,
            RetsuMidashiFontSize = HONBUN_FONT_SIZE * YokoBairitsu(retsu.SelectMany(r => new[] { r.Midashi, r.BinKigo }), retsuHaba),
            Gyo = gyoIchi,
            PageSu = Math.Max(hyoPageSu, shikiPage + 1),
            HyoPageSu = hyoPageSu,
            ShikiPageNo = shikiPage,
            ShikiRect = shikiRect,
            HyoBottom = hyoBottom.Count == 0 ? new[] { midashiRect.Bottom } : hyoBottom,
            HonbunFontSize = Math.Max(HONBUN_FONT_SIZE_MIN, HONBUN_FONT_SIZE * Math.Min(tateBairitsu, yokoBairitsu)),
            BlockSu = blockNo.Length == 0 ? 0 : blockNo[^1] + 1,
        };
    }

    /// <summary>
    /// A4 縦の紙（原点 0,0）でレイアウトを計算する
    /// </summary>
    public static TanniryoLayout KeisanA4(IReadOnlyList<TanniryoInjiGyo> gyo, IReadOnlyList<TanniryoRetsuJoho> retsu, int shikiSu = 0)
    {
        return Keisan(new RectangleF(0f, 0f, A4_TATE_HABA, A4_TATE_TAKASA), gyo, retsu, shikiSu);
    }

    /// <summary>
    /// 計算式の説明の位置。表の最後のページの表の下に入ればそこに、入らなければ次のページの列見出しの位置から置く
    /// </summary>
    /// <returns>置くページ（説明がなければ -1）と矩形</returns>
    private static (int PageNo, RectangleF Rect) MakeShiki(RectangleF naka, float pageTop, float hyoBottom, int hyoPageSu, int shikiSu)
    {
        if (shikiSu <= 0)
        {
            return (-1, RectangleF.Empty);
        }
        int gyoSu = (shikiSu + SHIKI_RETSU_SU - 1) / SHIKI_RETSU_SU;
        float takasa = SHIKI_MIDASHI_TAKASA + gyoSu * SHIKI_GYO_TAKASA;
        float top = hyoBottom + SHIKI_ATO_SUKIMA;
        if (top + takasa <= naka.Bottom + 0.01f)
        {
            return (hyoPageSu - 1, new RectangleF(naka.Left, top, naka.Width, takasa));
        }
        return (hyoPageSu, new RectangleF(naka.Left, pageTop, naka.Width, takasa));
    }

    /// <summary>
    /// 行ごとのブロックの番号を作る。同じ種類の行（バッチごとの行）と、差・合否判定基準・合否判定の3行は同じブロックにする
    /// </summary>
    private static int[] MakeBlockNo(IReadOnlyList<TanniryoInjiGyo> gyo)
    {
        var no = new int[gyo.Count];
        for (int i = 0; i < gyo.Count; i++)
        {
            bool onaji = i > 0 && BlockKey(gyo[i].Shubetsu) == BlockKey(gyo[i - 1].Shubetsu);
            no[i] = i == 0 ? 0 : (onaji ? no[i - 1] : no[i - 1] + 1);
        }
        return no;
    }

    /// <summary>
    /// ブロックの判別に使うキー。差・合否判定基準・合否判定の3行は同じキー
    /// </summary>
    public static TanniryoGyoShubetsu BlockKey(TanniryoGyoShubetsu shubetsu)
    {
        return shubetsu switch
        {
            TanniryoGyoShubetsu.HanteiKijun => TanniryoGyoShubetsu.Sa,
            TanniryoGyoShubetsu.Hantei => TanniryoGyoShubetsu.Sa,
            _ => shubetsu,
        };
    }

    /// <summary>
    /// 行の位置を作る。ブロックがページの残りに入らないときは次のページの先頭から置く。
    /// 1ページに入らないほど大きいブロックは、ページの下端まで置いてから次のページに続ける
    /// </summary>
    /// <returns>行の位置と、ページごとの表の下端</returns>
    private static (IReadOnlyList<TanniryoGyoIchi> Gyo, IReadOnlyList<float> HyoBottom) MakeGyoIchi(
        int[] blockNo, float top, float bottom, float takasa)
    {
        const float GOSA = 0.01f;
        var gyo = new List<TanniryoGyoIchi>();
        var hyoBottom = new List<float>();
        float y = top;
        int page = 0;
        int i = 0;
        while (i < blockNo.Length)
        {
            int blockSu = blockNo.Skip(i).TakeWhile(b => b == blockNo[i]).Count();
            if (y > top && y + blockSu * takasa > bottom + GOSA)
            {
                hyoBottom.Add(y);
                (page, y) = (page + 1, top);
            }
            for (int j = 0; j < blockSu; j++, i++)
            {
                if (y > top && y + takasa > bottom + GOSA)
                {
                    hyoBottom.Add(y);
                    (page, y) = (page + 1, top);
                }
                gyo.Add(new TanniryoGyoIchi(i, blockNo[i], j, page, y, takasa));
                y += takasa;
            }
        }
        if (gyo.Count > 0)
        {
            hyoBottom.Add(y);
        }
        return (gyo, hyoBottom);
    }

    /// <summary>文字が列の幅に入るための文字の倍率（1 以下）</summary>
    private static float YokoBairitsu(IEnumerable<string?> moji, float retsuHaba)
    {
        float haba = retsuHaba - SERU_YOHAKU * 2;
        float saidai = moji.Select(s => SuiteiHaba(s, HONBUN_FONT_SIZE)).DefaultIfEmpty(0f).Max();
        return saidai <= haba || saidai <= 0f ? 1f : haba / saidai;
    }

    // ============================================================
    // 位置を返す補助
    // ============================================================

    /// <summary>値のセル（印字する列 retsu、行 gyo）の矩形。左右の余白を除いた範囲</summary>
    public RectangleF GetSeru(int retsu, TanniryoGyoIchi gyo)
    {
        return new RectangleF(RetsuX[retsu] + SERU_YOHAKU, gyo.Top, RetsuHaba - SERU_YOHAKU * 2, gyo.Takasa);
    }

    /// <summary>骨材を結合したセルの矩形（結合する範囲の列をまとめた幅。左右の余白を除く）</summary>
    public RectangleF GetKetsugoSeru(TanniryoKetsugo ketsugo, TanniryoGyoIchi gyo)
    {
        ArgumentNullException.ThrowIfNull(ketsugo);
        return new RectangleF(RetsuX[ketsugo.Kaishi] + SERU_YOHAKU, gyo.Top, RetsuHaba * ketsugo.Su - SERU_YOHAKU * 2, gyo.Takasa);
    }

    /// <summary>列見出しのセル。dan 0 は材料の名前、1 はビン記号</summary>
    public RectangleF GetRetsuMidashiSeru(int retsu, int dan)
    {
        float takasa = MidashiRect.Height / 2f;
        return new RectangleF(RetsuX[retsu] + SERU_YOHAKU, MidashiRect.Top + takasa * dan, RetsuHaba - SERU_YOHAKU * 2, takasa);
    }

    /// <summary>材料の欄（行の見出し）の矩形</summary>
    public RectangleF GetZairyoSeru(TanniryoGyoIchi gyo)
    {
        return new RectangleF(Naka.Left + SERU_YOHAKU, gyo.Top, ZAIRYO_HABA - SERU_YOHAKU * 2, gyo.Takasa);
    }

    /// <summary>単位の欄の矩形</summary>
    public RectangleF GetTanniSeru(TanniryoGyoIchi gyo)
    {
        return new RectangleF(TanniX + SERU_YOHAKU / 2f, gyo.Top, TANNI_HABA - SERU_YOHAKU, gyo.Takasa);
    }

    /// <summary>バッチの欄の矩形</summary>
    public RectangleF GetBatchSeru(TanniryoGyoIchi gyo)
    {
        return new RectangleF(BatchX + SERU_YOHAKU / 2f, gyo.Top, BATCH_HABA - SERU_YOHAKU, gyo.Takasa);
    }

    /// <summary>
    /// ヘッダーの項目の矩形（項目名と値を合わせた範囲）
    /// </summary>
    /// <param name="hidari">左端（紙面の中の幅に対する割合 0〜1）</param>
    /// <param name="migi">右端（同じく割合）</param>
    /// <param name="gyo">行 0〜3</param>
    public RectangleF GetHeaderKomoku(float hidari, float migi, int gyo)
    {
        float left = Naka.Left + Naka.Width * hidari;
        float right = Naka.Left + Naka.Width * migi;
        return new RectangleF(left, HeaderRect.Top + HEADER_GYO_TAKASA * gyo, right - left, HEADER_GYO_TAKASA);
    }

    // ============================================================
    // 文字の幅の見積り（Graphics を使わない）
    // ============================================================

    /// <summary>
    /// 等幅フォント（MS ゴシック）で書いたときの幅を見積もる（1/100 インチ）。
    /// 半角（ASCII、半角カナ）は 0.5 文字、それ以外は 1 文字として数える
    /// </summary>
    /// <param name="moji">文字列（null は 0）</param>
    /// <param name="fontSize">文字の大きさ（ポイント）</param>
    public static float SuiteiHaba(string? moji, float fontSize)
    {
        if (string.IsNullOrEmpty(moji))
        {
            return 0f;
        }
        float mojiSu = moji.Sum(c => IsHankaku(c) ? 0.5f : 1f);
        return mojiSu * fontSize / 72f * 100f;
    }

    private static bool IsHankaku(char c)
    {
        return (c >= ' ' && c <= '~') || (c >= '｡' && c <= 'ﾟ');
    }
}
