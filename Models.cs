#if !NETFRAMEWORK
using System.Text.Json.Serialization;
#endif

namespace LiteCross;

#if !NETFRAMEWORK
[JsonConverter(typeof(JsonStringEnumConverter))]
#endif
public enum CrosshairStyle
{
    Cross,
    Dot,
    Circle,
    TShape,
    X,
    CrossCore,
    DashedRing,
    Chevron,
    DiscCross,
    DashCross,
    Blocks,
    Image,
    Pixel
}

public static class CrosshairStyleInfo
{
    public static readonly CrosshairStyle[] All =
    {
        CrosshairStyle.Cross,
        CrosshairStyle.Dot,
        CrosshairStyle.Circle,
        CrosshairStyle.TShape,
        CrosshairStyle.X,
        CrosshairStyle.CrossCore,
        CrosshairStyle.DashedRing,
        CrosshairStyle.Chevron,
        CrosshairStyle.DiscCross,
        CrosshairStyle.DashCross,
        CrosshairStyle.Blocks,
        CrosshairStyle.Image,
        CrosshairStyle.Pixel
    };

    public static string DisplayName(this CrosshairStyle style) => DisplayNameIn(style, Loc.IsEnglish);

    /// <summary>Название стиля на выбранном языке: нужно и для поиска по обоим языкам.</summary>
    public static string DisplayNameIn(this CrosshairStyle style, bool english) => style switch
    {
        CrosshairStyle.Cross => english ? "Cross" : "Крест",
        CrosshairStyle.Dot => english ? "Dot" : "Точка",
        CrosshairStyle.Circle => english ? "Circle" : "Круг",
        CrosshairStyle.TShape => english ? "T-shape" : "T-образный",
        CrosshairStyle.X => english ? "X shape" : "X-образный",
        CrosshairStyle.CrossCore => english ? "Cross with core" : "Крест с ядром",
        CrosshairStyle.DashedRing => english ? "Dashed ring" : "Пунктирное кольцо",
        CrosshairStyle.Chevron => english ? "Chevron" : "Шеврон",
        CrosshairStyle.DiscCross => english ? "Glow with cross" : "Свечение с крестом",
        CrosshairStyle.DashCross => english ? "Block cross" : "Крест из блоков",
        CrosshairStyle.Blocks => english ? "Blocks" : "Блоки",
        CrosshairStyle.Image => english ? "Image" : "Картинка",
        CrosshairStyle.Pixel => english ? "Pixel art" : "Пиксель-арт",
        _ => english ? "Cross" : "Крест"
    };
}

/// <summary>Игровые разделы галереи. «Разное» — прицелы без привязки к конкретной игре.</summary>
public static class GameCatalog
{
    public const string Rust = "Rust";
    public const string Fortnite = "Fortnite";
    public const string RobRun = "Rob Run";
    public const string General = "Разное";

    /// <summary>Порядок разделов в галерее и списке выбора игры в редакторе.</summary>
    public static readonly string[] Games = { Rust, Fortnite, RobRun, General };

    public static string Canonical(string? game)
    {
        if (string.IsNullOrWhiteSpace(game)) return General;
        string g = game!.Trim();
        foreach (var known in Games)
        {
            if (string.Equals(known, g, StringComparison.OrdinalIgnoreCase)) return known;
        }

        return General;
    }

    public static string Of(CrosshairProfile? profile) => Canonical(profile?.Game);

    /// <summary>Название раздела для интерфейса: «Разное» в английском интерфейсе — «Other».</summary>
    public static string DisplayName(string? game)
    {
        string canonical = Canonical(game);
        return canonical == General ? Loc.T(General, "Other") : canonical;
    }

    /// <summary>Цветовой акцент раздела (точка в чипе галереи).</summary>
    public static Color ColorOf(string? game) => Canonical(game) switch
    {
        Rust => Color.FromArgb(214, 96, 53),
        Fortnite => Color.FromArgb(123, 108, 255),
        RobRun => Color.FromArgb(53, 208, 255),
        _ => Color.FromArgb(138, 146, 163)
    };
}

public static class HotkeyUtil
{
    public static readonly string[] Names =
    {
        "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12"
    };

    public static bool IsValid(string? name) => Array.IndexOf(Names, name) >= 0;

    public static uint ToVirtualKey(string? name)
    {
        int idx = Array.IndexOf(Names, name);
        return idx < 0 ? 0u : (uint)(0x70 + idx);
    }
}

public sealed class CrosshairProfile
{
    public string Name { get; set; } = Loc.T("Новый прицел", "New crosshair");

    /// <summary>Ник стримера/автора, чей прицел взят за основу. Показывается в левом верхнем углу превью.</summary>
    public string? Author { get; set; }

    /// <summary>Игровой раздел: Rust, Fortnite, Rob Run или Разное.</summary>
    public string Game { get; set; } = GameCatalog.General;

    public CrosshairStyle Style { get; set; } = CrosshairStyle.Cross;
    public string ColorHex { get; set; } = "#3DFF8B";
    public string OutlineColorHex { get; set; } = "#000000";

    /// <summary>Дополнительный цвет: точка, ядро креста или крест на диске. null — как основной цвет.</summary>
    public string? DotColorHex { get; set; }

    /// <summary>Ключ встроенной картинки для стиля Image (ellen_joe, tsubasa, anime_girl, rust_*).</summary>
    public string? ImageKey { get; set; }

    /// <summary>
    /// Пиксельная картинка для стиля Pixel: строки через «/», пиксели через пробел
    /// (RRGGBB — цвет, «-» — прозрачный). Рисуется квадратами scale×scale, при scale = 1 — пиксель в пиксель.
    /// </summary>
    public string? PixelData { get; set; }

    public int Thickness { get; set; } = 2;
    public int Length { get; set; } = 9;
    public int Gap { get; set; } = 4;
    public int DotSize { get; set; } = 0;
    public int OutlineThickness { get; set; } = 1;
    public int Opacity { get; set; } = 100;
    public int OffsetX { get; set; } = 0;
    public int OffsetY { get; set; } = 0;
    public string? MonitorDeviceName { get; set; }

    public CrosshairProfile Clone() => (CrosshairProfile)MemberwiseClone();

    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(Name)) Name = Loc.T("Прицел", "Crosshair");
        Author = string.IsNullOrWhiteSpace(Author) ? null : Author!.Trim();
        Game = GameCatalog.Canonical(Game);
        ColorHex = Theme.NormalizeHex(ColorHex, "#3DFF8B");
        OutlineColorHex = Theme.NormalizeHex(OutlineColorHex, "#000000");
        DotColorHex = string.IsNullOrWhiteSpace(DotColorHex) ? null : Theme.NormalizeHex(DotColorHex, "#FFFFFF");
        ImageKey = string.IsNullOrWhiteSpace(ImageKey) ? null : ImageKey!.Trim();
        PixelData = string.IsNullOrWhiteSpace(PixelData) ? null : PixelData!.Trim();
        Thickness = Math.Clamp(Thickness, 1, 12);
        Length = Math.Clamp(Length, 0, 40);
        Gap = Math.Clamp(Gap, 0, 30);
        DotSize = Math.Clamp(DotSize, 0, 40);
        OutlineThickness = Math.Clamp(OutlineThickness, 0, 6);
        Opacity = Math.Clamp(Opacity, 10, 100);
        OffsetX = Math.Clamp(OffsetX, -2000, 2000);
        OffsetY = Math.Clamp(OffsetY, -2000, 2000);
    }
}

public sealed partial class AppSettings
{
    public bool OverlayEnabled { get; set; } = true;
    public int ActiveProfileIndex { get; set; }
    public string ToggleHotkey { get; set; } = "F8";
    public string NextProfileHotkey { get; set; } = "F9";
    public bool CloseToTray { get; set; } = true;

    /// <summary>Язык интерфейса: ru (по умолчанию) или en.</summary>
    public string Language { get; set; } = Loc.Russian;

    public List<CrosshairProfile> Profiles { get; set; } = new();

    /// <summary>
    /// Версия набора стандартных профилей. 0/1 — без прицелов стримеров, 2 — без прицелов «В тренде»,
    /// 3 — без разделов игр и прицелов Rust со скриншота, 6 — из набора убраны 12 прицелов,
    /// которые пользователь прислал на скриншотах (AIMBOT-кресты, блоки Recoil, ROB RUN-«по мотивам» и др.).
    /// </summary>
    public int PresetsVersion { get; set; }

    /// <summary>Id выбранной схемы системных курсоров (см. CursorCatalog); null — стандартные курсоры Windows.</summary>
    public string? SelectedCursor { get; set; }

    /// <summary>Раздел «Курсоры» уже открывали — бейдж «Новое» в меню больше не показываем.</summary>
    public bool CursorsBadgeSeen { get; set; }

    private const int CurrentPresetsVersion = 6;

    private static CrosshairProfile P(
        string name, CrosshairStyle style, string color, int thickness, int length,
        int gap, int dot, int outline, int opacity = 100, string? author = null,
        string? dotColor = null, string? imageKey = null, string? outlineColor = null,
        string? game = null, string? pixelData = null) => new()
        {
            Name = name,
            Author = author,
            Game = game ?? GameCatalog.General,
            Style = style,
            ColorHex = color,
            OutlineColorHex = outlineColor ?? "#000000",
            DotColorHex = dotColor,
            ImageKey = imageKey,
            PixelData = pixelData,
            Thickness = thickness,
            Length = length,
            Gap = gap,
            DotSize = dot,
            OutlineThickness = outline,
            Opacity = opacity
        };

    /// <summary>
    /// Прицелы с галереи Crosshair X («В тренде»), снятые со скриншота пользователя.
    /// Форма, цвета, толщина и пропорции подобраны попиксельно по превью карточек;
    /// прицелы-картинки (ellen joe, Tsubasa, аниме-девушка) встроены как изображения,
    /// вырезанные из того же скриншота.
    /// </summary>
    public static List<CrosshairProfile> CreateTrendPresets() => new()
    {
        P("MrSavage AR/SMG/PISTOL", CrosshairStyle.Cross, "#04FF19", 2, 5, 2, 0, 0, game: GameCatalog.Fortnite),
        P("MrSavage", CrosshairStyle.CrossCore, "#F72828", 4, 5, 0, 0, 0, dotColor: "#FFFFFF", game: GameCatalog.Fortnite),
        P("Rezon ay", CrosshairStyle.CrossCore, "#2828F7", 4, 5, 0, 0, 0, dotColor: "#FFFFFF", game: GameCatalog.Fortnite),
        P("MrLust", CrosshairStyle.Cross, "#FFFFFF", 2, 4, 2, 0, 0, game: GameCatalog.Fortnite),
        P("123", CrosshairStyle.Cross, "#FF0000", 2, 4, 0, 0, 0, game: GameCatalog.Fortnite),
        P("MrSavage - Shotgun", CrosshairStyle.DashedRing, "#F50202", 2, 11, 0, 3, 0, dotColor: "#05FF00", game: GameCatalog.Fortnite),
        P("Crosshair for RUST", CrosshairStyle.Cross, "#06DA09", 2, 3, 2, 0, 0, game: GameCatalog.Rust),
        P("Obsidian Burst", CrosshairStyle.Chevron, "#0B0505", 2, 6, 4, 4, 0),
        P("DIG Khanada", CrosshairStyle.CrossCore, "#2828F7", 4, 5, 0, 0, 0, dotColor: "#FFFFFF", game: GameCatalog.Fortnite),
        P("Vaybae", CrosshairStyle.Cross, "#FFFFFF", 2, 3, 0, 0, 0, game: GameCatalog.Fortnite),
        P("Center O", CrosshairStyle.Dot, "#FF0000", 1, 0, 0, 2, 0),
        P("simpledot", CrosshairStyle.Dot, "#00F3FF", 1, 0, 0, 8, 0),
        P("ellen joe", CrosshairStyle.Image, "#FFFFFF", 1, 0, 0, 0, 0, imageKey: "ellen_joe"),
        P("Tsubasa [ANIMATED]", CrosshairStyle.Image, "#FFFFFF", 1, 0, 0, 0, 0, imageKey: "tsubasa", game: GameCatalog.Fortnite),
        P("Fortnite aimbot", CrosshairStyle.Cross, "#FFFFFF", 2, 3, 0, 0, 0, game: GameCatalog.Fortnite),
        P("dot-5x5-white-stroke", CrosshairStyle.Dot, "#FFFFFF", 1, 0, 0, 3, 1, outlineColor: "#111111"),
        // Нижний ряд скриншота обрезан — названия не видны, поэтому даны описательные имена.
        P("Кольцо с жёлтой точкой", CrosshairStyle.Circle, "#FFFFFF", 3, 4, 2, 3, 0, dotColor: "#F7EF5D"),
        P("Красный плюс в обводке", CrosshairStyle.Cross, "#FF0000", 2, 3, 0, 0, 1),
        P("Белый крест с тенью", CrosshairStyle.CrossCore, "#FFFFFF", 3, 2, 0, 0, 1, dotColor: "#101010"),
        P("Аниме-девушка", CrosshairStyle.Image, "#FFFFFF", 1, 0, 0, 0, 0, imageKey: "anime_girl"),
        P("Бирюзовый плюс", CrosshairStyle.Cross, "#33FAFA", 2, 2, 1, 0, 0)
    };

    /// <summary>
    /// Прицелы стримеров Rust. Форма, цвет и идея взяты из открытых описаний
    /// прицелов в Steam Workshop (Crosshair X); числовые параметры — приближение, а не точный конфиг автора.
    /// </summary>
    public static List<CrosshairProfile> CreateStreamerPresets() => new()
    {
        // Rust
        P("Willjum", CrosshairStyle.Cross, "#FFFFFF", 2, 6, 2, 0, 1, author: "Willjum", game: GameCatalog.Rust),
        P("Gramz", CrosshairStyle.Cross, "#B388FF", 2, 8, 3, 0, 1, author: "Gramz", game: GameCatalog.Rust),
        P("aloneinkopsa", CrosshairStyle.Circle, "#3DFF8B", 2, 8, 0, 3, 1, author: "aloneinkopsa", game: GameCatalog.Rust)
    };

    public static AppSettings CreateDefault() => new()
    {
        OverlayEnabled = true,
        ActiveProfileIndex = 0,
        ToggleHotkey = "F8",
        NextProfileHotkey = "F9",
        CloseToTray = true,
        PresetsVersion = CurrentPresetsVersion,
        Profiles = CreateTrendPresets().Concat(CreateStreamerPresets()).Concat(new List<CrosshairProfile>
        {
            P("Минимал", CrosshairStyle.Dot, "#FFFFFF", 2, 0, 0, 5, 1),
            P("Кольцо", CrosshairStyle.Circle, "#FF9F1C", 2, 12, 0, 0, 1),
            P("T-образный", CrosshairStyle.TShape, "#FF4FD8", 2, 9, 4, 0, 1),
            P("X-прицел", CrosshairStyle.X, "#FF4D4D", 2, 8, 5, 0, 1),
            P("Снайпер", CrosshairStyle.Cross, "#FFE14D", 1, 16, 8, 2, 1),
            P("Неон", CrosshairStyle.Circle, "#B388FF", 2, 9, 0, 3, 1)
        }).Concat(CreateRustPresets()).ToList()
    };

    /// <summary>Добавляет новые стандартные профили в уже сохранённые настройки, не трогая профили пользователя.</summary>
    public void Migrate()
    {
        if (PresetsVersion >= CurrentPresetsVersion) return;

        if (PresetsVersion < 2)
        {
            foreach (var preset in CreateStreamerPresets()) AddIfMissing(preset);
        }

        if (PresetsVersion < 3)
        {
            foreach (var preset in CreateTrendPresets()) AddIfMissing(preset);
        }

        if (PresetsVersion < 4)
        {
            // В старых настройках у профилей не было раздела — возвращаем игры известным стандартным прицелам.
            var known = CreateTrendPresets().Concat(CreateStreamerPresets()).ToList();
            foreach (var p in Profiles)
            {
                var match = known.FirstOrDefault(k =>
                    string.Equals(k.Name, p.Name, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(k.Author, p.Author, StringComparison.OrdinalIgnoreCase));
                if (match != null && !string.Equals(match.Game, GameCatalog.General, StringComparison.Ordinal))
                {
                    p.Game = match.Game;
                }
            }

            foreach (var preset in CreateRustPresets()) AddIfMissing(preset);
        }

        if (PresetsVersion < 6)
        {
            // Версия 6: убираем из галереи только те стандартные прицелы, которые пользователь прислал на скриншотах.
            // Остальные стандартные и все пользовательские профили остаются нетронутыми.
            var removed = new (string Name, string? Author, string Game)[]
            {
                ("FORTNITE AIMBOT", null, GameCatalog.Fortnite),
                ("Fortnite aim", null, GameCatalog.Fortnite),
                ("Rob Run AIMBOT", null, GameCatalog.RobRun),
                ("Recoil Crosshair", null, GameCatalog.General),
                ("RUSTJT", "RUSTJT", GameCatalog.Rust),
                ("ROB RUN META", "ковак 10к часов", GameCatalog.RobRun),
                ("ROB RUN Green", "Bobi123Bobi", GameCatalog.RobRun),
                ("Full Focus", "7", GameCatalog.RobRun),
                ("Rob Run Add-on", "Gery", GameCatalog.RobRun),
                ("ROB RUN PRO", "asap", GameCatalog.RobRun),
                ("Классика", null, GameCatalog.General),
                ("Крест + точка", null, GameCatalog.General)
            };

            var active = Profiles.Count > 0
                ? Profiles[Math.Clamp(ActiveProfileIndex, 0, Profiles.Count - 1)]
                : null;

            foreach (var (name, author, game) in removed)
            {
                Profiles.RemoveAll(p =>
                    string.Equals(p.Name, name, StringComparison.Ordinal) &&
                    string.Equals(p.Author, author, StringComparison.Ordinal) &&
                    string.Equals(p.Game, game, StringComparison.Ordinal));
            }

            // При удалении карточек выше активного профиля индекс сдвигается — держим активным тот же профиль.
            if (active != null)
            {
                int activeIndex = Profiles.IndexOf(active);
                if (activeIndex >= 0) ActiveProfileIndex = activeIndex;
            }

            ActiveProfileIndex = Math.Clamp(ActiveProfileIndex, 0, Math.Max(0, Profiles.Count - 1));
        }

        PresetsVersion = CurrentPresetsVersion;
    }

    private void AddIfMissing(CrosshairProfile preset)
    {
        bool exists = Profiles.Any(p =>
            string.Equals(p.Author, preset.Author, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.Name, preset.Name, StringComparison.OrdinalIgnoreCase));
        if (!exists) Profiles.Add(preset);
    }

    public void Normalize()
    {
        Language = Loc.Normalize(Language);
        if (Profiles == null) Profiles = new List<CrosshairProfile>();
        Profiles.RemoveAll(p => p is null);
        if (!string.IsNullOrEmpty(SelectedCursor) && CursorCatalog.Find(SelectedCursor) == null) SelectedCursor = null;

        if (Profiles.Count == 0)
        {
            Profiles = CreateDefault().Profiles;
        }

        foreach (var p in Profiles)
        {
            p.Normalize();
        }

        ActiveProfileIndex = Math.Clamp(ActiveProfileIndex, 0, Profiles.Count - 1);

        if (!HotkeyUtil.IsValid(ToggleHotkey)) ToggleHotkey = "F8";
        if (!HotkeyUtil.IsValid(NextProfileHotkey)) NextProfileHotkey = "F9";
    }
}
