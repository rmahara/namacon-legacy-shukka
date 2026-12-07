namespace LegacyShukka.Common;

/// <summary>
/// 画面のフォント（全画面で同じ）と、画面を作業領域に収める処理。
/// 各画面のコンストラクターで InitializeComponent の後に Tekiyo(this) を呼ぶ。
/// デザイナーの画面は 9pt で作り、ここで FONT_SIZE（14pt）にする（AutoScaleMode.Font で部品ごと広がる）。
/// 帳票の紙面の文字はこことは別（TanniryoLayout）
/// </summary>
public static class GamenFont
{
    /// <summary>画面のフォント名</summary>
    public const string FONT_NAME = "MS UI Gothic";

    /// <summary>画面のフォントの大きさ（pt）。会議室のスクリーンで見せるため大きくしている（16pt は大きすぎたので 14pt）</summary>
    public const float FONT_SIZE = 14f;

    /// <summary>フォントの文字セット（SHIFTJIS_CHARSET。デザイナーのフォントと同じ）</summary>
    private const byte GDI_CHARSET = 128;

    /// <summary>一覧の行の高さの、文字の高さに足す余白（ピクセル）</summary>
    private const int GYO_YOHAKU = 8;

    /// <summary>
    /// 画面のフォントを作る
    /// </summary>
    public static Font CreateFont()
    {
        return new Font(FONT_NAME, FONT_SIZE, FontStyle.Regular, GraphicsUnit.Point, GDI_CHARSET);
    }

    /// <summary>
    /// 画面に画面のフォントを適用する。
    /// ・画面のフォントを FONT_SIZE にする（AutoScaleMode.Font で部品の位置と大きさが広がる）
    /// ・個別にフォントを決めている部品（メニューの題名など）は、同じ倍率で大きくする
    /// ・一覧の列の幅と行の高さは自動では広がらないので、ここで広げる
    /// ・開くときに作業領域（タスクバーを除く画面）に収める
    /// </summary>
    public static void Tekiyo(Form frm)
    {
        ArgumentNullException.ThrowIfNull(frm);
        float bairitsu = FONT_SIZE / frm.Font.SizeInPoints;
        // デザイナーで作ったときの文字の大きさ（9pt の AutoScaleDimensions）
        SizeF moto = frm.AutoScaleDimensions;
        var kobetsu = GetKobetsuFont(frm);

        frm.Font = CreateFont();
        // WinForms は作った後のフォントの変更では今の文字の大きさ（CurrentAutoScaleDimensions）を測り直さず、部品を広げない。
        // AutoScaleMode を一度切り替えて測り直させ、デザイナーの大きさから AutoScaleMode.Font で広げる
        frm.AutoScaleMode = AutoScaleMode.None;
        frm.AutoScaleMode = AutoScaleMode.Font;
        frm.AutoScaleDimensions = moto;
        frm.PerformAutoScale();

        float yokoBairitsu = moto.Width > 0f ? frm.AutoScaleDimensions.Width / moto.Width : bairitsu;
        foreach (var (ctl, font) in kobetsu)
        {
            ctl.Font = new Font(font.FontFamily, font.SizeInPoints * bairitsu, font.Style, GraphicsUnit.Point, font.GdiCharSet);
        }
        foreach (DataGridView dgv in GetKoControl(frm).OfType<DataGridView>())
        {
            HirogeruIchiran(dgv, yokoBairitsu);
        }
        frm.Load += (sender, e) => OsameruSagyoRyoiki(frm);
    }

    /// <summary>
    /// 一覧の列の幅（Fill 以外）と最小の幅を横の倍率で広げ、行の高さを文字の高さに合わせる
    /// </summary>
    public static void HirogeruIchiran(DataGridView dgv, float yokoBairitsu)
    {
        foreach (DataGridViewColumn col in dgv.Columns)
        {
            // 最小の幅を先に広げる（Fill の列が狭くなりすぎて見出しが切れないように）
            col.MinimumWidth = (int)Math.Round(col.MinimumWidth * yokoBairitsu);
            if (col.AutoSizeMode != DataGridViewAutoSizeColumnMode.Fill)
            {
                col.Width = (int)Math.Round(col.Width * yokoBairitsu);
            }
        }
        dgv.RowTemplate.Height = GetGyoTakasa(dgv.Font);
    }

    /// <summary>一覧の1行の高さ（文字の高さ＋余白）</summary>
    public static int GetGyoTakasa(Font font)
    {
        return TextRenderer.MeasureText("あ", font).Height + GYO_YOHAKU;
    }

    /// <summary>
    /// 画面を作業領域（タスクバーを除く画面）に収める。はみ出す分は小さくし、位置を作業領域の中に移す
    /// </summary>
    public static void OsameruSagyoRyoiki(Form frm)
    {
        if (frm.WindowState != FormWindowState.Normal)
        {
            return;
        }
        Rectangle ryoiki = Screen.FromControl(frm.Owner ?? frm).WorkingArea;
        int haba = Math.Min(frm.Width, ryoiki.Width);
        int takasa = Math.Min(frm.Height, ryoiki.Height);
        int x = Math.Clamp(frm.Left, ryoiki.Left, ryoiki.Right - haba);
        int y = Math.Clamp(frm.Top, ryoiki.Top, ryoiki.Bottom - takasa);
        frm.Bounds = new Rectangle(x, y, haba, takasa);
    }

    /// <summary>子孫の部品をすべて返す</summary>
    private static IEnumerable<Control> GetKoControl(Control parent)
    {
        foreach (Control ctl in parent.Controls)
        {
            yield return ctl;
            foreach (Control mago in GetKoControl(ctl))
            {
                yield return mago;
            }
        }
    }

    /// <summary>親と違うフォントを個別に決めている部品と、そのフォント</summary>
    private static List<(Control Ctl, Font Font)> GetKobetsuFont(Form frm)
    {
        return GetKoControl(frm)
            .Where(c => c.Parent != null && !c.Font.Equals(c.Parent.Font))
            .Select(c => (c, c.Font))
            .ToList();
    }
}
