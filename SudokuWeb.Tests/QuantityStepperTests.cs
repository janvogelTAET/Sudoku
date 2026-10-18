namespace SudokuWeb.Tests;

public class QuantityStepperTests
{
    [Theory]
    [InlineData("", 1, "2")]       // keine Menge = eins, also wird daraus zwei
    [InlineData("2", 1, "3")]
    [InlineData("9", 1, "10")]
    [InlineData("98", 1, "99")]
    [InlineData("99", 1, "99")]    // Obergrenze
    [InlineData("3", -1, "2")]
    [InlineData("2", -1, "")]      // zurück auf eins = keine Menge
    [InlineData("", -1, "")]
    [InlineData("1", -1, "")]
    [InlineData("1", 1, "2")]
    [InlineData("0", 1, "")]        // 0 + 1 = ein Stück = keine Menge
    [InlineData("  4 ", 1, "5")]
    public void StepsPlainCounts(string quantity, int delta, string expected)
        => Assert.Equal(expected, QuantityStepper.Step(quantity, delta));

    [Theory]
    [InlineData("500 g")]
    [InlineData("1,5 l")]
    [InlineData("1/2")]
    [InlineData("2 Packungen")]
    [InlineData("100")]
    public void LeavesOtherQuantitiesAlone(string quantity)
    {
        Assert.False(QuantityStepper.CanStep(quantity));
        Assert.Equal(quantity, QuantityStepper.Step(quantity, 1));
        Assert.Equal(quantity, QuantityStepper.Step(quantity, -1));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData(null, true)]
    [InlineData("7", true)]
    [InlineData("12", true)]
    public void CanStepPlainCounts(string? quantity, bool expected)
        => Assert.Equal(expected, QuantityStepper.CanStep(quantity));

    [Fact]
    public void RoundTrip_UpThenDown()
    {
        string q = "";
        q = QuantityStepper.Step(q, 1);
        q = QuantityStepper.Step(q, 1);
        Assert.Equal("3", q);
        q = QuantityStepper.Step(q, -1);
        q = QuantityStepper.Step(q, -1);
        Assert.Equal("", q);
    }
}
