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

        // Язык интерфейса берём из сохранённых настроек, чтобы даже окна запуска и ошибок
        // были на выбранном языке (настройки ещё не загружены, но язык из файла уже виден).
        Loc.SetLanguage(SettingsStore.PeekLanguage());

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
                    Loc.T(
                        "LiteCross уже запущен.\nИщи иконку прицела в трее (возле часов).",
                        "LiteCross is already running.\nLook for the crosshair icon in the system tray (near the clock)."),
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
                    Loc.T("Не удалось запустить LiteCross.\n\n", "Could not start LiteCross.\n\n") + ex.Message +
                    Loc.T("\n\nПодробности записаны в журнал:\n", "\n\nDetails were written to the log:\n") + Diagnostics.LogPath,
                    Loc.T("LiteCross — ошибка запуска", "LiteCross — startup error"),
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
                Loc.T("Произошла непредвиденная ошибка:\n\n", "An unexpected error occurred:\n\n") + ex.Message +
                Loc.T("\n\nПодробности записаны в журнал:\n", "\n\nDetails were written to the log:\n") + Diagnostics.LogPath,
                Loc.T("LiteCross — ошибка", "LiteCross — error"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch
        {
            // Показать сообщение не удалось — запись в журнале уже сделана.
        }
    }
}
