using System.IO.Compression;
using Microsoft.Win32;

namespace LiteCross;

/// <summary>Схема системных курсоров Windows: файлы .cur/.ani для каждой роли курсора.</summary>
public sealed class CursorScheme
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;

    /// <summary>Относительный путь к указателю (для превью карточки), например "lightsout/ol_pointer.cur".</summary>
    public string PointerFile { get; set; } = string.Empty;

    /// <summary>Соответствие «роль в реестре Windows → относительный путь файла курсора».</summary>
    public IReadOnlyDictionary<string, string> RoleFiles { get; set; } = new Dictionary<string, string>();
}

/// <summary>Встроенные схемы курсоров из наборов OutLier Lightsout v2 (базовый и 14 цветов указателя), OutLier и Modest Dark.</summary>
public static class CursorCatalog
{
    /// <summary>Роли курсоров в порядке стандартного списка Windows (Control Panel → Cursors → Schemes).</summary>
    public static readonly string[] RoleOrder =
    {
        "Arrow", "Help", "AppStarting", "Wait", "Crosshair", "IBeam", "NWPen", "No",
        "SizeNS", "SizeWE", "SizeNWSE", "SizeNESW", "SizeAll", "UpArrow", "Hand", "Pin", "Person"
    };

    private static readonly (string Key, string Title)[] BonusColors =
    {
        ("aurora", "Aurora"),
        ("blue-deep", "Blue Deep"),
        ("blue-ice", "Blue Ice"),
        ("blue-indigo", "Blue Indigo"),
        ("blue-sky", "Blue Sky"),
        ("candy", "Candy"),
        ("gold", "Gold"),
        ("grape", "Grape"),
        ("lava", "Lava"),
        ("lime", "Lime"),
        ("mint", "Mint"),
        ("peach", "Peach"),
        ("rose", "Rose"),
        ("sunset", "Sunset")
    };

    public static readonly IReadOnlyList<CursorScheme> Schemes;

    static CursorCatalog()
    {
        var list = new List<CursorScheme>();

        // OutLier Lightsout v2: базовый указатель + 14 цветовых вариантов из папки Bonus.
        list.Add(MakeLightsout("lightsout", "OutLier Lightsout v2", "Базовый · 17 курсоров", "lightsout/ol_pointer.cur"));
        foreach (var (key, title) in BonusColors)
        {
            list.Add(MakeLightsout(
                "lightsout-" + key,
                title,
                "Lightsout v2 · цвет указателя",
                "lightsout/bonus/ol_pointer_" + key + ".cur"));
        }

        list.Add(MakeOutlier());
        list.Add(MakeModest());
        Schemes = list;
    }

    public static CursorScheme? Find(string? id) =>
        string.IsNullOrEmpty(id) ? null : Schemes.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.Ordinal));

    private static CursorScheme MakeLightsout(string id, string title, string subtitle, string pointer) => new()
    {
        Id = id,
        Title = title,
        Subtitle = subtitle,
        PointerFile = pointer,
        RoleFiles = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Arrow"] = pointer,
            ["Help"] = "lightsout/ol_help.cur",
            ["AppStarting"] = "lightsout/ol_working.ani",
            ["Wait"] = "lightsout/ol_busy.ani",
            ["Crosshair"] = "lightsout/ol_precise2.cur",
            ["IBeam"] = "lightsout/ol_text.cur",
            ["NWPen"] = "lightsout/ol_pen.cur",
            ["No"] = "lightsout/ol_unavailable.cur",
            ["SizeNS"] = "lightsout/ol_vertical.cur",
            ["SizeWE"] = "lightsout/ol_horizontal.cur",
            ["SizeNWSE"] = "lightsout/ol_diag2.cur",
            ["SizeNESW"] = "lightsout/ol_diag1.cur",
            ["SizeAll"] = "lightsout/ol_move.cur",
            ["UpArrow"] = "lightsout/ol_alternate.cur",
            ["Hand"] = "lightsout/ol_point.cur",
            ["Pin"] = "lightsout/ol_pin.cur",
            ["Person"] = "lightsout/ol_person.cur"
        }
    };

    private static CursorScheme MakeOutlier() => new()
    {
        Id = "outlier",
        Title = "OutLier",
        Subtitle = "Исходный набор · 17 курсоров",
        PointerFile = "outlier/ol_pointer.cur",
        RoleFiles = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Arrow"] = "outlier/ol_pointer.cur",
            ["Help"] = "outlier/ol_help.cur",
            ["AppStarting"] = "outlier/ol_working.ani",
            ["Wait"] = "outlier/ol_busy.ani",
            ["Crosshair"] = "outlier/ol_precise.cur",
            ["IBeam"] = "outlier/ol_text.cur",
            ["NWPen"] = "outlier/ol_pen.cur",
            ["No"] = "outlier/ol_unavailable.cur",
            ["SizeNS"] = "outlier/ol_vertical.cur",
            ["SizeWE"] = "outlier/ol_horizontal.cur",
            ["SizeNWSE"] = "outlier/ol_diag1.cur",
            ["SizeNESW"] = "outlier/ol_diag2.cur",
            ["SizeAll"] = "outlier/ol_move.cur",
            ["UpArrow"] = "outlier/ol_alternate.cur",
            ["Hand"] = "outlier/ol_point.cur",
            ["Pin"] = "outlier/ol_pin.cur",
            ["Person"] = "outlier/ol_person.cur"
        }
    };

    private static CursorScheme MakeModest() => new()
    {
        Id = "modest-dark",
        Title = "Modest Dark",
        Subtitle = "Тёмный минимализм · 17 курсоров",
        PointerFile = "modest-dark/pointer.cur",
        RoleFiles = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Arrow"] = "modest-dark/pointer.cur",
            ["Help"] = "modest-dark/help.cur",
            ["AppStarting"] = "modest-dark/working.ani",
            ["Wait"] = "modest-dark/busy.ani",
            ["Crosshair"] = "modest-dark/precision.cur",
            ["IBeam"] = "modest-dark/beam.cur",
            ["NWPen"] = "modest-dark/handwriting.cur",
            ["No"] = "modest-dark/unavailable.cur",
            ["SizeNS"] = "modest-dark/vert.cur",
            ["SizeWE"] = "modest-dark/horz.cur",
            ["SizeNWSE"] = "modest-dark/dgn1.cur",
            ["SizeNESW"] = "modest-dark/dgn2.cur",
            ["SizeAll"] = "modest-dark/move.cur",
            ["UpArrow"] = "modest-dark/alternate.cur",
            ["Hand"] = "modest-dark/link.cur",
            ["Pin"] = "modest-dark/pin.cur",
            ["Person"] = "modest-dark/person.cur"
        }
    };
}

/// <summary>Применение встроенных схем курсоров к Windows: распаковка файлов, запись HKCU\Control Panel\Cursors и SPI_SETCURSORS.</summary>
public static class CursorManager
{
    private const string PackResourceName = "LiteCross.Cursors.zip";
    private const string PackVersion = "1";
    private const string CursorsRegistryPath = @"Control Panel\Cursors";

    /// <summary>Стандартная схема Windows (Aero): роль → файл в %SystemRoot%\cursors; пустая строка — встроенный курсор Windows.</summary>
    private static readonly (string Role, string File)[] StandardRoles =
    {
        ("Arrow", "aero_arrow.cur"),
        ("Help", "aero_helpsel.cur"),
        ("AppStarting", "aero_working.ani"),
        ("Wait", "aero_busy.ani"),
        ("Crosshair", ""),
        ("IBeam", ""),
        ("NWPen", "aero_pen.cur"),
        ("No", "aero_unavail.cur"),
        ("SizeNS", "aero_ns.cur"),
        ("SizeWE", "aero_ew.cur"),
        ("SizeNWSE", "aero_nwse.cur"),
        ("SizeNESW", "aero_nesw.cur"),
        ("SizeAll", "aero_move.cur"),
        ("UpArrow", "aero_up.cur"),
        ("Hand", "aero_link.cur"),
        ("Pin", "aero_pin.cur"),
        ("Person", "aero_person.cur")
    };

    private static bool _extracted;

    /// <summary>Папка, куда распаковываются встроенные файлы курсоров.</summary>
    public static string RootFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LiteCross", "cursors");

    private static string VersionMarker => Path.Combine(RootFolder, ".version");

    private static string WindowsCursorsFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.Windows), "cursors");

    /// <summary>Путь к стандартному указателю Windows — для превью карточки «Стандартный».</summary>
    public static string StandardPointerPath => Path.Combine(WindowsCursorsFolder, "aero_arrow.cur");

    /// <summary>Полный путь к файлу указателя схемы (для превью и применения).</summary>
    public static string PointerPath(CursorScheme scheme) =>
        Path.Combine(RootFolder, scheme.PointerFile.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Распаковывает встроенный архив курсоров в %LOCALAPPDATA%\LiteCross\cursors (один раз на версию архива).</summary>
    public static string EnsureExtracted()
    {
        string root = RootFolder;
        try
        {
            bool upToDate = _extracted && File.Exists(VersionMarker) &&
                            string.Equals(File.ReadAllText(VersionMarker).Trim(), PackVersion, StringComparison.Ordinal);
            if (!upToDate)
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
                Directory.CreateDirectory(root);

                var asm = typeof(CursorManager).Assembly;
                using var stream = asm.GetManifestResourceStream(PackResourceName);
                if (stream != null)
                {
                    using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                    foreach (var entry in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name)) continue; // запись-папка
                        string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                        string destination = Path.Combine(root, relative);
                        string? dir = Path.GetDirectoryName(destination);
                        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                        using var entryStream = entry.Open();
                        using var fileStream = File.Create(destination);
                        entryStream.CopyTo(fileStream);
                    }
                }

                File.WriteAllText(VersionMarker, PackVersion);
            }

            _extracted = true;
        }
        catch (Exception ex)
        {
            Diagnostics.LogError("CursorManager.EnsureExtracted", ex);
        }

        return root;
    }

    /// <summary>Применяет схему курсоров; scheme == null — возвращает стандартные курсоры Windows (Aero).</summary>
    public static bool Apply(CursorScheme? scheme, out string? error)
    {
        error = null;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(CursorsRegistryPath, writable: true)
                            ?? Registry.CurrentUser.CreateSubKey(CursorsRegistryPath);
            if (key == null)
            {
                error = "Не удалось открыть раздел реестра курсоров Windows.";
                return false;
            }

            if (scheme == null)
            {
                foreach (var (role, file) in StandardRoles)
                {
                    string value = file.Length == 0 ? string.Empty : Path.Combine(WindowsCursorsFolder, file);
                    key.SetValue(role, value, RegistryValueKind.String);
                }

                key.SetValue("precisionhair", string.Empty, RegistryValueKind.String);
            }
            else
            {
                string root = EnsureExtracted();
                foreach (var role in CursorCatalog.RoleOrder)
                {
                    if (!scheme.RoleFiles.TryGetValue(role, out string? relative)) continue;
                    string full = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
                    key.SetValue(role, full, RegistryValueKind.String);
                }

                if (scheme.RoleFiles.TryGetValue("Crosshair", out string? cross))
                {
                    key.SetValue("precisionhair",
                        Path.Combine(root, cross.Replace('/', Path.DirectorySeparatorChar)),
                        RegistryValueKind.String);
                }
            }

            if (!Native.SystemParametersInfo(Native.SPI_SETCURSORS, 0, IntPtr.Zero, Native.SPIF_SENDCHANGE))
            {
                error = "Windows не применил новую схему курсоров.";
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            Diagnostics.LogError("CursorManager.Apply", ex);
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Проверяет, что сейчас применена стандартная схема курсоров Windows (Aero).</summary>
    public static bool IsStandardApplied()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(CursorsRegistryPath);
            if (key?.GetValue("Arrow") is not string arrow || string.IsNullOrWhiteSpace(arrow)) return false;
            return string.Equals(arrow.Trim(), StandardPointerPath, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Определяет, какая из встроенных схем сейчас применена (по значению Arrow в реестре). null — не наша схема.</summary>
    public static string? DetectAppliedSchemeId()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(CursorsRegistryPath);
            if (key?.GetValue("Arrow") is not string arrow || string.IsNullOrWhiteSpace(arrow)) return null;
            string arrowPath = arrow.Trim();
            foreach (var scheme in CursorCatalog.Schemes)
            {
                string expected = PointerPath(scheme);
                if (string.Equals(arrowPath, expected, StringComparison.OrdinalIgnoreCase)) return scheme.Id;
            }
        }
        catch (Exception ex)
        {
            Diagnostics.LogError("CursorManager.DetectAppliedSchemeId", ex);
        }

        return null;
    }
}

/// <summary>Кэш загруженных HCURSOR для превью карточек раздела «Курсоры».</summary>
internal static class CursorPreview
{
    private const int PreviewSize = 64;
    private static readonly Dictionary<string, IntPtr> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static void Draw(Graphics g, string path, RectangleF area)
    {
        if (string.IsNullOrEmpty(path)) return;
        if (!Cache.TryGetValue(path, out IntPtr handle))
        {
            handle = IntPtr.Zero;
            try
            {
                if (File.Exists(path))
                    handle = Native.LoadImage(IntPtr.Zero, path, Native.IMAGE_CURSOR, 0, 0, Native.LR_LOADFROMFILE);
            }
            catch
            {
                handle = IntPtr.Zero;
            }

            Cache[path] = handle;
        }

        if (handle == IntPtr.Zero) return;

        float x = area.X + (area.Width - PreviewSize) / 2f;
        float y = area.Y + (area.Height - PreviewSize) / 2f;
        IntPtr hdc = g.GetHdc();
        try
        {
            Native.DrawIconEx(hdc, (int)Math.Round(x), (int)Math.Round(y), handle, PreviewSize, PreviewSize, 0, IntPtr.Zero, Native.DI_NORMAL);
        }
        finally
        {
            g.ReleaseHdc(hdc);
        }
    }
}
