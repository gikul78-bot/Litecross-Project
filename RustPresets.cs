namespace LiteCross;

/// <summary>
/// «Rust»: 35 спокойных играбельных прицелов — малые и средние кресты, точки, кольца
/// и T-образные. Без пиксель-арта, картинок и ников: только форма, размер и цвет.
/// </summary>
public sealed partial class AppSettings
{
    /// <summary>35 прицелов раздела Rust в порядке карточек галереи.</summary>
    public static List<CrosshairProfile> CreateRustPresets() => new()
    {
        P("Малый крест · белый", CrosshairStyle.Cross, "#FFFFFF", 2, 5, 2, 0, 1, game: GameCatalog.Rust),
        P("Малый крест · зелёный", CrosshairStyle.Cross, "#3DFF8B", 2, 5, 2, 0, 1, game: GameCatalog.Rust),
        P("Малый крест · голубой", CrosshairStyle.Cross, "#22E6FF", 2, 5, 2, 0, 1, game: GameCatalog.Rust),
        P("Средний крест · белый", CrosshairStyle.Cross, "#FFFFFF", 2, 8, 4, 0, 1, game: GameCatalog.Rust),
        P("Средний крест · зелёный", CrosshairStyle.Cross, "#3DFF8B", 2, 8, 4, 0, 1, game: GameCatalog.Rust),
        P("Средний крест · голубой", CrosshairStyle.Cross, "#22E6FF", 2, 8, 4, 0, 1, game: GameCatalog.Rust),
        P("Тонкий крест · белый", CrosshairStyle.Cross, "#FFFFFF", 1, 8, 3, 0, 1, game: GameCatalog.Rust),
        P("Тонкий крест · зелёный", CrosshairStyle.Cross, "#3DFF8B", 1, 8, 3, 0, 1, game: GameCatalog.Rust),
        P("Крупный крест · белый", CrosshairStyle.Cross, "#FFFFFF", 3, 11, 5, 0, 1, game: GameCatalog.Rust),
        P("Крупный крест · зелёный", CrosshairStyle.Cross, "#3DFF8B", 3, 11, 5, 0, 1, game: GameCatalog.Rust),
        P("Широкий крест · белый", CrosshairStyle.Cross, "#FFFFFF", 4, 9, 5, 0, 1, game: GameCatalog.Rust),
        P("Крест · жёлтый", CrosshairStyle.Cross, "#FFE14D", 2, 7, 3, 0, 1, game: GameCatalog.Rust),
        P("Крест · розовый", CrosshairStyle.Cross, "#FF4FD8", 2, 7, 3, 0, 1, game: GameCatalog.Rust),
        P("Крест · фиолетовый", CrosshairStyle.Cross, "#B388FF", 2, 7, 3, 0, 1, game: GameCatalog.Rust),
        P("Крест · оранжевый", CrosshairStyle.Cross, "#FF9F1C", 2, 7, 3, 0, 1, game: GameCatalog.Rust),
        P("Крест с точкой · белый", CrosshairStyle.Cross, "#FFFFFF", 2, 7, 3, 2, 1, game: GameCatalog.Rust),
        P("Крест с точкой · зелёный", CrosshairStyle.Cross, "#3DFF8B", 2, 7, 3, 2, 1, game: GameCatalog.Rust),
        P("Крест с точкой · голубой", CrosshairStyle.Cross, "#22E6FF", 2, 8, 4, 2, 1, game: GameCatalog.Rust),
        P("Крест в обводке · белый", CrosshairStyle.Cross, "#FFFFFF", 2, 8, 4, 0, 2, game: GameCatalog.Rust),
        P("Крест в обводке · зелёный", CrosshairStyle.Cross, "#3DFF8B", 2, 8, 4, 0, 2, game: GameCatalog.Rust),
        P("Крест с ядром · красный", CrosshairStyle.CrossCore, "#F72828", 4, 5, 0, 0, 0, dotColor: "#FFFFFF", game: GameCatalog.Rust),
        P("Крест с ядром · синий", CrosshairStyle.CrossCore, "#2828F7", 4, 5, 0, 0, 0, dotColor: "#FFFFFF", game: GameCatalog.Rust),
        P("Крест с ядром · белый", CrosshairStyle.CrossCore, "#FFFFFF", 4, 5, 0, 0, 0, dotColor: "#FF4D4D", game: GameCatalog.Rust),
        P("Точка · белая", CrosshairStyle.Dot, "#FFFFFF", 2, 0, 0, 4, 1, game: GameCatalog.Rust),
        P("Точка · зелёная", CrosshairStyle.Dot, "#3DFF8B", 2, 0, 0, 4, 1, game: GameCatalog.Rust),
        P("Точка · голубая", CrosshairStyle.Dot, "#22E6FF", 2, 0, 0, 4, 1, game: GameCatalog.Rust),
        P("Точка в обводке", CrosshairStyle.Dot, "#FFFFFF", 1, 0, 0, 5, 2, game: GameCatalog.Rust),
        P("T-образный · белый", CrosshairStyle.TShape, "#FFFFFF", 2, 8, 4, 0, 1, game: GameCatalog.Rust),
        P("T-образный · зелёный", CrosshairStyle.TShape, "#3DFF8B", 2, 7, 3, 0, 1, game: GameCatalog.Rust),
        P("Кольцо · белое", CrosshairStyle.Circle, "#FFFFFF", 2, 10, 0, 0, 1, game: GameCatalog.Rust),
        P("Кольцо с точкой · белое", CrosshairStyle.Circle, "#FFFFFF", 2, 9, 0, 3, 1, game: GameCatalog.Rust),
        P("Кольцо с точкой · зелёное", CrosshairStyle.Circle, "#3DFF8B", 2, 9, 0, 3, 1, game: GameCatalog.Rust),
        P("Пунктирное кольцо · белое", CrosshairStyle.DashedRing, "#FFFFFF", 2, 11, 0, 3, 1, game: GameCatalog.Rust),
        P("X-образный · белый", CrosshairStyle.X, "#FFFFFF", 2, 7, 4, 0, 1, game: GameCatalog.Rust),
        P("Шеврон · белый", CrosshairStyle.Chevron, "#FFFFFF", 2, 8, 3, 2, 0, game: GameCatalog.Rust)
    };
}
