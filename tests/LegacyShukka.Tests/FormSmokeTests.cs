using System.Windows.Forms;
using LegacyShukka.Master;
using LegacyShukka.Report;
using LegacyShukka.Shukka;

namespace LegacyShukka.Tests;

/// <summary>
/// 画面が作れること（InitializeComponent が通ること）だけを確かめる
/// </summary>
public class FormSmokeTests
{
    public static TheoryData<Type, string> Forms => new()
    {
        { typeof(FrmMenu), "生コン出荷管理 メニュー" },
        { typeof(FrmKeiyaku), "契約マスタ（現場情報）" },
        { typeof(FrmHaigo), "配合情報" },
        { typeof(FrmHaigoTanni), "配合表単位量マスタ" },
        { typeof(FrmBin), "計量ビンマスタ" },
        { typeof(FrmYotei), "出荷予定" },
        { typeof(FrmJisseki), "出荷実績" },
        { typeof(FrmDokaju), "動荷重（表面水含む）" },
        { typeof(FrmTanniryoJoken), "単位量計量印字記録 出力条件" },
        { typeof(FrmTanniryoPreview), "単位量計量印字記録 プレビュー" },
        { typeof(FrmNonyushoPreview), "レディーミクストコンクリート納入書 プレビュー" },
    };

    [Theory]
    [MemberData(nameof(Forms))]
    public void 画面を作れてタイトルとフォントが設定されている(Type formType, string title)
    {
        string? actualTitle = null;
        string? fontName = null;
        float fontSize = 0f;
        Exception? error = null;

        // WinForms の画面は STA スレッドで作る
        var thread = new Thread(() =>
        {
            try
            {
                using var frm = (Form)Activator.CreateInstance(formType)!;
                actualTitle = frm.Text;
                fontName = frm.Font.Name;
                fontSize = frm.Font.SizeInPoints;
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Null(error);
        Assert.Equal(title, actualTitle);
        Assert.Equal("MS UI Gothic", fontName);
        // 設計書 3: 画面のフォントは 14pt（会議室のスクリーンで見せるため。16pt は大きすぎたので 14pt にした）
        Assert.Equal(14f, fontSize);
    }
}
