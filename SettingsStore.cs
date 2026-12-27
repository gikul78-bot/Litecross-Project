#if !NETFRAMEWORK
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
#else
using System.Web.Script.Serialization;
#endif
using System.Text.RegularExpressions;

namespace LiteCross
{
    /// <summary>Результат загрузки настроек: сами настройки и предупреждение для пользователя (если файл был повреждён или недоступен).</summary>
    public sealed class SettingsLoadResult
    {
        public AppSettings Settings { get; set; } = new();
        public string? Warning { get; set; }
    }

    /// <summary>Результат сохранения настроек.</summary>
    public sealed class SettingsSaveResult
    {
        public bool Ok { get; set; }
        public string? Error { get; set; }
    }

    /// <summary>Общие для обеих сборок операции с файлом настроек: резервная копия повреждённого файла и атомарная запись.</summary>
    internal static class SettingsFile
    {
        /// <summary>Разумный предел размера settings.json (защита от чтения гигантских/битых файлов).</summary>
        public const long MaxBytes = 8 * 1024 * 1024;

        /// <summary>
        /// Убирает повреждённый settings.json в сторону (settings.corrupt-YYYYMMDD-HHmmss.json),
        /// чтобы приложение не затёрло его стандартными настройками. Возвращает текст предупреждения для пользователя.
        /// </summary>
        public static string QuarantineCorrupt(string folderPath, string filePath, string reason, string logContext)
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
            string backupPath = Path.Combine(folderPath, $"settings.corrupt-{stamp}.json");
            int n = 2;
            while (File.Exists(backupPath))
            {
                backupPath = Path.Combine(folderPath, $"settings.corrupt-{stamp}-{n}.json");
                n++;
            }

            try
            {
                File.Move(filePath, backupPath);
                return Loc.T(
                    $"Файл настроек повреждён ({reason}).\n\n" +
                    $"Повреждённая копия сохранена:\n{backupPath}\n\n" +
                    "Загружены стандартные прицелы и настройки.",
                    $"The settings file is corrupted ({reason}).\n\n" +
                    $"A copy of the damaged file was saved:\n{backupPath}\n\n" +
                    "Default crosshairs and settings have been loaded.");
            }
            catch (Exception ex)
            {
                Diagnostics.LogError(logContext + " (quarantine)", ex);
                return Loc.T(
                    $"Файл настроек повреждён ({reason}) и не может быть прочитан.\n\n" +
                    "Загружены стандартные прицелы и настройки. " +
                    $"Сохранить резервную копию повреждённого файла не удалось: {ex.Message}",
                    $"The settings file is corrupted ({reason}) and cannot be read.\n\n" +
                    "Default crosshairs and settings have been loaded. " +
                    $"Could not save a backup of the damaged file: {ex.Message}");
            }
        }

        /// <summary>
        /// Быстро читает из settings.json выбранный язык интерфейса, чтобы окно запуска и сообщения
        /// об ошибках сразу были на нужном языке. При любой проблеме возвращает русский.
        /// </summary>
        public static string PeekLanguage(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return Loc.Russian;
                if (new FileInfo(filePath).Length > MaxBytes) return Loc.Russian;
                string text = File.ReadAllText(filePath);
                var match = Regex.Match(text, "\"Language\"\\s*:\\s*\"([A-Za-z-]+)\"");
                return match.Success ? Loc.Normalize(match.Groups[1].Value) : Loc.Russian;
            }
            catch
            {
                return Loc.Russian;
            }
        }

        /// <summary>
        /// Пишет файл через временный файл рядом и замену (File.Replace), чтобы при сбое не остался обрезанный settings.json.
        /// При ошибке удаляет временный файл, пишет сбой в журнал и возвращает false.
        /// </summary>
        public static bool TryWriteAtomic(string filePath, string content, out string? error)
        {
            error = null;
            string? folder = Path.GetDirectoryName(filePath);
            string tempPath = filePath + ".tmp";
            try
            {
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(tempPath, content, new System.Text.UTF8Encoding(false));

                if (File.Exists(filePath))
                {
                    try
                    {
                        File.Replace(tempPath, filePath, null, true);
                    }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is PlatformNotSupportedException)
                    {
                        // File.Replace поддерживается не на всех файловых системах — заменяем копированием.
                        File.Copy(tempPath, filePath, true);
                        TryDelete(tempPath);
                    }
                }
                else
                {
                    File.Move(tempPath, filePath);
                }

                return true;
            }
            catch (Exception ex)
            {
                TryDelete(tempPath);
                Diagnostics.LogError("SettingsStore.Save", ex);
                error = ex.Message;
                return false;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
                // Временный файл не критичен.
            }
        }
    }

#if !NETFRAMEWORK
    public static class SettingsStore
    {
        public static string FolderPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LiteCross");

        public static string FilePath => Path.Combine(FolderPath, "settings.json");

        /// <summary>Язык интерфейса из settings.json (для сообщений до полной загрузки настроек).</summary>
        public static string PeekLanguage() => SettingsFile.PeekLanguage(FilePath);

        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            Converters = { new JsonStringEnumConverter() }
        };

        public static SettingsLoadResult Load()
        {
            Loc.SetLanguage(PeekLanguage());
            var result = new SettingsLoadResult { Settings = AppSettings.CreateDefault() };
            try
            {
                if (!File.Exists(FilePath)) return result;

                long length = new FileInfo(FilePath).Length;
                if (length > SettingsFile.MaxBytes)
                {
                    result.Settings = AppSettings.CreateDefault();
                    result.Warning = SettingsFile.QuarantineCorrupt(
                        FolderPath, FilePath,
                        Loc.T($"файл слишком большой: {length} байт", $"file is too large: {length} bytes"),
                        "SettingsStore.Load");
                    return result;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                Diagnostics.LogError("SettingsStore.Load (access)", ex);
                result.Warning = Loc.T(
                    $"Не удалось получить доступ к файлу настроек:\n{FilePath}\n{ex.Message}\n\n" +
                    "Загружены стандартные прицелы. Проверь права доступа к папке настроек.",
                    $"Could not access the settings file:\n{FilePath}\n{ex.Message}\n\n" +
                    "Default crosshairs have been loaded. Check permissions for the settings folder.");
                return result;
            }

            string text;
            try
            {
                text = File.ReadAllText(FilePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                Diagnostics.LogError("SettingsStore.Load (read)", ex);
                result.Warning = Loc.T(
                    $"Не удалось прочитать файл настроек:\n{FilePath}\n{ex.Message}\n\n" +
                    "Загружены стандартные прицелы. Проверь права доступа к папке настроек.",
                    $"Could not read the settings file:\n{FilePath}\n{ex.Message}\n\n" +
                    "Default crosshairs have been loaded. Check permissions for the settings folder.");
                return result;
            }

            try
            {
                var settings = JsonSerializer.Deserialize<AppSettings>(text, Options);
                if (settings == null) throw new JsonException(Loc.T("Файл настроек пустой или имеет неверный формат.", "The settings file is empty or has an invalid format."));
                settings.Normalize();
                Loc.SetLanguage(settings.Language);
                settings.Migrate();
                result.Settings = settings;
                return result;
            }
            catch (Exception ex)
            {
                Diagnostics.LogError("SettingsStore.Load (parse)", ex);
                result.Settings = AppSettings.CreateDefault();
                result.Warning = SettingsFile.QuarantineCorrupt(FolderPath, FilePath, ex.Message, "SettingsStore.Load");
                return result;
            }
        }

        public static SettingsSaveResult Save(AppSettings settings)
        {
            string json;
            try
            {
                json = JsonSerializer.Serialize(settings, Options);
            }
            catch (Exception ex)
            {
                Diagnostics.LogError("SettingsStore.Save (serialize)", ex);
                return new SettingsSaveResult
                {
                    Ok = false,
                    Error = Loc.T($"Не удалось подготовить настройки к сохранению: {ex.Message}",
                                  $"Could not prepare settings for saving: {ex.Message}")
                };
            }

            if (!SettingsFile.TryWriteAtomic(FilePath, json, out string? error))
            {
                return new SettingsSaveResult
                {
                    Ok = false,
                    Error = Loc.T($"Не удалось записать файл настроек:\n{FilePath}\n{error}",
                                  $"Could not write the settings file:\n{FilePath}\n{error}")
                };
            }

            return new SettingsSaveResult { Ok = true };
        }
    }
#else
    /// <summary>
    /// Сохранение настроек для сборки под .NET Framework (JavaScriptSerializer из System.Web.Extensions).
    /// Формат JSON совместим с основной сборкой .NET 8.
    /// </summary>
    public static class SettingsStore
    {
        public static string FolderPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LiteCross");

        public static string FilePath => Path.Combine(FolderPath, "settings.json");

        /// <summary>Язык интерфейса из settings.json (для сообщений до полной загрузки настроек).</summary>
        public static string PeekLanguage() => SettingsFile.PeekLanguage(FilePath);

        private static readonly JavaScriptSerializer Serializer = new()
        {
            MaxJsonLength = (int)SettingsFile.MaxBytes
        };

        public sealed class ProfileDto
        {
            public string Name { get; set; } = Loc.T("Новый прицел", "New crosshair");
            public string? Author { get; set; }
            public string Game { get; set; } = "Разное";
            public string Style { get; set; } = "Cross";
            public string ColorHex { get; set; } = "#3DFF8B";
            public string OutlineColorHex { get; set; } = "#000000";
            public string? DotColorHex { get; set; }
            public string? ImageKey { get; set; }
            public string? PixelData { get; set; }
            public int Thickness { get; set; } = 2;
            public int Length { get; set; } = 9;
            public int Gap { get; set; } = 4;
            public int DotSize { get; set; }
            public int OutlineThickness { get; set; } = 1;
            public int Opacity { get; set; } = 100;
            public int OffsetX { get; set; }
            public int OffsetY { get; set; }
            public string? MonitorDeviceName { get; set; }
        }

        public sealed class SettingsDto
        {
            public bool OverlayEnabled { get; set; } = true;
            public int ActiveProfileIndex { get; set; }
            public string ToggleHotkey { get; set; } = "F8";
            public string NextProfileHotkey { get; set; } = "F9";
            public bool CloseToTray { get; set; } = true;
            public string? Language { get; set; }
            public List<ProfileDto>? Profiles { get; set; }
            public int PresetsVersion { get; set; }
            public string? SelectedCursor { get; set; }
            public bool CursorsBadgeSeen { get; set; }
        }

        public static SettingsLoadResult Load()
        {
            Loc.SetLanguage(PeekLanguage());
            var result = new SettingsLoadResult { Settings = AppSettings.CreateDefault() };
            try
            {
                if (!File.Exists(FilePath)) return result;

                long length = new FileInfo(FilePath).Length;
                if (length > SettingsFile.MaxBytes)
                {
                    result.Settings = AppSettings.CreateDefault();
                    result.Warning = SettingsFile.QuarantineCorrupt(
                        FolderPath, FilePath,
                        Loc.T($"файл слишком большой: {length} байт", $"file is too large: {length} bytes"),
                        "SettingsStore.Load");
                    return result;
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                Diagnostics.LogError("SettingsStore.Load (access)", ex);
                result.Warning = Loc.T(
                    $"Не удалось получить доступ к файлу настроек:\n{FilePath}\n{ex.Message}\n\n" +
                    "Загружены стандартные прицелы. Проверь права доступа к папке настроек.",
                    $"Could not access the settings file:\n{FilePath}\n{ex.Message}\n\n" +
                    "Default crosshairs have been loaded. Check permissions for the settings folder.");
                return result;
            }

            string text;
            try
            {
                text = File.ReadAllText(FilePath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                Diagnostics.LogError("SettingsStore.Load (read)", ex);
                result.Warning = Loc.T(
                    $"Не удалось прочитать файл настроек:\n{FilePath}\n{ex.Message}\n\n" +
                    "Загружены стандартные прицелы. Проверь права доступа к папке настроек.",
                    $"Could not read the settings file:\n{FilePath}\n{ex.Message}\n\n" +
                    "Default crosshairs have been loaded. Check permissions for the settings folder.");
                return result;
            }

            try
            {
                var dto = Serializer.Deserialize<SettingsDto>(text);
                if (dto == null) throw new InvalidOperationException(Loc.T("Файл настроек пустой или имеет неверный формат.", "The settings file is empty or has an invalid format."));

                var settings = new AppSettings
                {
                    OverlayEnabled = dto.OverlayEnabled,
                    ActiveProfileIndex = dto.ActiveProfileIndex,
                    ToggleHotkey = dto.ToggleHotkey ?? "F8",
                    NextProfileHotkey = dto.NextProfileHotkey ?? "F9",
                    CloseToTray = dto.CloseToTray,
                    Language = Loc.Normalize(dto.Language),
                    PresetsVersion = dto.PresetsVersion,
                    SelectedCursor = dto.SelectedCursor,
                    CursorsBadgeSeen = dto.CursorsBadgeSeen,
                    Profiles = new List<CrosshairProfile>()
                };

                if (dto.Profiles != null)
                {
                    foreach (var p in dto.Profiles)
                    {
                        if (p == null) continue;
                        if (!Enum.TryParse<CrosshairStyle>(p.Style, true, out var style)) style = CrosshairStyle.Cross;
                        settings.Profiles.Add(new CrosshairProfile
                        {
                            Name = p.Name ?? Loc.T("Прицел", "Crosshair"),
                            Author = p.Author,
                            Game = p.Game ?? GameCatalog.General,
                            Style = style,
                            ColorHex = p.ColorHex ?? "#3DFF8B",
                            OutlineColorHex = p.OutlineColorHex ?? "#000000",
                            DotColorHex = p.DotColorHex,
                            ImageKey = p.ImageKey,
                            PixelData = p.PixelData,
                            Thickness = p.Thickness,
                            Length = p.Length,
                            Gap = p.Gap,
                            DotSize = p.DotSize,
                            OutlineThickness = p.OutlineThickness,
                            Opacity = p.Opacity,
                            OffsetX = p.OffsetX,
                            OffsetY = p.OffsetY,
                            MonitorDeviceName = p.MonitorDeviceName
                        });
                    }
                }

                settings.Normalize();
                Loc.SetLanguage(settings.Language);
                settings.Migrate();
                result.Settings = settings;
                return result;
            }
            catch (Exception ex)
            {
                Diagnostics.LogError("SettingsStore.Load (parse)", ex);
                result.Settings = AppSettings.CreateDefault();
                result.Warning = SettingsFile.QuarantineCorrupt(FolderPath, FilePath, ex.Message, "SettingsStore.Load");
                return result;
            }
        }

        public static SettingsSaveResult Save(AppSettings settings)
        {
            string json;
            try
            {
                var dto = new SettingsDto
                {
                    OverlayEnabled = settings.OverlayEnabled,
                    ActiveProfileIndex = settings.ActiveProfileIndex,
                    ToggleHotkey = settings.ToggleHotkey,
                    NextProfileHotkey = settings.NextProfileHotkey,
                    CloseToTray = settings.CloseToTray,
                    Language = settings.Language,
                    PresetsVersion = settings.PresetsVersion,
                    SelectedCursor = settings.SelectedCursor,
                    CursorsBadgeSeen = settings.CursorsBadgeSeen,
                    Profiles = settings.Profiles.Select(p => new ProfileDto
                    {
                        Name = p.Name,
                        Author = p.Author,
                        Game = p.Game,
                        Style = p.Style.ToString(),
                        ColorHex = p.ColorHex,
                        OutlineColorHex = p.OutlineColorHex,
                        DotColorHex = p.DotColorHex,
                        ImageKey = p.ImageKey,
                        PixelData = p.PixelData,
                        Thickness = p.Thickness,
                        Length = p.Length,
                        Gap = p.Gap,
                        DotSize = p.DotSize,
                        OutlineThickness = p.OutlineThickness,
                        Opacity = p.Opacity,
                        OffsetX = p.OffsetX,
                        OffsetY = p.OffsetY,
                        MonitorDeviceName = p.MonitorDeviceName
                    }).ToList()
                };

                json = Serializer.Serialize(dto);
            }
            catch (Exception ex)
            {
                Diagnostics.LogError("SettingsStore.Save (serialize)", ex);
                return new SettingsSaveResult
                {
                    Ok = false,
                    Error = Loc.T($"Не удалось подготовить настройки к сохранению: {ex.Message}",
                                  $"Could not prepare settings for saving: {ex.Message}")
                };
            }

            if (!SettingsFile.TryWriteAtomic(FilePath, json, out string? error))
            {
                return new SettingsSaveResult
                {
                    Ok = false,
                    Error = Loc.T($"Не удалось записать файл настроек:\n{FilePath}\n{error}",
                                  $"Could not write the settings file:\n{FilePath}\n{error}")
                };
            }

            return new SettingsSaveResult { Ok = true };
        }
    }
#endif
}
