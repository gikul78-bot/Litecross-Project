using System.Text;

namespace LiteCross;

/// <summary>Сведения о приложении, вычисляемые из метаданных сборки (версия в CI задаётся тегом).</summary>
public static class AppInfo
{
    public static string DisplayVersion
    {
        get
        {
            var v = typeof(AppInfo).Assembly.GetName().Version;
            if (v == null) return "1.0.0";
            return v.Revision > 0
                ? $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}"
                : $"{v.Major}.{v.Minor}.{v.Build}";
        }
    }
}

/// <summary>
/// Простое локальное логирование сбоев в %LOCALAPPDATA%\LiteCross\logs\error.log.
/// Ничего никуда не отправляется; журнал нужен только для диагностики на машине пользователя.
/// </summary>
public static class Diagnostics
{
    private static readonly object Sync = new();
    private const long MaxLogBytes = 512 * 1024;

    public static string LogFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LiteCross", "logs");

    public static string LogPath => Path.Combine(LogFolder, "error.log");

    public static void LogError(string context, Exception? exception)
    {
        var sb = new StringBuilder();
        sb.Append(context);
        if (exception != null)
        {
            sb.AppendLine().Append(exception);
        }

        Write(sb.ToString());
    }

    public static void LogMessage(string context, string message)
    {
        Write(context + ": " + message);
    }

    private static void Write(string body)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(LogFolder);
                var info = new FileInfo(LogPath);
                if (info.Exists && info.Length > MaxLogBytes)
                {
                    string oldPath = LogPath + ".old";
                    try
                    {
                        if (File.Exists(oldPath)) File.Delete(oldPath);
                        File.Move(LogPath, oldPath);
                    }
                    catch
                    {
                        // Не удалось провернуть журнал — просто допишем в текущий файл.
                    }
                }

                string entry =
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [v{AppInfo.DisplayVersion}] {body}" +
                    Environment.NewLine + new string('-', 64) + Environment.NewLine;
                File.AppendAllText(LogPath, entry, new UTF8Encoding(false));
            }
        }
        catch
        {
            // Логирование не должно ронять приложение.
        }
    }
}
