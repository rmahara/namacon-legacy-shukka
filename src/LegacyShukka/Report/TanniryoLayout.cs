using System.Drawing;

namespace LegacyShukka.Report;

/// <summary>
/// 表の1行分の位置
/// </summary>
/// <param name="GyoNo">印字行の位置（0 始まり。印字行の一覧の添字）</param>
/// <param name="BlockNo">ブロックの番号（0 始まり）。点線で区切るまとまり</param>
/// <param name="BlockNaiNo">ブロックの中での位置（0 始まり）</param>
/// <param name="Top">上端</param>
/// <param name="Takasa">高さ</param>
public sealed record TanniryoGyoIchi(int GyoNo, int BlockNo, int BlockNaiNo, float Top, float Takasa)
{
    /// <summary>下端</summary>
    public float Bottom => Top + Takasa;
}

/// <summary>
/// 列見出し1つ分の印字のしかた
/// </summary>
/// <param name="Gyo">印字する行（1行または2行）</param>
/// <param name="FontSize">文字の大きさ（ポイント）</param>
public sealed record TanniryoRetsuMidashi(IReadOnlyList<string> Gyo, float FontSize);

/// <summary>
/// 単位量計量印字記録の紙面のレイアウト計算。Graphics を使わないのでテストできる。
/// 単位はすべて 1/100 インチ（PrintDocument の既定の単位）、文字の大きさはポイント。
/// 紙面の並び（上から）: タイトル → ヘッダー（2行）→ 実線 → 列見出し → 実線 → 表の行 → 実線。
/// フッター（出力順と補足の枠）は利用者の要望で廃止した
/// </summary>
public sealed class TanniryoLayout
{
    // ============================================================
    // 紙と余白
    // ============================================================

    /// <summary>A4 横の幅（297mm）</summary>
    public const float A4_YOKO_HABA = 1169f;
    /// <summary>A4 横の高さ（210mm）</summary>
    public const float A4_YOKO_TAKASA = 827f;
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
    /// <summary>
    /// 表（列見出し・見出し・値）の標準の大きさ。収まらないときは小さくする。
    /// 列見出しは表とは別に、その見出しだけを列の幅に合わせて小さくする（RetsuMidashi）
    /// </summary>
    public const float HONBUN_FONT_SIZE = 8f;
    /// <summary>表の文字をこれより小さくしない（列見出しは除く）</summary>
    public const float HONBUN_FONT_SIZE_MIN = 5f;
    /// <summary>列見出しを分けるときの最大の行数</summary>
    public const int RETSU_MIDASHI_GYO_SU_MAX = 2;
    /// <summary>
    /// 1行の高さを文字の大きさの何倍と見積もるか。
    /// 描画は行が矩形に入りきらないと書かない（LineLimit）ので、少し余裕を持たせる
    /// </summary>
    public const float GYO_TAKASA_BAIRITSU = 1.2f;

    // ============================================================
    // 高さ
    // ============================================================

    /// <summary>タイトルの帯（タイトル、ページ、会社名）</summary>
    public const float TITLE_TAKASA = 36f;
    /// <summary>ヘッダー1行の高さ（2行ある）</summary>
    public const float HEADER_GYO_TAKASA = 16f;
    /// <summary>ヘッダーの行数</summary>
    public const int HEADER_GYO_SU = 2;
    /// <summary>ヘッダーと実線の間</summary>
    public const float HEADER_ATO_SUKIMA = 6f;
    /// <summary>列見出しの高さ</summary>
    public const float MIDASHI_TAKASA = 20f;
    /// <summary>表の1行の標準の高さ</summary>
    public const float GYO_TAKASA = 13.5f;
    /// <summary>ブロックの上下の余白（標準）</summary>
    public const float BLOCK_YOHAKU = 3.5f;

    // ============================================================
    // 横
    // ============================================================

    /// <summary>左端の見出し（大見出し＋小見出し）の幅</summary>
    public const float MIDASHI_RETSU_HABA = 250f;
    /// <summary>小見出しがあるブロックで、大見出しに使う幅</summary>
    public const float DAIMIDASHI_HABA = 112f;
    /// <summary>セルの左右の余白</summary>
    public const float SERU_YOHAKU = 4f;

    /// <summary>ヘッダーの項目の左端（紙面の中の幅に対する割合）。最後の項目（容積割増）は右端に寄せる</summary>
    public static readonly float[] HEADER_X_WARIAI = { 0f, 0.13f, 0.45f, 0.64f, 0.77f, 0.89f };

    /// <summary>ヘッダーの項目名の幅</summary>
    public const float HEADER_KOMOKU_HABA = 56f;

    // ============================================================
    // 計算結果
    // ============================================================

    /// <summary>紙全体</summary>
    public RectangleF Kami { get; private init; }

    /// <summary>余白を除いた紙面</summary>
    public RectangleF Naka { get; private init; }

    /// <summary>タイトルの帯</summary>
    public RectangleF TitleRect { get; private init; }

    /// <summary>ヘッダー（2行）</summary>
    public RectangleF HeaderRect { get; private init; }

    /// <summary>列見出しの行（上端がヘッダーの下の実線、下端が見出しの下の実線）</summary>
    public RectangleF MidashiRect { get; private init; }

    /// <summary>15列の左端</summary>
    public IReadOnlyList<float> RetsuX { get; private init; } = Array.Empty<float>();

    /// <summary>15列の列見出しの印字のしかた（表の文字の大きさとは別に決める）</summary>
    public IReadOnlyList<TanniryoRetsuMidashi> RetsuMidashi { get; private init; } = Array.Empty<TanniryoRetsuMidashi>();

    /// <summary>1列の幅（15列とも同じ）</summary>
    public float RetsuHaba { get; private init; }

    /// <summary>表の行の位置（印字行と同じ順）</summary>
    public IReadOnlyList<TanniryoGyoIchi> Gyo { get; private init; } = Array.Empty<TanniryoGyoIchi>();

    /// <summary>ブロックの区切りの点線の Y（最後のブロックの下は実線なので含まない）</summary>
    public IReadOnlyList<float> TensenY { get; private init; } = Array.Empty<float>();

    /// <summary>表の下端（実線）</summary>
    public float HyoBottom { get; private init; }

    /// <summary>表の文字の大きさ（ポイント）。行が多いときや文字が長いときは標準より小さい</summary>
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
    /// <param name="retsu">15列の列情報（見出しの長さを見るのに使う）</param>
    public static TanniryoLayout Keisan(RectangleF kami, IReadOnlyList<TanniryoInjiGyo> gyo, IReadOnlyList<TanniryoRetsuJoho> retsu)
    {
        ArgumentNullException.ThrowIfNull(gyo);
        ArgumentNullException.ThrowIfNull(retsu);

        RectangleF naka = RectangleF.FromLTRB(kami.Left + YOHAKU_YOKO, kami.Top + YOHAKU_TATE, kami.Right - YOHAKU_YOKO, kami.Bottom - YOHAKU_TATE);
        var titleRect = new RectangleF(naka.Left, naka.Top, naka.Width, TITLE_TAKASA);
        var headerRect = new RectangleF(naka.Left, titleRect.Bottom, naka.Width, HEADER_GYO_TAKASA * HEADER_GYO_SU);
        var midashiRect = new RectangleF(naka.Left, headerRect.Bottom + HEADER_ATO_SUKIMA, naka.Width, MIDASHI_TAKASA);

        float retsuHaba = (naka.Width - MIDASHI_RETSU_HABA) / TanniryoCalc.RETSU_SU;
        var retsuX = Enumerable.Range(0, TanniryoCalc.RETSU_SU)
            .Select(i => naka.Left + MIDASHI_RETSU_HABA + retsuHaba * i)
            .ToList();

        int[] blockNo = MakeBlockNo(gyo);
        int blockSu = blockNo.Length == 0 ? 0 : blockNo[^1] + 1;

        // 縦: 行が多くて入らないときは、行の高さと文字を同じ割合で小さくする
        float aki = naka.Bottom - midashiRect.Bottom;
        float hitsuyo = gyo.Count * GYO_TAKASA + blockSu * BLOCK_YOHAKU * 2;
        float tateBairitsu = hitsuyo <= 0f || hitsuyo <= aki ? 1f : aki / hitsuyo;

        // 横: 一番長い値が列に入らないときは文字を小さくする（列見出しは別に決めるので見ない）
        float yokoBairitsu = YokoBairitsu(gyo, retsuHaba);

        float fontSize = Math.Max(HONBUN_FONT_SIZE_MIN, HONBUN_FONT_SIZE * Math.Min(tateBairitsu, yokoBairitsu));
        var (gyoIchi, tensenY, hyoBottom) = MakeGyoIchi(blockNo, midashiRect.Bottom, GYO_TAKASA * tateBairitsu, BLOCK_YOHAKU * tateBairitsu);
        float midashiHaba = retsuHaba - SERU_YOHAKU * 2;

        return new TanniryoLayout
        {
            RetsuMidashi = retsu.Select(r => WakeRetsuMidashi(r.Midashi, midashiHaba, MIDASHI_TAKASA)).ToList(),
            Kami = kami,
            Naka = naka,
            TitleRect = titleRect,
            HeaderRect = headerRect,
            MidashiRect = midashiRect,
            RetsuX = retsuX,
            RetsuHaba = retsuHaba,
            Gyo = gyoIchi,
            TensenY = tensenY,
            HyoBottom = hyoBottom,
            HonbunFontSize = fontSize,
            BlockSu = blockSu,
        };
    }

    /// <summary>
    /// A4 横の紙（原点 0,0）でレイアウトを計算する
    /// </summary>
    public static TanniryoLayout KeisanA4(IReadOnlyList<TanniryoInjiGyo> gyo, IReadOnlyList<TanniryoRetsuJoho> retsu)
    {
        return Keisan(new RectangleF(0f, 0f, A4_YOKO_HABA, A4_YOKO_TAKASA), gyo, retsu);
    }

    /// <summary>
    /// 行ごとのブロックの番号を作る。同じ種類の行（バッチごとの行など）と、許容差の3行は同じブロックにする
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
    /// ブロックの判別に使うキー。許容差の3行（差、合否判定基準、合否の判定）は同じキー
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

    /// <summary>行の位置と、ブロックの区切りの点線の位置を作る</summary>
    private static (IReadOnlyList<TanniryoGyoIchi> Gyo, IReadOnlyList<float> TensenY, float HyoBottom) MakeGyoIchi(
        int[] blockNo, float top, float gyoTakasa, float blockYohaku)
    {
        var gyo = new List<TanniryoGyoIchi>();
        var tensen = new List<float>();
        float y = top;
        int blockNaiNo = 0;
        for (int i = 0; i < blockNo.Length; i++)
        {
            bool isSentou = i == 0 || blockNo[i] != blockNo[i - 1];
            if (isSentou)
            {
                if (i > 0)
                {
                    y += blockYohaku;
                    tensen.Add(y);
                }
                y += blockYohaku;
                blockNaiNo = 0;
            }
            gyo.Add(new TanniryoGyoIchi(i, blockNo[i], blockNaiNo, y, gyoTakasa));
            y += gyoTakasa;
            blockNaiNo++;
        }
        float bottom = blockNo.Length == 0 ? top : y + blockYohaku;
        return (gyo, tensen, bottom);
    }

    /// <summary>値が列の幅に入るための文字の倍率（1 以下）。列見出しは含めない</summary>
    private static float YokoBairitsu(IReadOnlyList<TanniryoInjiGyo> gyo, float retsuHaba)
    {
        float haba = retsuHaba - SERU_YOHAKU * 2;
        float saidai = gyo.SelectMany(g => g.Atai).Select(s => SuiteiHaba(s, HONBUN_FONT_SIZE)).DefaultIfEmpty(0f).Max();
        return saidai <= haba || saidai <= 0f ? 1f : haba / saidai;
    }

    /// <summary>
    /// 列見出しの印字のしかたを決める。標準の大きさで幅に入ればそのまま1行。
    /// 入らないときは、1行のまま縮めるのと2行に分けて縮めるのとで、文字が大きくなる方にする。
    /// 表の文字の下限（HONBUN_FONT_SIZE_MIN）は使わない（材料名が長くても隣の列に重ねない）
    /// </summary>
    /// <param name="midashi">列見出し</param>
    /// <param name="haba">セルの幅（左右の余白を除く）</param>
    /// <param name="takasa">見出しの行の高さ</param>
    public static TanniryoRetsuMidashi WakeRetsuMidashi(string midashi, float haba, float takasa)
    {
        float hyojun = SuiteiHaba(midashi, HONBUN_FONT_SIZE);
        if (hyojun <= haba)
        {
            return new TanniryoRetsuMidashi(new[] { midashi }, HONBUN_FONT_SIZE);
        }
        var ichigyo = new TanniryoRetsuMidashi(new[] { midashi }, HONBUN_FONT_SIZE * haba / hyojun);
        if (midashi.Length < RETSU_MIDASHI_GYO_SU_MAX)
        {
            return ichigyo;
        }

        string[] nigyo = WakeNigyo(midashi);
        float nagai = nigyo.Max(s => SuiteiHaba(s, HONBUN_FONT_SIZE));
        // 1行の高さ（takasa ÷ 2）に入る大きさ（1/100 インチ → ポイント）
        float takasaSize = takasa / RETSU_MIDASHI_GYO_SU_MAX / 100f * 72f / GYO_TAKASA_BAIRITSU;
        float nigyoSize = Math.Min(HONBUN_FONT_SIZE, Math.Min(HONBUN_FONT_SIZE * haba / nagai, takasaSize));
        return nigyoSize > ichigyo.FontSize ? new TanniryoRetsuMidashi(nigyo, nigyoSize) : ichigyo;
    }

    /// <summary>
    /// 見出しを幅がなるべく同じになるように2行に分ける。英数字が続く所（「AE」など）の途中では分けない
    /// </summary>
    private static string[] WakeNigyo(string midashi)
    {
        int ichi = midashi.Length / 2;
        float saisho = float.MaxValue;
        for (int i = 1; i < midashi.Length; i++)
        {
            if (char.IsAsciiLetterOrDigit(midashi[i - 1]) && char.IsAsciiLetterOrDigit(midashi[i]))
            {
                continue;
            }
            float haba = Math.Max(SuiteiHaba(midashi[..i], HONBUN_FONT_SIZE), SuiteiHaba(midashi[i..], HONBUN_FONT_SIZE));
            if (haba < saisho)
            {
                saisho = haba;
                ichi = i;
            }
        }
        return new[] { midashi[..ichi], midashi[ichi..] };
    }

    // ============================================================
    // 位置を返す補助
    // ============================================================

    /// <summary>値のセル（列 retsu、行 gyo）の矩形。左右の余白を除いた範囲</summary>
    public RectangleF GetSeru(int retsu, TanniryoGyoIchi gyo)
    {
        return new RectangleF(RetsuX[retsu] + SERU_YOHAKU, gyo.Top, RetsuHaba - SERU_YOHAKU * 2, gyo.Takasa);
    }

    /// <summary>
    /// 列見出しのセルの矩形。見出しを gyoSu 行に分けたときの gyo 行目（0 始まり）。1行なら見出しの行の高さいっぱい
    /// </summary>
    public RectangleF GetMidashiSeru(int retsu, int gyo, int gyoSu)
    {
        float takasa = MidashiRect.Height / gyoSu;
        return new RectangleF(RetsuX[retsu] + SERU_YOHAKU, MidashiRect.Top + takasa * gyo, RetsuHaba - SERU_YOHAKU * 2, takasa);
    }

    /// <summary>大見出しの矩形。小見出しがあるブロックは DAIMIDASHI_HABA まで、ないブロックは見出しの幅いっぱい</summary>
    public RectangleF GetDaimidashi(TanniryoGyoIchi gyo, bool hasShomidashi)
    {
        float haba = hasShomidashi ? DAIMIDASHI_HABA : MIDASHI_RETSU_HABA - SERU_YOHAKU;
        return new RectangleF(Naka.Left + SERU_YOHAKU, gyo.Top, haba - SERU_YOHAKU, gyo.Takasa);
    }

    /// <summary>小見出しの矩形</summary>
    public RectangleF GetShomidashi(TanniryoGyoIchi gyo)
    {
        float left = Naka.Left + DAIMIDASHI_HABA + SERU_YOHAKU;
        return new RectangleF(left, gyo.Top, Naka.Left + MIDASHI_RETSU_HABA - SERU_YOHAKU - left, gyo.Takasa);
    }

    /// <summary>
    /// ヘッダーの項目の矩形（項目名と値を合わせた範囲）。
    /// 右端は次の項目の左端まで、最後の項目は紙面の右端まで
    /// </summary>
    /// <param name="komoku">項目の位置 0〜5（HEADER_X_WARIAI の添字）</param>
    /// <param name="gyo">行 0〜1</param>
    public RectangleF GetHeaderKomoku(int komoku, int gyo)
    {
        float left = Naka.Left + Naka.Width * HEADER_X_WARIAI[komoku];
        float right = komoku + 1 < HEADER_X_WARIAI.Length ? Naka.Left + Naka.Width * HEADER_X_WARIAI[komoku + 1] : Naka.Right;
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

    /// <summary>
    /// 見出しを幅に入るように分ける。入らないときは空白の位置で分ける（例: 「許容差」「(B-A)÷A×100」）。
    /// 空白がなく分けられないときは、そのまま1行で返す
    /// </summary>
    /// <param name="midashi">見出し</param>
    /// <param name="haba">幅</param>
    /// <param name="hakaru">文字列の幅を返す関数</param>
    public static IReadOnlyList<string> WakeMidashi(string midashi, float haba, Func<string, float> hakaru)
    {
        ArgumentNullException.ThrowIfNull(hakaru);
        if (string.IsNullOrEmpty(midashi) || hakaru(midashi) <= haba)
        {
            return new[] { midashi ?? "" };
        }

        var gyo = new List<string>();
        string ima = "";
        foreach (string go in midashi.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string tsugi = ima.Length == 0 ? go : ima + " " + go;
            if (ima.Length > 0 && hakaru(tsugi) > haba)
            {
                gyo.Add(ima);
                ima = go;
            }
            else
            {
                ima = tsugi;
            }
        }
        gyo.Add(ima);
        return gyo;
    }
}
