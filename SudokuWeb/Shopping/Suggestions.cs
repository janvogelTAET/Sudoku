namespace SudokuWeb.Shopping;

/// <summary>Vorschläge aus dem, was Leana früher schon auf die Liste gesetzt hat.</summary>
public static class Suggestions
{
    /// <summary>
    /// Passende Artikel zur Eingabe: erst Namen, die damit anfangen, dann Namen mit einem Wort, das damit
    /// anfängt, dann alle anderen Treffer. Innerhalb jeder Gruppe zählt die Häufigkeit (danach: zuletzt benutzt).
    /// Was schon offen auf der Liste steht (<paramref name="excludeKeys"/>), wird nicht vorgeschlagen.
    /// </summary>
    public static IReadOnlyList<string> Rank(IEnumerable<ItemStat> history, string? query, ISet<string> excludeKeys, int limit = 6)
    {
        string q = ShoppingList.KeyOf(query);
        if (q.Length == 0) return [];

        return history
            .Where(s => s.Count > 0 && s.Name.Length > 0)
            .Select(s => (Stat: s, Key: ShoppingList.KeyOf(s.Name)))
            .Where(x => !excludeKeys.Contains(x.Key))
            .Select(x => (x.Stat, Tier: Tier(x.Key, q)))
            .Where(x => x.Tier >= 0)
            .OrderBy(x => x.Tier)
            .ThenByDescending(x => x.Stat.Count)
            .ThenByDescending(x => x.Stat.LastUsed)
            .ThenBy(x => x.Stat.Name, StringComparer.CurrentCultureIgnoreCase)
            .Take(limit)
            .Select(x => x.Stat.Name)
            .ToList();
    }

    /// <summary>Die am häufigsten gekauften Artikel (für die Schnell-Chips), ohne die schon offenen.</summary>
    public static IReadOnlyList<string> TopFrequent(IEnumerable<ItemStat> history, ISet<string> excludeKeys, int limit = 8)
        => history
            .Where(s => s.Count > 0 && s.Name.Length > 0 && !excludeKeys.Contains(ShoppingList.KeyOf(s.Name)))
            .OrderByDescending(s => s.Count)
            .ThenByDescending(s => s.LastUsed)
            .ThenBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)
            .Take(limit)
            .Select(s => s.Name)
            .ToList();

    // 0 = beginnt mit der Eingabe, 1 = ein Wort beginnt damit, 2 = kommt irgendwo vor, -1 = kein Treffer
    private static int Tier(string key, string query)
    {
        if (key.StartsWith(query, StringComparison.Ordinal)) return 0;
        if (key.Contains(' ' + query, StringComparison.Ordinal)) return 1;
        return key.Contains(query, StringComparison.Ordinal) ? 2 : -1;
    }
}
