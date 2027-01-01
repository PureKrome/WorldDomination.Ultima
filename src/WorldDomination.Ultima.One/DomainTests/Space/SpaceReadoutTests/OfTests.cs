namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceReadoutTests;

public sealed class OfTests
{
    [Theory]
    [InlineData(0, "   0", true)]
    [InlineData(-5, "   0", true)]
    [InlineData(99, "  99", true)]
    [InlineData(100, " 100", false)]
    [InlineData(9999, "9999", false)]
    [InlineData(short.MaxValue, "9999", false)]
    public void Of_GivenAReadoutValue_ShouldClampToFourColumnsAndFlagLowValues(short value, string text, bool low)
    {
        // Act.
        var readout = SpaceReadout.Of(value);

        // Assert.
        readout.ShouldBe(new(text, low));
    }
}
