using LegacyShukka.Common;

namespace LegacyShukka
{
    internal static class Program
    {
        /// <summary>
        /// アプリケーションのメイン エントリ ポイントです。
        /// </summary>
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();

            // 画面の処理で拾えなかった例外はメッセージを出して続ける
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) =>
            {
                MessageBox.Show("エラーが発生しました。\n" + e.Exception.Message, "生コン出荷管理",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            };

            // DB がなければ作る（exe と同じフォルダの shukka.db）
            try
            {
                DbInit.Init();
            }
            catch (Exception ex)
            {
                MessageBox.Show("データベースの準備に失敗しました。\n" + DbAccess.DbPath + "\n" + ex.Message, "生コン出荷管理",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new FrmMenu());
        }
    }
}
