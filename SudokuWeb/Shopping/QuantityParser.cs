using System.Text.RegularExpressions;

namespace SudokuWeb.Shopping;

/// <summary>Ergebnis des Zerlegens einer Eingabe: Name und (optional) Menge getrennt.</summary>
public record ParsedItem(string Name, string Quantity);

/// <summary>
/// Trennt eine Menge vom Artikelnamen: "2 Milch", "500g Mehl", "Eier x6", "1,5 l Milch", "Mehl 500 g".
/// Eine Zahl am Ende ohne Einheit oder "x" wird NICHT als Menge gelesen ("Vitamin B12", "Pizza 4 Käse").
/// </summary>
public static partial class QuantityParser
{
    private const string Number = @"\d+(?:[.,]\d+)?(?:/\d+)?";

    private const string Units =
        @"kg|mg|g|ml|cl|dl|liter|l|stk\.?|stück|st\.?|packungen|packung|pckg\.?|pck\.?|pkg\.?|pack|päckchen|" +
        @"dosen|dose|flaschen|flasche|bund|bünde|gläser|glas|becher|tafeln|tafel|kisten|kiste|kästen|kasten|netze|netz|" +
        "beutel|tüten|tüte|rollen|rolle|tl|el|scheiben|scheibe|zehen|zehe|köpfe|kopf|stangen|stange|riegel|schalen|schale";

    // "500g Mehl", "2 l Milch", "3 Stück Brötchen"
    [GeneratedRegex($@"^(?<n>{Number})\s*(?<u>{Units})(?![\p{{L}}\d])\s+(?<name>\p{{L}}.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex LeadingUnit();

    // "2 Milch", "2x Milch", "2 x Milch"
    [GeneratedRegex($@"^(?<n>{Number})(?:[x×]\s*|\s+[x×]\s+|\s+)(?<name>\p{{L}}.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex LeadingCount();

    // "Eier x6", "Eier × 6"
    [GeneratedRegex($@"^(?<name>.*\S)\s+[x×]\s*(?<n>{Number})$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingMarkerFirst();

    // "Eier 6x"
    [GeneratedRegex($@"^(?<name>.*\S)\s+(?<n>{Number})\s*[x×]$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingMarkerLast();

    // "Mehl 500g", "Milch 1 l"
    [GeneratedRegex($@"^(?<name>.*\S)\s+(?<n>{Number})\s*(?<u>{Units})$", RegexOptions.IgnoreCase)]
    private static partial Regex TrailingUnit();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    public static ParsedItem Parse(string? text)
    {
        string input = Spaces().Replace((text ?? "").Trim(), " ");
        if (input.Length == 0) return new ParsedItem("", "");

        if (LeadingUnit().Match(input) is { Success: true } a)
            return Make(a.Groups["name"].Value, $"{a.Groups["n"].Value} {CanonicalUnit(a.Groups["u"].Value)}", input);

        if (LeadingCount().Match(input) is { Success: true } b)
            return Make(b.Groups["name"].Value, b.Groups["n"].Value, input);

        if (TrailingMarkerFirst().Match(input) is { Success: true } c && HasLetter(c.Groups["name"].Value))
            return Make(c.Groups["name"].Value, c.Groups["n"].Value, input);

        if (TrailingMarkerLast().Match(input) is { Success: true } d && HasLetter(d.Groups["name"].Value))
            return Make(d.Groups["name"].Value, d.Groups["n"].Value, input);

        if (TrailingUnit().Match(input) is { Success: true } e && HasLetter(e.Groups["name"].Value))
            return Make(e.Groups["name"].Value, $"{e.Groups["n"].Value} {CanonicalUnit(e.Groups["u"].Value)}", input);

        return new ParsedItem(CleanName(input), "");
    }

    /// <summary>Bereinigt einen Namen: Leerzeichen, Satzzeichen an den Rändern, erster Buchstabe groß.</summary>
    public static string CleanName(string? name)
    {
        string s = Spaces().Replace((name ?? "").Trim(), " ").Trim(' ', ',', ';', '.', '-', '–', ':');
        return s.Length == 0 ? "" : char.ToUpperInvariant(s[0]) + s[1..];
    }

    private static ParsedItem Make(string name, string quantity, string original)
    {
        string clean = CleanName(name);
        return clean.Length == 0 ? new ParsedItem(CleanName(original), "") : new ParsedItem(clean, quantity);
    }

    private static bool HasLetter(string s) => s.Any(char.IsLetter);

    private static string CanonicalUnit(string unit)
    {
        string u = unit.ToLowerInvariant();
        return u switch
        {
            "liter" => "l",
            "stk" or "stk." or "st" or "st." or "stück" => "Stk.",
            "kg" or "mg" or "g" or "ml" or "cl" or "dl" or "l" or "tl" or "el" => u,
            _ => char.ToUpperInvariant(u[0]) + u[1..]
        };
    }
}
