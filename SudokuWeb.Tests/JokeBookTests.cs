using SudokuWeb.Jokes;

namespace SudokuWeb.Tests;

public class JokeBookTests
{
    [Fact]
    public void SameDay_GivesTheSameJoke()
    {
        var day = new DateOnly(2026, 12, 1);
        Assert.Same(JokeBook.For(day), JokeBook.For(day));
    }

    [Fact]
    public void NoJokeRepeats_UntilAllWereShown()
    {
        var start = new DateOnly(2026, 12, 1);
        var seen = new HashSet<Joke>();
        for (int i = 0; i < JokeBook.All.Count; i++)
            Assert.True(seen.Add(JokeBook.For(start.AddDays(i))));
    }

    [Fact]
    public void AllJokes_HaveSetupAndPunchline_AndAreUnique()
    {
        Assert.All(JokeBook.All, joke =>
        {
            Assert.False(string.IsNullOrWhiteSpace(joke.Setup));
            Assert.False(string.IsNullOrWhiteSpace(joke.Punchline));
        });
        Assert.Equal(JokeBook.All.Count, JokeBook.All.Select(j => j.Setup).Distinct().Count());
    }

    [Theory]
    [InlineData("Computer")]
    [InlineData("Informatik")]
    [InlineData("Programm")]
    [InlineData("Bit")]
    [InlineData("Ping")]
    public void NoTechJokes(string word)
        => Assert.DoesNotContain(JokeBook.All, j => $"{j.Setup} {j.Punchline}".Split(' ', '-', '.', ',', '?', '!')
            .Any(w => w == word || (word.Length > 4 && w.StartsWith(word))));   // "Ping" ja, "Pinguin" nein
}
