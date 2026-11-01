using System.Text.Json;

namespace SudokuWeb.Jokes;

/// <summary>
/// Anbindung an JokeAPI (kostenlos, ohne Schlüssel, erlaubt Aufrufe aus dem Browser).
/// Die API hat nur wenige deutsche Witze. Deshalb geht es Tag für Tag der Nummer nach weiter,
/// statt zufällig zu wählen – so kommt keiner doppelt, bis alle einmal dran waren.
/// </summary>
public static class JokeApi
{
    /// <summary>Höchste Nummer der deutschen Witze. Einzelne Nummern dazwischen gibt es nicht.</summary>
    public const int MaxId = 35;

    public static string UrlFor(int id) => $"https://v2.jokeapi.dev/joke/Any?lang=de&safe-mode&idRange={id}";

    /// <summary>Nummer, die nach <paramref name="lastId"/> dran ist; <paramref name="skip"/> überspringt fehlende Nummern.</summary>
    public static int NextId(int? lastId, int skip = 0) => ((lastId ?? -1) + 1 + skip) % (MaxId + 1);

    /// <summary>Liest die Antwort der API; null, wenn sie keinen brauchbaren Witz enthält.</summary>
    public static DailyJoke? Parse(string json, DateOnly date)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (!root.TryGetProperty("id", out var id) || !id.TryGetInt32(out int number)) return null;

            bool twoPart = Text(root, "type") == "twopart";
            string? text = Text(root, twoPart ? "setup" : "joke");
            string? punchline = twoPart ? Text(root, "delivery") : null;

            if (string.IsNullOrWhiteSpace(text) || (twoPart && string.IsNullOrWhiteSpace(punchline))) return null;
            return new DailyJoke { Date = date, Id = number, Text = text, Punchline = punchline };
        }
        catch (JsonException) { return null; }
    }

    private static string? Text(JsonElement root, string name)
        => root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
