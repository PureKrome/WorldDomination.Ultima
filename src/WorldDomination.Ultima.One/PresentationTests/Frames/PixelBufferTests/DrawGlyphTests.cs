using static WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests.PixelBufferFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests;

/// <summary>
/// The software primitives against the pixel coverage of the GDI calls they replace: FillRectangle covers a half-open
/// box, DrawRectangle with a 1-pixel pen covers width + 1 by height + 1 pixels, and the line is the inclusive DOS
/// Bresenham of 1000:3a1d. A one-off Windows run compared both paths on whole scenes; these tests pin the edges.
/// </summary>
public sealed class DrawGlyphTests
{
    [Fact]
    public void DrawGlyph_GivenACellMask_ShouldStampSetBitsLeftmostFirst()
    {
        // Arrange. Bit 0x80 is the leftmost pixel; row 1 holds only the rightmost pixel.
        var glyphs = new FixedGlyphs(top: 0, [0x80, 0x01, 0, 0, 0, 0, 0, 0xff]);
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawGlyph(glyphs, 'x', column: 2, row: 3, Ink);

        // Assert.
        var lit = Lit(buffer);
        lit.ShouldContain((16, 24));
        lit.ShouldContain((23, 25));
        lit.Count.ShouldBe(10);
        lit.Where(point => point.Y == 31).Count().ShouldBe(8);
    }

    [Fact]
    public void DrawGlyph_GivenAMaskAboveAndBelowTheCell_ShouldLandOnTheNeighbouringRows()
    {
        // Arrange. Two rows above the cell, the eight cell rows, then a descender row below.
        var glyphs = new FixedGlyphs(top: -2, [0x80, 0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0x80]);
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawGlyph(glyphs, 'g', column: 1, row: 1, Ink);

        // Assert. Rows 6, 7 and 16 of the frame.
        Lit(buffer).ShouldBe([(8, 6), (8, 7), (8, 16)]);
    }

    [Fact]
    public void DrawGlyph_GivenAGlyphAtTheFrameEdge_ShouldClipTheOverhang()
    {
        // Arrange. Eleven mask rows from one above the cell to two below it, inked on the first and the last.
        var glyphs = new FixedGlyphs(top: -1, [0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x80]);
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawGlyph(glyphs, 'x', column: 0, row: 0, Ink);
        buffer.DrawGlyph(glyphs, 'x', column: 39, row: 24, Ink);

        // Assert. The row above the frame and the row below it are dropped; the other two ink rows stay.
        Lit(buffer).ShouldBe([(0, 9), (312, 191)]);
    }

    [Fact]
    public void DrawGlyph_GivenAnEmptyMask_ShouldDrawNothing()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawGlyph(new FixedGlyphs(top: 0, []), 'x', 1, 1, Ink);

        // Assert.
        Lit(buffer).ShouldBeEmpty();
    }
}
