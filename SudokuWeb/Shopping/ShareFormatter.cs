using System.Text;

namespace SudokuWeb.Shopping;

/// <summary>Baut den Text für "Liste teilen": nach Abteilungen gruppiert, ☐ = offen, ✓ = erledigt.</summary>
public static class ShareFormatter
{
    public const string Title = "🛒 Einkaufsliste";

    public static string Format(IEnumerable<ShoppingItem> items, bool includeDone = true)
    {
        var all = items.Where(i => includeDone || !i.Done).ToList();
        var text = new StringBuilder(Title);

        foreach (var category in ShopCategoryText.All)
        {
            var group = all.Where(i => i.Category == category).OrderBy(i => i.Done).ToList();   // offene zuerst
            if (group.Count == 0) continue;

            text.Append("\n\n").Append(category.Emoji()).Append(' ').Append(category.Label());
            foreach (var item in group)
                text.Append('\n').Append(item.Done ? '✓' : '☐').Append(' ').Append(Line(item));
        }
        return text.ToString();
    }

    /// <summary>"2 Milch (laktosefrei)" – lässt sich so auch wieder einfügen.</summary>
    public static string Line(ShoppingItem item)
    {
        string line = item.Quantity.Length > 0 ? $"{item.Quantity} {item.Name}" : item.Name;
        return item.Note.Length > 0 ? $"{line} ({item.Note})" : line;
    }
}
