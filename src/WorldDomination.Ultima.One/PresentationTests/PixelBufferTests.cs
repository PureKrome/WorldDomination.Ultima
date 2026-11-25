using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>
/// The software primitives against the pixel coverage of the GDI calls they replace: FillRectangle covers a half-open
/// box, DrawRectangle with a 1-pixel pen covers width + 1 by height + 1 pixels, and the line is the inclusive DOS
/// Bresenham of 1000:3a1d. A one-off Windows run compared both paths on whole scenes; these tests pin the edges.
/// </summary>
public sealed class PixelBufferTests
{
    private const int Ink = 0xabcdef;

    [Fact]
    public void SetPixel_InsideAndOutside_ClipsToTheFrame()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.SetPixel(0, 0, Ink);
        buffer.SetPixel(319, 199, Ink);
        buffer.SetPixel(-1, 5, Ink);
        buffer.SetPixel(320, 5, Ink);
        buffer.SetPixel(5, -1, Ink);
        buffer.SetPixel(5, 200, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(0, 0), (319, 199)]);
    }

    [Fact]
    public void FillRect_Box_CoversTheHalfOpenRange()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.FillRect(10, 20, 3, 2, Ink);

        // Assert. GDI FillRectangle(x, y, 3, 2) lights x 10 to 12 and y 20 to 21.
        Lit(buffer).ShouldBe([(10, 20), (11, 20), (12, 20), (10, 21), (11, 21), (12, 21)]);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(5, 0)]
    [InlineData(-3, 5)]
    [InlineData(5, -3)]
    public void FillRect_EmptyOrNegativeSize_DrawsNothing(int width, int height)
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.FillRect(10, 10, width, height, Ink);

        // Assert.
        Lit(buffer).ShouldBeEmpty();
    }

    [Fact]
    public void FillRect_PartlyOffEveryEdge_KeepsOnlyTheVisiblePart()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.FillRect(-2, -2, 4, 4, Ink);
        buffer.FillRect(318, 198, 5, 5, Ink);

        // Assert. The first box keeps x 0 to 1 and y 0 to 1; the second x 318 to 319 and y 198 to 199.
        Lit(buffer).Count.ShouldBe(8);
        buffer.Pixels[0].ShouldBe(Ink);
        buffer.Pixels[PixelBuffer.Width + 1].ShouldBe(Ink);
        buffer.Pixels[198 * PixelBuffer.Width + 318].ShouldBe(Ink);
        buffer.Pixels[199 * PixelBuffer.Width + 319].ShouldBe(Ink);
    }

    [Fact]
    public void FillRect_FullyOutside_DrawsNothing()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.FillRect(-10, 5, 10, 5, Ink);
        buffer.FillRect(320, 5, 10, 5, Ink);
        buffer.FillRect(5, 200, 5, 5, Ink);
        buffer.FillRect(int.MaxValue - 1, 0, 10, 10, Ink);

        // Assert.
        Lit(buffer).ShouldBeEmpty();
    }

    [Fact]
    public void DrawRect_Outline_IsInclusiveOfWidthAndHeight()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawRect(10, 20, 3, 2, Ink);

        // Assert. GDI DrawRectangle(pen, 10, 20, 3, 2) outlines x 10 to 13 and y 20 to 22; the middle row has two pixels.
        Lit(buffer).ShouldBe(
        [
            (10, 20), (11, 20), (12, 20), (13, 20),
            (10, 21), (13, 21),
            (10, 22), (11, 22), (12, 22), (13, 22)
        ]);
    }

    [Fact]
    public void DrawRect_ZeroHeight_IsASingleHorizontalLine()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawRect(5, 5, 3, 0, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(5, 5), (6, 5), (7, 5), (8, 5)]);
    }

    [Fact]
    public void DrawRect_ZeroWidth_IsASingleVerticalLine()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawRect(5, 5, 0, 3, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(5, 5), (5, 6), (5, 7), (5, 8)]);
    }

    [Fact]
    public void DrawRect_OneByOne_HasNoInteriorGap()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawRect(5, 5, 1, 1, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(5, 5), (6, 5), (5, 6), (6, 6)]);
    }

    [Fact]
    public void DrawRect_NegativeSize_DrawsNothing()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawRect(5, 5, -1, 4, Ink);
        buffer.DrawRect(5, 5, 4, -1, Ink);

        // Assert.
        Lit(buffer).ShouldBeEmpty();
    }

    [Fact]
    public void DrawRect_RightAndBottomEdgesOffScreen_KeepsTheVisibleEdges()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act. The frame at x 7 to 312 and y 7 to 192 of the GEN screens is inside; this one is cut by the corner.
        buffer.DrawRect(317, 197, 5, 5, Ink);

        // Assert. Only the top edge (x 317 to 319) and the left edge (y 197 to 199) remain.
        Lit(buffer).ShouldBe([(317, 197), (318, 197), (319, 197), (317, 198), (317, 199)]);
    }

    [Fact]
    public void DrawLine_SinglePoint_LightsThatPixel()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawLine(4, 4, 4, 4, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(4, 4)]);
    }

    [Theory]
    [InlineData(2, 3, 6, 3)]
    [InlineData(6, 3, 2, 3)]
    [InlineData(3, 2, 3, 6)]
    [InlineData(3, 6, 3, 2)]
    public void DrawLine_AxisAligned_IsInclusiveOfBothEnds(int x0, int y0, int x1, int y1)
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawLine(x0, y0, x1, y1, Ink);

        // Assert.
        Lit(buffer).Count.ShouldBe(5);
        buffer.Pixels[y0 * PixelBuffer.Width + x0].ShouldBe(Ink);
        buffer.Pixels[y1 * PixelBuffer.Width + x1].ShouldBe(Ink);
    }

    [Fact]
    public void DrawLine_Diagonal_LightsOnePixelPerStep()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act. The 048a notches are four such lines in each corner.
        buffer.DrawLine(4, 0, 0, 4, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(4, 0), (3, 1), (2, 2), (1, 3), (0, 4)]);
    }

    [Fact]
    public void DrawLine_Shallow_FollowsTheDosBresenhamSteps()
    {
        // Arrange. The right cap edge of GEN's 387e: (0,0) to (7,3).
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawLine(0, 0, 7, 3, Ink);

        // Assert. The error term starts at dx + dy = 4 and steps y when 2 * error <= dx.
        Lit(buffer).ShouldBe([(0, 0), (1, 0), (2, 1), (3, 1), (4, 2), (5, 2), (6, 3), (7, 3)]);
    }

    [Fact]
    public void DrawLine_ReversedEndpoints_LightsTheSamePixelCountEndToEnd()
    {
        // Arrange.
        var forward = new PixelBuffer();
        var backward = new PixelBuffer();

        // Act.
        forward.DrawLine(0, 3, 7, 7, Ink);
        backward.DrawLine(7, 7, 0, 3, Ink);

        // Assert. Both runs touch both ends; Bresenham may break ties differently by direction, as the DOS routine does.
        Lit(forward).Count.ShouldBe(8);
        Lit(backward).Count.ShouldBe(8);
        forward.Pixels[3 * PixelBuffer.Width].ShouldBe(Ink);
        backward.Pixels[7 * PixelBuffer.Width + 7].ShouldBe(Ink);
    }

    [Fact]
    public void DrawLine_RunningOffTheFrame_ClipsPerPixel()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawLine(-3, 0, 2, 0, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(0, 0), (1, 0), (2, 0)]);
    }

    [Fact]
    public void DrawGlyph_CellMask_StampsSetBitsLeftmostFirst()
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
    public void DrawGlyph_MaskAboveAndBelowTheCell_LandsOnTheNeighbouringRows()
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
    public void DrawGlyph_AtTheFrameEdge_ClipsTheOverhang()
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
    public void DrawText_SpacesAndEmptyMasks_DrawNothing()
    {
        // Arrange. The source would ink every cell, so only the skipped space proves the rule.
        var glyphs = new FixedGlyphs(top: 0, [0x80, 0, 0, 0, 0, 0, 0, 0]);
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawText(glyphs, new ScreenText(1, 2, "a b", 0), Ink);

        // Assert. Columns 1 and 3, not column 2.
        Lit(buffer).ShouldBe([(8, 16), (24, 16)]);
    }

    [Fact]
    public void DrawGlyph_EmptyMask_DrawsNothing()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawGlyph(new FixedGlyphs(top: 0, []), 'x', 1, 1, Ink);

        // Assert.
        Lit(buffer).ShouldBeEmpty();
    }

    [Fact]
    public void Clear_FillsTheWholeFrame()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.Clear(Ink);

        // Assert.
        buffer.Pixels.Length.ShouldBe(320 * 200);
        buffer.Pixels.ShouldAllBe(pixel => pixel == Ink);
    }

    private static List<(int X, int Y)> Lit(PixelBuffer buffer)
    {
        var lit = new List<(int, int)>();
        for (int i = 0; i < buffer.Pixels.Length; i++)
        {
            if (buffer.Pixels[i] != 0)
            {
                lit.Add((i % PixelBuffer.Width, i / PixelBuffer.Width));
            }
        }

        return lit;
    }

    private sealed class FixedGlyphs(int top, byte[] mask) : IGlyphSource
    {
        public ReadOnlySpan<byte> GetMask(char character, out int rowOffset)
        {
            rowOffset = top;
            return mask;
        }
    }
}
