namespace WorldDomination.Ultima.One.PresentationTests.Glyphs.ConsolasGlyphSourceTests;

public sealed class GetMaskTests
{
    [Fact]
    public void GetMask_GivenEveryPrintableCharacter_ShouldBeFourteenRowsFromThreeAboveTheCellOrEmpty()
    {
        foreach (char character in ConsolasGlyphSource.PrintableCp437)
        {
            int length = ConsolasGlyphSourceFixture.Glyphs.GetMask(character, out int top).Length;
            top.ShouldBe(-ConsolasGlyphSource.Margin);
            (length is 0 or ConsolasGlyphSource.Rows).ShouldBeTrue($"U+{(int)character:X4}");
        }
    }

    [Fact]
    public void GetMask_GivenEveryVisibleAsciiCharacter_ShouldHaveInk()
    {
        foreach (char character in ConsolasGlyphSource.PrintableCp437.Where(character => character is > ' ' and <= '~'))
        {
            ConsolasGlyphSourceFixture.Glyphs.GetMask(character, out _).Length.ShouldBe(ConsolasGlyphSource.Rows, $"'{character}'");
        }
    }

    [Theory]
    [InlineData('►', true)]
    [InlineData('◄', false)]
    public void GetMask_GivenAnArrowCharacter_ShouldComeFromTheIbmBitmaps(char arrow, bool pointRight)
    {
        var mask = ConsolasGlyphSourceFixture.Glyphs.GetMask(arrow, out int top);

        top.ShouldBe(0);
        mask.ToArray().ShouldBe(SpaceGlyph.Bitmap(pointRight).ToArray());
    }

    [Theory]
    [InlineData(' ')]
    [InlineData(' ')]
    [InlineData('中')]
    [InlineData('Ā')]
    public void GetMask_GivenABlankOrNonCp437Character_ShouldHaveNoInk(char character) =>
        ConsolasGlyphSourceFixture.Glyphs.GetMask(character, out _).Length.ShouldBe(0);

    [Fact]
    public void GetMask_GivenCapitalA_ShouldKeepTheConsolasPixels() =>
        ConsolasGlyphSourceFixture.Glyphs.GetMask('A', out _).ToArray().ShouldBe(
            [0x00, 0x00, 0x00, 0x00, 0x10, 0x28, 0x28, 0x44, 0x7c, 0x44, 0x00, 0x00, 0x00, 0x00]);

    [Fact]
    public void GetMask_GivenACp437HighGlyph_ShouldKeepItsTablePlace() =>
        ConsolasGlyphSourceFixture.Glyphs.GetMask('é', out _).ToArray().ShouldBe(
            [0x00, 0x00, 0x08, 0x10, 0x00, 0x18, 0x24, 0x3c, 0x20, 0x1c, 0x00, 0x00, 0x00, 0x00]);

    [Fact]
    public void GetMask_GivenLowercaseG_ShouldDescendBelowTheCell()
    {
        var mask = ConsolasGlyphSourceFixture.Glyphs.GetMask('g', out int top).ToArray();
        int belowCell = PixelBuffer.CellSize - top;

        mask[belowCell..].ShouldContain(row => row != 0);
    }
}
