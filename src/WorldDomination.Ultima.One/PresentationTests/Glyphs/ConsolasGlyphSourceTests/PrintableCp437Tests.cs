namespace WorldDomination.Ultima.One.PresentationTests.Glyphs.ConsolasGlyphSourceTests;

public sealed class PrintableCp437Tests
{
    [Fact]
    public void PrintableCp437_GivenTheCharacterSet_ShouldHoldAsciiAndCp437High() =>
        ConsolasGlyphSource.PrintableCp437.Count().ShouldBe(95 + 128);
}
