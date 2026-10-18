namespace SudokuWeb.Shopping;

/// <summary>Ein Eintrag auf der Einkaufsliste.</summary>
public class ShoppingItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Name ohne Menge, z. B. "Milch".</summary>
    public string Name { get; set; } = "";

    /// <summary>Menge als Text, z. B. "2", "500 g" – leer, wenn keine angegeben wurde.</summary>
    public string Quantity { get; set; } = "";

    /// <summary>Freie Notiz, z. B. "laktosefrei".</summary>
    public string Note { get; set; } = "";

    public ShopCategory Category { get; set; } = ShopCategory.Sonstiges;

    /// <summary>Schon im Einkaufswagen (abgehakt).</summary>
    public bool Done { get; set; }
}

/// <summary>
/// Merkt sich pro Artikelname (kleingeschrieben), wie oft er schon eingekauft wurde und in welche
/// Abteilung Leana ihn selbst einsortiert hat. Daraus entstehen Vorschläge und Schnell-Chips.
/// </summary>
public class ItemStat
{
    /// <summary>Schreibweise, wie sie zuletzt eingegeben wurde.</summary>
    public string Name { get; set; } = "";

    /// <summary>Wie oft der Artikel gekauft (abgehakt) wurde.</summary>
    public int Count { get; set; }

    /// <summary>Laufende Nummer der letzten Benutzung (Hinzufügen oder Abhaken) (statt Datum, damit die Logik uhrenfrei bleibt).</summary>
    public long LastUsed { get; set; }

    /// <summary>Von Leana gewählte Abteilung – hat Vorrang vor der automatischen Zuordnung.</summary>
    public ShopCategory? Category { get; set; }
}

/// <summary>Alles, was von der Einkaufsliste gespeichert wird.</summary>
public class ShoppingState
{
    public List<ShoppingItem> Items { get; set; } = new();

    /// <summary>Schlüssel = <see cref="ShoppingList.KeyOf"/>.</summary>
    public Dictionary<string, ItemStat> History { get; set; } = new();

    /// <summary>Zähler für <see cref="ItemStat.LastUsed"/>.</summary>
    public long Counter { get; set; }
}
