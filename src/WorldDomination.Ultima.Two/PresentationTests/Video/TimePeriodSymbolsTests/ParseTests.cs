namespace WorldDomination.Ultima.Two.PresentationTests.Video.TimePeriodSymbolsTests;

public sealed class ParseTests
{
    [Fact]
    public void Parse_GivenBits_ShouldReadThemLeftToRight()
    {
        // Arrange: the first row of the first symbol is "#.......", the rest blank, and four more blank symbols.
        string text = "; comment\n#.......\n" + string.Join('\n', Enumerable.Repeat("........", 39));

        // Act.
        var masks = TimePeriodSymbols.Parse(text);

        // Assert.
        masks.Length.ShouldBe(5);
        masks[0][0].ShouldBe((byte)0x80);
        masks[4][7].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData("........")]
    public void Parse_GivenAWrongShape_ShouldThrow(string row)
    {
        Should.Throw<InvalidDataException>(() => TimePeriodSymbols.Parse(row));
        Should.Throw<InvalidDataException>(() => TimePeriodSymbols.Parse(string.Join('\n', Enumerable.Repeat("........x", 40))));
    }
}
