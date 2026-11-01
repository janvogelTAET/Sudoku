using System.Net;
using System.Text.Json;
using SudokuWeb.Jokes;

namespace SudokuWeb.Services;

/// <summary>
/// Holt den Witz des Tages einmal pro Tag von der API und merkt ihn sich im localStorage.
/// Ohne Internet bleibt der zuletzt geholte Witz stehen.
/// </summary>
public class JokeService(HttpClient http, BrowserInterop browser)
{
    private const string Key = "joke.daily";
    private const int MaxTries = 8;     // mehr Lücken am Stück hat die Nummernfolge nicht

    /// <summary>Der Witz für <paramref name="today"/>; ohne Verbindung der letzte bekannte (oder null).</summary>
    public async Task<DailyJoke?> GetAsync(DateOnly today)
    {
        var saved = await LoadAsync();
        if (saved?.Date == today) return saved;

        var fresh = await FetchAsync(today, saved?.Id);
        if (fresh is null) return saved;

        await browser.SetItemAsync(Key, JsonSerializer.Serialize(fresh, AppJsonContext.Default.DailyJoke));
        return fresh;
    }

    private async Task<DailyJoke?> LoadAsync()
    {
        string? json = await browser.GetItemAsync(Key);
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonSerializer.Deserialize(json, AppJsonContext.Default.DailyJoke); }
        catch (JsonException) { return null; }
    }

    private async Task<DailyJoke?> FetchAsync(DateOnly today, int? lastId)
    {
        try
        {
            for (int skip = 0; skip < MaxTries; skip++)
            {
                using var response = await http.GetAsync(JokeApi.UrlFor(JokeApi.NextId(lastId, skip)));

                // 400 heißt: Diese Nummer gibt es nicht, also die nächste probieren.
                if (response.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.BadRequest)) return null;

                if (JokeApi.Parse(await response.Content.ReadAsStringAsync(), today) is { } joke) return joke;
            }
        }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }
        return null;
    }
}
