using System.Text.RegularExpressions;

namespace SudokuWeb.Shopping;

/// <summary>Eine erkannte Zeile aus eingefügtem Text; <see cref="Done"/> = war schon abgehakt (✓, [x]).</summary>
public record PasteEntry(string Text, bool Done);

/// <summary>
/// Macht aus eingefügtem Text (z. B. einer Liste aus WhatsApp) einzelne Artikel: eine Zeile pro Artikel,
/// Aufzählungszeichen und Kästchen ("- ", "• ", "☐ ", "[ ] ", "1. ") werden entfernt, WhatsApp-Zeitstempel
/// ebenso, und auch "Milch, Eier, Brot" in einer Zeile ergibt drei Artikel.
/// </summary>
public static partial class PasteParser
{
    private const int MaxLength = 80;

    // "[18.10.26, 12:30:15] Jan: " (iPhone) oder "18.10.2026, 12:30 - Jan: " (Android)
    [GeneratedRegex(@"^\[?\d{1,2}[./]\d{1,2}[./]\d{2,4},?\s+\d{1,2}:\d{2}(?::\d{2})?\]?\s*-?\s*[^:\n]{1,40}:\s*")]
    private static partial Regex ChatPrefix();

    // Aufzählungszeichen, Kästchen und Nummerierung am Zeilenanfang (mehrfach möglich: "- [ ] Milch")
    [GeneratedRegex(@"^(?:(?<done>[☑✓✔])\s*|[☐□■▢•·▪▫◦‣]\s*|\[(?<done>[xX✓✔])\]\s*|\[\s?\]\s*|[-*–—+]\s+|\d{1,2}[.)]\s+)")]
    private static partial Regex Marker();

    [GeneratedRegex(@"(?<![0-9]),|,(?![0-9])|;")]
    private static partial Regex Separator();

    [GeneratedRegex(@"^[^\p{L}\p{N}]+")]
    private static partial Regex LeadingSymbols();

    public static IReadOnlyList<PasteEntry> Parse(string? text)
    {
        var result = new List<PasteEntry>();
        var seen = new HashSet<string>();
        if (string.IsNullOrWhiteSpace(text)) return result;

        foreach (string rawLine in text.Split('\n'))
        {
            string line = ChatPrefix().Replace(rawLine.Trim(), "");

            bool done = false;
            while (Marker().Match(line) is { Success: true, Length: > 0 } marker)
            {
                done |= marker.Groups["done"].Success;
                line = line[marker.Length..];
            }
            if (IsHeader(line)) continue;

            foreach (string part in Separator().Split(line))
            {
                string name = QuantityParser.CleanName(part);
                if (name.Length > MaxLength) name = name[..MaxLength].TrimEnd();
                if (!name.Any(char.IsLetterOrDigit)) continue;
                if (seen.Add(ShoppingList.KeyOf(QuantityParser.Parse(name).Name)))
                    result.Add(new PasteEntry(name, done));
            }
        }
        return result;
    }

    // Überschriften aus dem Teilen-Text ("🥬 Obst & Gemüse", "🛒 Einkaufsliste") sind keine Artikel.
    private static bool IsHeader(string line)
    {
        string text = LeadingSymbols().Replace(line.Trim(), "").TrimEnd(':', ' ').ToLowerInvariant();
        return text is "einkaufsliste" or "erledigt" || ShopCategoryText.All.Any(c => c.Label().ToLowerInvariant() == text);
    }
}
