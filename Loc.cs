using System.Globalization;

namespace LiteCross;

/// <summary>
/// Локализация интерфейса: русский (по умолчанию) и английский.
/// Текст хранится прямо в месте использования парой «русский / English»,
/// поэтому перевод не может разойтись с экраном и не требует словаря с ключами.
/// </summary>
public static class Loc
{
    public const string Russian = "ru";
    public const string English = "en";

    public static string Language { get; private set; } = Russian;

    public static bool IsEnglish => string.Equals(Language, English, StringComparison.OrdinalIgnoreCase);

    /// <summary>Приводит код языка к поддерживаемому значению: ru или en (по умолчанию ru).</summary>
    public static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return Russian;
        string value = language!.Trim().ToLowerInvariant();
        return value.StartsWith("en", StringComparison.Ordinal) ? English : Russian;
    }

    public static void SetLanguage(string? language) => Language = Normalize(language);

    /// <summary>Возвращает текст на выбранном языке.</summary>
    public static string T(string ru, string en) => IsEnglish ? en : ru;

    /// <summary>Форматирует строку на выбранном языке с подстановкой значений.</summary>
    public static string F(string ru, string en, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, T(ru, en), args);

    /// <summary>
    /// Стандартные прицелы с описательными русскими названиями показываются в английском
    /// интерфейсе по-английски. Сами названия в settings.json не меняются — это данные профиля.
    /// </summary>
    private static readonly Dictionary<string, string> PresetNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Кольцо с жёлтой точкой"] = "Ring with yellow dot",
        ["Красный плюс в обводке"] = "Red plus with outline",
        ["Белый крест с тенью"] = "White cross with shadow",
        ["Аниме-девушка"] = "Anime girl",
        ["Бирюзовый плюс"] = "Turquoise plus",
        ["Минимал"] = "Minimal",
        ["Кольцо"] = "Ring",
        ["T-образный"] = "T-shape",
        ["X-прицел"] = "X crosshair",
        ["Снайпер"] = "Sniper",
        ["Неон"] = "Neon",
        ["Золотой колпак"] = "Golden cone",
        ["Зелёная точка в обводке"] = "Green dot with outline",
        ["Череп с шаром"] = "Skull with balloon",
        ["Бородач и ладонь"] = "Bearded man and palm",
        ["Белая точка в обводке"] = "White dot with outline",
        ["Красный плюс"] = "Red plus",
        ["мишана фрэйрайдэр"] = "mishana freerider"
    };

    /// <summary>Отображаемое имя профиля: в EN-интерфейсе стандартные русские названия переводятся.</summary>
    public static string ProfileName(string? name)
    {
        if (string.IsNullOrEmpty(name)) return string.Empty;
        if (!IsEnglish) return name!;
        return PresetNames.TryGetValue(name!, out string? translated) ? translated : name!;
    }
}
