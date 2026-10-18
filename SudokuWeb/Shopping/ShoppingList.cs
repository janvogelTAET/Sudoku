namespace SudokuWeb.Shopping;

/// <summary>Ergebnis von <see cref="ShoppingList.Add(string)"/>.</summary>
/// <param name="Item">Der neue (oder schon vorhandene) Eintrag.</param>
/// <param name="AlreadyThere">Der Artikel stand schon offen auf der Liste und wurde nicht doppelt angelegt.</param>
public record AddResult(ShoppingItem Item, bool AlreadyThere);

/// <summary>Ein gelöschter Eintrag samt Position, damit "Rückgängig" ihn an dieselbe Stelle zurücklegt.</summary>
public record RemovedItem(ShoppingItem Item, int Index);

/// <summary>Die offenen Artikel einer Abteilung.</summary>
public record CategoryGroup(ShopCategory Category, IReadOnlyList<ShoppingItem> Items);

/// <summary>
/// Die Einkaufsliste samt Merkzettel (Häufigkeit, eigene Abteilungen). Reine Logik ohne Browser –
/// die Oberfläche ruft die Methoden auf und speichert danach <see cref="State"/>.
/// </summary>
public class ShoppingList(ShoppingState state)
{
    private const int MaxHistory = 400;

    public ShoppingList() : this(new ShoppingState()) { }

    public ShoppingState State => state;

    public IReadOnlyList<ShoppingItem> Items => state.Items;

    public int OpenCount => state.Items.Count(i => !i.Done);

    public int DoneCount => state.Items.Count(i => i.Done);

    public IReadOnlyList<ShoppingItem> DoneItems => state.Items.Where(i => i.Done).ToList();

    /// <summary>Schlüssel für Vergleiche: ohne Groß-/Kleinschreibung und doppelte Leerzeichen.</summary>
    public static string KeyOf(string? name)
        => string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();

    // ---- Hinzufügen --------------------------------------------------------

    /// <summary>Fügt eine Eingabe wie "2 Milch" hinzu. Leere Eingaben werden ignoriert.</summary>
    public AddResult? Add(string? text)
    {
        var parsed = QuantityParser.Parse(text);
        return parsed.Name.Length == 0 ? null : Add(parsed.Name, parsed.Quantity);
    }

    /// <summary>
    /// Fügt einen Artikel hinzu. Steht er schon offen auf der Liste, bleibt es bei einem Eintrag
    /// (eine neue Menge ersetzt die alte); ein abgehakter wird wieder auf offen gesetzt.
    /// </summary>
    public AddResult? Add(string name, string quantity)
    {
        name = QuantityParser.CleanName(name);
        if (name.Length == 0) return null;

        string key = KeyOf(name);
        var existing = state.Items.FirstOrDefault(i => KeyOf(i.Name) == key);
        if (existing is { Done: false })
        {
            if (quantity.Length > 0) existing.Quantity = quantity;
            return new AddResult(existing, true);
        }

        var item = existing ?? new ShoppingItem { Name = name, Category = CategoryFor(name) };
        item.Done = false;
        item.Quantity = quantity;
        if (existing is null) state.Items.Add(item);

        Remember(name);
        return new AddResult(item, false);
    }

    /// <summary>Fügt mehrere Zeilen aus dem Einfügen-Dialog hinzu; gibt die Zahl der neuen Einträge zurück.</summary>
    public int AddMany(IEnumerable<PasteEntry> entries)
    {
        int added = 0;
        foreach (var entry in entries)
        {
            if (Add(entry.Text) is not { } result) continue;
            if (!result.AlreadyThere) added++;
            if (entry.Done) SetDone(result.Item, true);
        }
        return added;
    }

    // ---- Ändern ------------------------------------------------------------

    public ShoppingItem? Find(string id) => state.Items.FirstOrDefault(i => i.Id == id);

    /// <summary>
    /// Hakt ab bzw. nimmt den Haken wieder weg. Abhaken gilt als Einkauf und zählt für die Vorschläge;
    /// wer sich verklickt und den Haken zurücknimmt, bekommt den Punkt wieder abgezogen.
    /// </summary>
    public void Toggle(string id)
    {
        if (Find(id) is { } item) SetDone(item, !item.Done);
    }

    private void SetDone(ShoppingItem item, bool done)
    {
        if (item.Done == done) return;
        item.Done = done;

        var stat = StatFor(item.Name);
        if (done)
        {
            stat.Count++;
            stat.LastUsed = ++state.Counter;
        }
        else
        {
            stat.Count = Math.Max(0, stat.Count - 1);
        }
    }

    /// <summary>Ändert Text und Menge. Bei neuem Namen wird die Abteilung neu bestimmt (eigene Wahl zuerst).</summary>
    public void Edit(string id, string name, string quantity, string note)
    {
        if (Find(id) is not { } item) return;

        name = QuantityParser.CleanName(name);
        if (name.Length > 0 && KeyOf(name) != KeyOf(item.Name))
        {
            item.Name = name;
            item.Category = CategoryFor(name);
            Remember(name);
        }
        else if (name.Length > 0)
        {
            item.Name = name;       // nur andere Schreibweise
        }

        item.Quantity = (quantity ?? "").Trim();
        item.Note = (note ?? "").Trim();
    }

    /// <summary>Verschiebt den Artikel in eine andere Abteilung und merkt sich das für den Namen.</summary>
    public void SetCategory(string id, ShopCategory category)
    {
        if (Find(id) is not { } item) return;

        item.Category = category;
        var stat = StatFor(item.Name);
        stat.Category = category;
    }

    /// <summary>Abteilung für einen Namen: Leanas frühere Wahl, sonst die automatische Zuordnung.</summary>
    public ShopCategory CategoryFor(string name)
        => state.History.TryGetValue(KeyOf(name), out var stat) && stat.Category is { } chosen
            ? chosen
            : Categorizer.Guess(name);

    // ---- Löschen und Rückgängig ------------------------------------------

    public RemovedItem? Remove(string id)
    {
        int index = state.Items.FindIndex(i => i.Id == id);
        if (index < 0) return null;

        var item = state.Items[index];
        state.Items.RemoveAt(index);
        return new RemovedItem(item, index);
    }

    public IReadOnlyList<RemovedItem> RemoveDone()
    {
        var removed = new List<RemovedItem>();
        for (int i = 0; i < state.Items.Count; i++)
            if (state.Items[i].Done)
                removed.Add(new RemovedItem(state.Items[i], i));

        state.Items.RemoveAll(i => i.Done);
        return removed;
    }

    /// <summary>Legt gelöschte Einträge wieder an ihre alte Stelle.</summary>
    public void Restore(IEnumerable<RemovedItem> removed)
    {
        foreach (var r in removed.OrderBy(r => r.Index))
            state.Items.Insert(Math.Min(r.Index, state.Items.Count), r.Item);
    }

    // ---- Anzeige -----------------------------------------------------------

    /// <summary>
    /// Offene Artikel nach Abteilung, in Supermarkt-Reihenfolge; leere Abteilungen entfallen.
    /// <paramref name="alsoShow"/>: gerade abgehakte Artikel, die noch kurz an ihrem Platz bleiben
    /// sollen, bis die Abhak-Animation durch ist.
    /// </summary>
    public IReadOnlyList<CategoryGroup> OpenGroups(ICollection<string>? alsoShow = null)
        => ShopCategoryText.All
            .Select(c => new CategoryGroup(c, state.Items
                .Where(i => i.Category == c && (!i.Done || alsoShow?.Contains(i.Id) == true))
                .ToList()))
            .Where(g => g.Items.Count > 0)
            .ToList();

    /// <summary>Schlüssel aller offenen Artikel (die müssen nicht noch einmal vorgeschlagen werden).</summary>
    public ISet<string> OpenKeys() => state.Items.Where(i => !i.Done).Select(i => KeyOf(i.Name)).ToHashSet();

    public IReadOnlyList<string> Suggest(string? query, int limit = 6)
        => Suggestions.Rank(state.History.Values, QuantityParser.Parse(query).Name, OpenKeys(), limit);

    public IReadOnlyList<string> Frequent(int limit = 8)
        => Suggestions.TopFrequent(state.History.Values, OpenKeys(), limit);

    // ---- Merkzettel --------------------------------------------------------

    private ItemStat StatFor(string name)
    {
        string key = KeyOf(name);
        if (!state.History.TryGetValue(key, out var stat))
            state.History[key] = stat = new ItemStat { Name = name };
        return stat;
    }

    // Merkt sich Name und Schreibweise. Gezählt wird erst beim Abhaken (siehe SetDone): ein Artikel,
    // der nur getippt, aber nie gekauft wurde, soll nicht als "oft gekauft" vorgeschlagen werden.
    private void Remember(string name)
    {
        var stat = StatFor(name);
        stat.Name = name;
        stat.LastUsed = ++state.Counter;
        Prune();
    }

    // Damit der Speicher nicht endlos wächst: die seltensten, ältesten Einträge (ohne eigene Abteilung) fliegen raus.
    private void Prune()
    {
        if (state.History.Count <= MaxHistory) return;

        var drop = state.History
            .Where(kv => kv.Value.Category is null)
            .OrderBy(kv => kv.Value.Count).ThenBy(kv => kv.Value.LastUsed)
            .Take(state.History.Count - MaxHistory)
            .Select(kv => kv.Key)
            .ToList();
        foreach (string key in drop) state.History.Remove(key);
    }
}
