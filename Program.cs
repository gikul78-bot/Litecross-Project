namespace LiteCross;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
#if NETFRAMEWORK
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#else
        ApplicationConfiguration.Initialize();
#endif

        // Глобальные обработчики: любой необработанный сбой попадает в журнал и показывается пользователю.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => HandleUiException(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Diagnostics.LogError("AppDomain.UnhandledException", e.ExceptionObject as Exception);

        try
        {
            using var mutex = new Mutex(true, "LiteCross_SingleInstance", out bool createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "LiteCross уже запущен.\nИщи иконку прицела в трее (возле часов).",
                    "LiteCross",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            Diagnostics.LogError("Program.Main", ex);
            try
            {
                MessageBox.Show(
                    "Не удалось запустить LiteCross.\n\n" + ex.Message +
                    "\n\nПодробности записаны в журнал:\n" + Diagnostics.LogPath,
                    "LiteCross — ошибка запуска",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch
            {
                // Показать сообщение не удалось — запись в журнале уже сделана.
            }
        }
    }

    private static void HandleUiException(Exception ex)
    {
        Diagnostics.LogError("Application.ThreadException", ex);
        try
        {
            MessageBox.Show(
                "Произошла непредвиденная ошибка:\n\n" + ex.Message +
                "\n\nПодробности записаны в журнал:\n" + Diagnostics.LogPath,
                "LiteCross — ошибка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch
        {
            // Показать сообщение не удалось — запись в журнале уже сделана.
        }
    }
}
