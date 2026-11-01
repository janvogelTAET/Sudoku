namespace SudokuWeb.Jokes;

/// <summary>Der Witz eines Tages, so wie er im localStorage liegt.</summary>
public class DailyJoke
{
    public DateOnly Date { get; set; }

    /// <summary>Nummer bei der Witz-API; der nächste Tag macht mit der folgenden Nummer weiter.</summary>
    public int Id { get; set; }

    public string Text { get; set; } = "";

    /// <summary>Auflösung bei zweiteiligen Witzen; null, wenn der Witz nur aus einem Satz besteht.</summary>
    public string? Punchline { get; set; }
}
