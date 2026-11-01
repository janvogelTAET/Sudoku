using System.Text.Json;
using SudokuWeb.Jokes;
using SudokuWeb.Services;

namespace SudokuWeb.Tests;

public class JokeApiTests
{
    private static readonly DateOnly Day = new(2026, 11, 1);

    [Fact]
    public void Parse_ReadsASingleJoke()
    {
        var joke = JokeApi.Parse("""{"error":false,"type":"single","joke":"Ein Satz.","id":35}""", Day);

        Assert.NotNull(joke);
        Assert.Equal("Ein Satz.", joke.Text);
        Assert.Null(joke.Punchline);
        Assert.Equal(35, joke.Id);
        Assert.Equal(Day, joke.Date);
    }

    [Fact]
    public void Parse_SplitsATwoPartJoke()
    {
        var joke = JokeApi.Parse("""{"error":false,"type":"twopart","setup":"Frage?","delivery":"Antwort.","id":0}""", Day);

        Assert.NotNull(joke);
        Assert.Equal("Frage?", joke.Text);
        Assert.Equal("Antwort.", joke.Punchline);
    }

    [Theory]
    [InlineData("""{"error":true,"code":106,"message":"Kein übereinstimmender Witz gefunden"}""")]
    [InlineData("""{"error":false,"type":"single","joke":" ","id":1}""")]
    [InlineData("""{"error":false,"type":"twopart","setup":"Frage?","id":1}""")]
    [InlineData("[]")]
    [InlineData("<html>kaputt</html>")]
    [InlineData("")]
    public void Parse_RejectsAnswersWithoutAJoke(string json) => Assert.Null(JokeApi.Parse(json, Day));

    [Theory]
    [InlineData(null, 0, 0)]    // allererster Witz
    [InlineData(3, 0, 4)]       // am nächsten Tag die nächste Nummer
    [InlineData(3, 2, 6)]       // zwei fehlende Nummern übersprungen
    [InlineData(JokeApi.MaxId, 0, 0)]    // danach geht es von vorne los
    [InlineData(JokeApi.MaxId, 1, 1)]
    public void NextId_WalksThroughAllJokes(int? last, int skip, int expected)
        => Assert.Equal(expected, JokeApi.NextId(last, skip));

    [Fact]
    public void NextId_ShowsEveryJokeBeforeRepeating()
    {
        int? id = null;
        var seen = new HashSet<int>();
        for (int day = 0; day <= JokeApi.MaxId; day++)
        {
            id = JokeApi.NextId(id);
            Assert.True(seen.Add(id.Value));
        }
    }

    [Fact]
    public void Url_AsksForGermanFamilyFriendlyJokes()
    {
        string url = JokeApi.UrlFor(7);
        Assert.Contains("lang=de", url);
        Assert.Contains("safe-mode", url);
        Assert.Contains("idRange=7", url);
    }

    [Fact]
    public void DailyJoke_SurvivesTheJsonRoundTrip()
    {
        var joke = new DailyJoke { Date = Day, Id = 4, Text = "Frage?", Punchline = "Antwort." };

        string json = JsonSerializer.Serialize(joke, AppJsonContext.Default.DailyJoke);
        var back = JsonSerializer.Deserialize(json, AppJsonContext.Default.DailyJoke);

        Assert.NotNull(back);
        Assert.Equal(Day, back.Date);
        Assert.Equal(4, back.Id);
        Assert.Equal("Frage?", back.Text);
        Assert.Equal("Antwort.", back.Punchline);
    }
}
