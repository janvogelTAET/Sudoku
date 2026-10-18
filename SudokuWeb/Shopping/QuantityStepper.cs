namespace SudokuWeb.Shopping;

/// <summary>
/// Die −/+ Knöpfe im Bearbeiten-Dialog: zählen eine einfache Stückzahl hoch und runter.
/// Keine Menge bedeutet "eins"; ein Stück wird deshalb nie als "1" gespeichert.
/// Mengen mit Einheit ("500 g") oder Bruch ("1/2") lassen sich so nicht verändern.
/// </summary>
public static class QuantityStepper
{
    public const int Max = 99;

    /// <summary>Ist die Menge leer oder eine einfache Zahl?</summary>
    public static bool CanStep(string? quantity)
    {
        string q = (quantity ?? "").Trim();
        return q.Length <= 2 && q.All(char.IsAsciiDigit);
    }

    /// <summary>Erhöht (+1) oder verringert (−1) die Stückzahl; andere Mengen bleiben unverändert.</summary>
    public static string Step(string? quantity, int delta)
    {
        if (!CanStep(quantity)) return (quantity ?? "").Trim();

        string q = (quantity ?? "").Trim();
        int count = q.Length == 0 ? 1 : int.Parse(q);
        count = Math.Clamp(count + delta, 1, Max);
        return count == 1 ? "" : count.ToString();
    }
}
