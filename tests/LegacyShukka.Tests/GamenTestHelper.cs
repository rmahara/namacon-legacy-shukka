using System.Reflection;
using System.Windows.Forms;
using LegacyShukka.Common;

namespace LegacyShukka.Tests;

/// <summary>
/// 画面のテストの土台。一時フォルダに DB（サンプルデータ入り）を作り、終わったら元に戻す。
/// DbAccess は static なので "DB" コレクション（並列にしない）に入れて使う
/// </summary>
public abstract class GamenTestBase : IDisposable
{
    private readonly string _dir;
    private readonly string _oldPath;

    protected GamenTestBase()
    {
        _dir = Path.Combine(Path.GetTempPath(), "LegacyShukkaGamenTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _oldPath = DbAccess.DbPath;
        DbAccess.DbPath = Path.Combine(_dir, "shukka.db");
        DbInit.Init();
    }

    public void Dispose()
    {
        DbAccess.DbPath = _oldPath;
        try
        {
            Directory.Delete(_dir, true);
        }
        catch (IOException)
        {
            // 一時フォルダの削除に失敗してもテストの結果には関係しない
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>件数を数える</summary>
    protected static long Count(string sql, params Microsoft.Data.Sqlite.SqliteParameter[] prms)
    {
        return DbHojo.Count(sql, prms);
    }
}

/// <summary>
/// 画面を STA スレッドで動かす補助
/// </summary>
public static class StaHelper
{
    /// <summary>
    /// STA スレッドで処理を実行する。処理の中の例外はそのまま投げ直す
    /// </summary>
    public static void Run(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null)
        {
            throw new InvalidOperationException("STA スレッドでの処理に失敗しました: " + error.Message, error);
        }
    }

    /// <summary>
    /// 画面の部品（デザイナーが作る private のフィールド）を名前で取り出す
    /// </summary>
    public static T GetControl<T>(Form frm, string name) where T : Control
    {
        var field = frm.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException(name + " が見つかりません。");
        return (T)field.GetValue(frm)!;
    }

    /// <summary>
    /// 画面の一覧（dgvIchiran）で、列 colName の値が keyValue の行をクリックする（行を選び、CellClick を起こす）。
    /// その行がなければ何もしない
    /// </summary>
    public static void ClickIchiranGyo(Form frm, string colName, string keyValue)
    {
        var dgv = GetControl<DataGridView>(frm, "dgvIchiran");
        DataGridViewRow? row = dgv.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => DbAccess.ToStr(r.Cells[colName].Value) == keyValue);
        if (row == null)
        {
            return;
        }
        GamenUtil.SelectIchiranRow(dgv, colName, keyValue);
        typeof(DataGridView).GetMethod("OnCellClick", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(dgv, new object[] { new DataGridViewCellEventArgs(row.Cells[colName].ColumnIndex, row.Index) });
    }

    /// <summary>
    /// 画面の一覧（dgvIchiran）で、表示している DataTable の列 dataRetsu の値が keyValue の行をクリックする
    /// （列に出していないキー。例: 伝票のキーの文字 DENPYO_KEY）。その行がなければ何もしない
    /// </summary>
    public static void ClickIchiranGyoData(Form frm, string dataRetsu, string keyValue)
    {
        var dgv = GetControl<DataGridView>(frm, "dgvIchiran");
        DataGridViewRow? row = dgv.Rows.Cast<DataGridViewRow>()
            .FirstOrDefault(r => r.DataBoundItem is System.Data.DataRowView drv && DbAccess.ToStr(drv[dataRetsu]) == keyValue);
        if (row == null)
        {
            return;
        }
        DataGridViewCell cell = row.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
        dgv.ClearSelection();
        dgv.CurrentCell = cell;
        row.Selected = true;
        typeof(DataGridView).GetMethod("OnCellClick", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(dgv, new object[] { new DataGridViewCellEventArgs(cell.ColumnIndex, row.Index) });
    }
}
