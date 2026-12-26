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

    public static string DisplayName(this CrosshairStyle style) => style switch
    {
        CrosshairStyle.Cross => "Крест",
        CrosshairStyle.Dot => "Точка",
        CrosshairStyle.Circle => "Круг",
        CrosshairStyle.TShape => "T-образный",
        CrosshairStyle.X => "X-образный",
        CrosshairStyle.CrossCore => "Крест с ядром",
        CrosshairStyle.DashedRing => "Пунктирное кольцо",
        CrosshairStyle.Chevron => "Шеврон",
        CrosshairStyle.DiscCross => "Свечение с крестом",
        CrosshairStyle.DashCross => "Крест из блоков",
        CrosshairStyle.Blocks => "Блоки",
        CrosshairStyle.Image => "Картинка",
        CrosshairStyle.Pixel => "Пиксель-арт",
        _ => "Крест"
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
    public string Name { get; set; } = "Новый прицел";

    /// <summary>Ник стримера/автора, чей прицел взят за основу. Показывается в левом верхнем углу превью.</summary>
    public string? Author { get; set; }

    /// <summary>Игровой раздел: Rust, Fortnite, Rob Run или Разное.</summary>
    public string Game { get; set; } = GameCatalog.General;

    public CrosshairStyle Style { get; set; } = CrosshairStyle.Cross;
    public string ColorHex { get; set; } = "#3DFF8B";
    public string OutlineColorHex { get; set; } = "#000000";

    /// <summary>Дополнительный цвет: точка, ядро креста или крест на диске. null — как основной цвет.</summary>
    public string? DotColorHex { get; set; }

    /// <summary>Ключ встроенной картинки для стиля Image.</summary>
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
        if (string.IsNullOrWhiteSpace(Name)) Name = "Прицел";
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
    public List<CrosshairProfile> Profiles { get; set; } = new();

    /// <summary>
    /// Версия набора стандартных профилей. 5 — спокойный набор: только играбельные прицелы
    /// (кресты, точки, кольца, T-образные и т. п.) без картинок-мемов и громких названий.
    /// </summary>
    public int PresetsVersion { get; set; }

    private const int CurrentPresetsVersion = 5;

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
    /// «Разное»: универсальные прицелы на все случаи — от классического креста и точки
    /// до кольца, шеврона и T-образного. Никаких картинок и мемов: только формы,
    /// которые реально помогают целиться.
    /// </summary>
    public static List<CrosshairProfile> CreateGeneralPresets() => new()
    {
        P("Классический крест", CrosshairStyle.Cross, "#FFFFFF", 2, 7, 3, 0, 1),
        P("Тонкий крест", CrosshairStyle.Cross, "#FFFFFF", 1, 9, 3, 0, 1),
        P("Крупный крест", CrosshairStyle.Cross, "#FFFFFF", 3, 12, 5, 0, 1),
        P("Крест с точкой", CrosshairStyle.Cross, "#22E6FF", 2, 8, 4, 2, 1),
        P("Крест с обводкой", CrosshairStyle.Cross, "#FFFFFF", 2, 8, 4, 0, 2),
        P("Крест с ядром", CrosshairStyle.CrossCore, "#FFFFFF", 4, 6, 2, 0, 1, dotColor: "#FF4D4D"),
        P("Белая точка", CrosshairStyle.Dot, "#FFFFFF", 2, 0, 0, 5, 1),
        P("Точка с обводкой", CrosshairStyle.Dot, "#3DFF8B", 2, 0, 0, 6, 2),
        P("Минимал", CrosshairStyle.Dot, "#FFFFFF", 2, 0, 0, 4, 0),
        P("Кольцо", CrosshairStyle.Circle, "#FFFFFF", 2, 11, 0, 0, 1),
        P("Кольцо с точкой", CrosshairStyle.Circle, "#FFFFFF", 2, 10, 0, 3, 1),
        P("Неон", CrosshairStyle.Circle, "#B388FF", 2, 9, 0, 3, 1, dotColor: "#22E6FF"),
        P("Пунктирное кольцо", CrosshairStyle.DashedRing, "#22E6FF", 2, 11, 0, 2, 1),
        P("T-образный", CrosshairStyle.TShape, "#FFFFFF", 2, 8, 4, 0, 1),
        P("T-образный с точкой", CrosshairStyle.TShape, "#3DFF8B", 2, 7, 3, 2, 1),
        P("X-образный", CrosshairStyle.X, "#FF4D4D", 2, 7, 4, 0, 1),
        P("Шеврон", CrosshairStyle.Chevron, "#FFFFFF", 2, 8, 4, 2, 0),
        P("Снайперский крест", CrosshairStyle.Cross, "#FFE14D", 1, 14, 6, 2, 1),
        P("Блочный крест", CrosshairStyle.DashCross, "#FFFFFF", 3, 10, 3, 3, 1)
    };

    /// <summary>Fortnite: небольшие статичные прицелы в духе про-игроков — кресты, точки, «ядро».</summary>
    public static List<CrosshairProfile> CreateFortnitePresets() => new()
    {
        P("Малый зелёный крест", CrosshairStyle.Cross, "#04FF19", 2, 5, 2, 0, 1, game: GameCatalog.Fortnite),
        P("Малый белый крест", CrosshairStyle.Cross, "#FFFFFF", 2, 4, 2, 0, 1, game: GameCatalog.Fortnite),
        P("Красный крест", CrosshairStyle.Cross, "#FF0000", 2, 4, 2, 0, 1, game: GameCatalog.Fortnite),
        P("Красный крест с ядром", CrosshairStyle.CrossCore, "#F72828", 4, 5, 0, 0, 0, dotColor: "#FFFFFF", game: GameCatalog.Fortnite),
        P("Синий крест с ядром", CrosshairStyle.CrossCore, "#2828F7", 4, 5, 0, 0, 0, dotColor: "#FFFFFF", game: GameCatalog.Fortnite),
        P("Белый крест с ядром", CrosshairStyle.CrossCore, "#FFFFFF", 4, 5, 0, 0, 0, dotColor: "#FF4D4D", game: GameCatalog.Fortnite),
        P("Малый крест с точкой", CrosshairStyle.Cross, "#FFFFFF", 2, 5, 2, 2, 1, game: GameCatalog.Fortnite),
        P("Белая точка · малая", CrosshairStyle.Dot, "#FFFFFF", 2, 0, 0, 3, 1, game: GameCatalog.Fortnite),
        P("Белая точка в обводке", CrosshairStyle.Dot, "#FFFFFF", 1, 0, 0, 3, 1, outlineColor: "#111111", game: GameCatalog.Fortnite),
        P("Красное кольцо с зелёной точкой", CrosshairStyle.DashedRing, "#F50202", 2, 11, 0, 3, 1, dotColor: "#05FF00", game: GameCatalog.Fortnite),
        P("T-образный крест", CrosshairStyle.TShape, "#FFFFFF", 2, 6, 3, 0, 1, game: GameCatalog.Fortnite),
        P("Бирюзовый крест", CrosshairStyle.Cross, "#33FAFA", 2, 3, 1, 0, 1, game: GameCatalog.Fortnite)
    };

    /// <summary>Rob Run: простые читаемые кресты и кольца, без «по мотивам» и случайных авторов.</summary>
    public static List<CrosshairProfile> CreateRobRunPresets() => new()
    {
        P("Блочный крест · красный", CrosshairStyle.DashCross, "#FF4D4D", 2, 7, 4, 5, 1, game: GameCatalog.RobRun),
        P("Блочный крест · голубой", CrosshairStyle.DashCross, "#22E6FF", 2, 7, 4, 5, 1, game: GameCatalog.RobRun),
        P("Зелёный крест", CrosshairStyle.Cross, "#3DFF8B", 2, 6, 3, 0, 1, game: GameCatalog.RobRun),
        P("Голубой крест с точкой", CrosshairStyle.Cross, "#22E6FF", 2, 8, 4, 2, 1, game: GameCatalog.RobRun),
        P("Кольцо и точка", CrosshairStyle.Circle, "#FFFFFF", 2, 9, 0, 3, 1, game: GameCatalog.RobRun),
        P("T-образный · голубой", CrosshairStyle.TShape, "#22E6FF", 2, 7, 3, 0, 1, game: GameCatalog.RobRun)
    };

    public static AppSettings CreateDefault() => new()
    {
        OverlayEnabled = true,
        ActiveProfileIndex = 0,
        ToggleHotkey = "F8",
        NextProfileHotkey = "F9",
        CloseToTray = true,
        PresetsVersion = CurrentPresetsVersion,
        Profiles = CreateFortnitePresets()
            .Concat(CreateRobRunPresets())
            .Concat(CreateGeneralPresets())
            .Concat(CreateRustPresets())
            .ToList()
    };

    /// <summary>Обновляет стандартные профили в уже сохранённых настройках, не трогая собственные прицелы пользователя.</summary>
    public void Migrate()
    {
        if (PresetsVersion >= CurrentPresetsVersion) return;

        if (PresetsVersion < 5)
        {
            // В версии 5 стандартный набор полностью заменён спокойным: убираем старые стандартные
            // прицелы (совпадение по имени и автору) и добавляем новые. Собственные прицелы пользователя
            // с другими именами остаются на месте.
            var legacy = LegacyPresetKeys();
            CrosshairProfile? active = Profiles.Count > 0
                ? Profiles[Math.Clamp(ActiveProfileIndex, 0, Profiles.Count - 1)]
                : null;

            Profiles.RemoveAll(p => p is not null && legacy.Contains(LegacyKey(p.Name, p.Author)));

            // «Новый прицел», созданный старой версией из зелёного шаблона по умолчанию,
            // переводим на аккуратный белый крест; имя и раздел сохраняются.
            foreach (var p in Profiles)
            {
                if (p.Name.StartsWith("Новый прицел", StringComparison.OrdinalIgnoreCase) &&
                    p.Author == null &&
                    p.Style == CrosshairStyle.Cross &&
                    string.Equals(p.ColorHex, "#3DFF8B", StringComparison.OrdinalIgnoreCase) &&
                    p.Thickness == 2 && p.Length == 9 && p.Gap == 4 &&
                    p.DotSize == 0 && p.OutlineThickness == 1 && p.Opacity == 100)
                {
                    p.ColorHex = "#FFFFFF";
                    p.Length = 6;
                    p.Gap = 3;
                }
            }

            foreach (var preset in CreateDefault().Profiles) AddIfMissing(preset);

            if (active != null)
            {
                int activeIndex = Profiles.IndexOf(active);
                ActiveProfileIndex = activeIndex >= 0 ? activeIndex : 0;
            }
        }

        PresetsVersion = CurrentPresetsVersion;
    }

    private static string LegacyKey(string? name, string? author) =>
        (name ?? string.Empty).Trim().ToLowerInvariant() + "\u001F" + (author ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Пары «имя + автор» стандартных пресетов версий 1–4, заменённых в версии 5.</summary>
    private static HashSet<string> LegacyPresetKeys()
    {
        var names = new (string Name, string? Author)[]
        {
            // «В тренде»
            ("MrSavage AR/SMG/PISTOL", null), ("MrSavage", null), ("Rezon ay", null), ("MrLust", null),
            ("123", null), ("MrSavage - Shotgun", null), ("Crosshair for RUST", null), ("Obsidian Burst", null),
            ("DIG Khanada", null), ("Vaybae", null), ("Center O", null), ("simpledot", null), ("ellen joe", null),
            ("Tsubasa [ANIMATED]", null), ("Fortnite aimbot", null), ("dot-5x5-white-stroke", null),
            ("FORTNITE AIMBOT", null), ("Fortnite aim", null), ("Rob Run AIMBOT", null), ("Recoil Crosshair", null),
            ("Кольцо с жёлтой точкой", null), ("Красный плюс в обводке", null), ("Белый крест с тенью", null),
            ("Аниме-девушка", null), ("Бирюзовый плюс", null),
            // «Стримеры»
            ("Willjum", "Willjum"), ("Gramz", "Gramz"), ("aloneinkopsa", "aloneinkopsa"), ("RUSTJT", "RUSTJT"),
            ("ROB RUN META", "ковак 10к часов"), ("ROB RUN Green", "Bobi123Bobi"), ("Full Focus", "7"),
            ("Rob Run Add-on", "Gery"), ("ROB RUN PRO", "asap"),
            // «Разное»
            ("Классика", null), ("Крест + точка", null), ("Минимал", null), ("Кольцо", null),
            ("T-образный", null), ("X-прицел", null), ("Снайпер", null), ("Неон", null),
            // Rust
            ("Red Bloom", null), ("KaaNo", null), ("Oilrats", null), ("Rob Run", null), ("Big Grin", null), ("PRODI", null),
            ("Toonyx", null), ("Snowmers", null), ("Toddyho", null), ("Frost", null), ("xkevv", null), ("rob run black", null),
            ("scalper ω", null), ("BTD6 Dart", null), ("watches", null), ("Kickz", null), ("Kickz 2", null), ("мишана фрэйрайдэр", null),
            ("ye was right (better size)", null), ("Island Boy", null), ("rob run crosshair", null), ("Ahm2d", null), ("Ultra", null), ("ROB RUN PRO", null),
            ("Золотой колпак", null), ("Зелёная точка в обводке", null), ("Череп с шаром", null), ("Бородач и ладонь", null),
            ("Белая точка в обводке", null), ("Красный плюс", null)
        };

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, author) in names) keys.Add(LegacyKey(name, author));
        return keys;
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
        if (Profiles == null) Profiles = new List<CrosshairProfile>();
        Profiles.RemoveAll(p => p is null);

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
