namespace WorldDomination.Ultima.Two.PresentationTests.Video.ScreenFontTests;

public sealed class GlyphTests
{
    [Fact]
    public void Glyph_GivenASymbolCode_ShouldDrawTheSymbolAtTheTopOfTheCell()
    {
        // Act.
        var glyph = ScreenFont.Glyph(TimePeriodSymbols.FirstCode, out int top);

        // Assert.
        top.ShouldBe(0);
        glyph.ToArray().ShouldBe(TimePeriodSymbols.Mask(TimePeriodSymbols.FirstCode).ToArray());
    }
}
