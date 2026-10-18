using System.Text.Json.Serialization;

namespace SudokuWeb.Shopping;

/// <summary>
/// Abteilungen im Supermarkt. Die Reihenfolge der Werte entspricht einem typischen
/// Rundgang (Obst & Gemüse zuerst, Haushalt am Ende) – danach wird die Liste sortiert.
/// Als Text gespeichert, damit ein späteres Umsortieren gespeicherte Listen nicht durcheinanderbringt.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ShopCategory>))]
public enum ShopCategory
{
    ObstGemuese,
    Brot,
    Fleisch,
    Milch,
    Tiefkuehl,
    Vorrat,
    Getraenke,
    Drogerie,
    Haushalt,
    Sonstiges
}

public static class ShopCategoryText
{
    public static string Label(this ShopCategory c) => c switch
    {
        ShopCategory.ObstGemuese => "Obst & Gemüse",
        ShopCategory.Brot => "Brot & Backwaren",
        ShopCategory.Fleisch => "Fleisch & Fisch",
        ShopCategory.Milch => "Milchprodukte",
        ShopCategory.Tiefkuehl => "Tiefkühl",
        ShopCategory.Vorrat => "Vorrat",
        ShopCategory.Getraenke => "Getränke",
        ShopCategory.Drogerie => "Drogerie",
        ShopCategory.Haushalt => "Haushalt",
        _ => "Sonstiges"
    };

    public static string Emoji(this ShopCategory c) => c switch
    {
        ShopCategory.ObstGemuese => "🥬",
        ShopCategory.Brot => "🥖",
        ShopCategory.Fleisch => "🥩",
        ShopCategory.Milch => "🧀",
        ShopCategory.Tiefkuehl => "🧊",
        ShopCategory.Vorrat => "🥫",
        ShopCategory.Getraenke => "🥤",
        ShopCategory.Drogerie => "🧴",
        ShopCategory.Haushalt => "🧽",
        _ => "🛍️"
    };

    /// <summary>Alle Abteilungen in Supermarkt-Reihenfolge.</summary>
    public static IReadOnlyList<ShopCategory> All { get; } = Enum.GetValues<ShopCategory>();
}
