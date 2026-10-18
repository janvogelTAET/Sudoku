using System.Text.Json;
using SudokuWeb.Shopping;

namespace SudokuWeb.Services;

/// <summary>
/// Hält die Einkaufsliste im Speicher und sichert sie im localStorage (nach jeder Änderung aufrufen).
/// Ein einziger Eintrag, damit Liste und Merkzettel nie auseinanderlaufen.
/// </summary>
public class ShoppingStore(BrowserInterop browser)
{
    private const string Key = "shopping.list";
    private bool loaded;

    public ShoppingList List { get; private set; } = new();

    public async Task LoadAsync()
    {
        if (loaded) return;
        loaded = true;

        string? json = await browser.GetItemAsync(Key);
        if (string.IsNullOrEmpty(json)) return;
        try
        {
            if (JsonSerializer.Deserialize(json, AppJsonContext.Default.ShoppingState) is { } state)
                List = new ShoppingList(state);
        }
        catch (JsonException) { /* kaputte Daten -> mit leerer Liste neu anfangen */ }
    }

    public Task SaveAsync()
        => browser.SetItemAsync(Key, JsonSerializer.Serialize(List.State, AppJsonContext.Default.ShoppingState));
}
