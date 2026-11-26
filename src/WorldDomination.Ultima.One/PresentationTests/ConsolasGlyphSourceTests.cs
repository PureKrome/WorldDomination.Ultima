using WorldDomination.Ultima.One.Domain.Space;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

public sealed class ConsolasGlyphSourceTests
{
    private static readonly ConsolasGlyphSource Glyphs = new();

    [Fact]
    public void ThePrintableSetHoldsAsciiAndCp437High() =>
        ConsolasGlyphSource.PrintableCp437.Count().ShouldBe(95 + 128);

    [Fact]
    public void EveryMaskIsFourteenRowsFromThreeAboveTheCellOrEmpty()
    {
        foreach (char character in ConsolasGlyphSource.PrintableCp437)
        {
            int length = Glyphs.GetMask(character, out int top).Length;
            top.ShouldBe(-ConsolasGlyphSource.Margin);
            (length is 0 or ConsolasGlyphSource.Rows).ShouldBeTrue($"U+{(int)character:X4}");
        }
    }

    [Fact]
    public void EveryVisibleAsciiCharacterHasInk()
    {
        foreach (char character in ConsolasGlyphSource.PrintableCp437.Where(character => character is > ' ' and <= '~'))
        {
            Glyphs.GetMask(character, out _).Length.ShouldBe(ConsolasGlyphSource.Rows, $"'{character}'");
        }
    }

    [Theory]
    [InlineData('►', true)]
    [InlineData('◄', false)]
    public void ArrowsComeFromTheIbmBitmaps(char arrow, bool pointRight)
    {
        var mask = Glyphs.GetMask(arrow, out int top);

        top.ShouldBe(0);
        mask.ToArray().ShouldBe(SpaceGlyph.Bitmap(pointRight).ToArray());
    }

    [Theory]
    [InlineData(' ')]
    [InlineData(' ')]
    [InlineData('中')]
    [InlineData('Ā')]
    public void BlankAndNonCp437CharactersHaveNoInk(char character) =>
        Glyphs.GetMask(character, out _).Length.ShouldBe(0);

    [Fact]
    public void CapitalAKeepsTheConsolasPixels() =>
        Glyphs.GetMask('A', out _).ToArray().ShouldBe(
            [0x00, 0x00, 0x00, 0x00, 0x10, 0x28, 0x28, 0x44, 0x7c, 0x44, 0x00, 0x00, 0x00, 0x00]);

    [Fact]
    public void ACp437HighGlyphKeepsItsTablePlace() =>
        Glyphs.GetMask('é', out _).ToArray().ShouldBe(
            [0x00, 0x00, 0x08, 0x10, 0x00, 0x18, 0x24, 0x3c, 0x20, 0x1c, 0x00, 0x00, 0x00, 0x00]);

    [Fact]
    public void LowercaseGDescendsBelowTheCell()
    {
        var mask = Glyphs.GetMask('g', out int top).ToArray();
        int belowCell = PixelBuffer.CellSize - top;

        mask[belowCell..].ShouldContain(row => row != 0);
    }
}
