using static WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests.PixelBufferFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests;

/// <summary>
/// The software primitives against the pixel coverage of the GDI calls they replace: FillRectangle covers a half-open
/// box, DrawRectangle with a 1-pixel pen covers width + 1 by height + 1 pixels, and the line is the inclusive DOS
/// Bresenham of 1000:3a1d. A one-off Windows run compared both paths on whole scenes; these tests pin the edges.
/// </summary>
public sealed class DrawRectTests
{
    [Fact]
    public void DrawRect_GivenAnOutline_ShouldBeInclusiveOfWidthAndHeight()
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
    public void DrawRect_GivenZeroHeight_ShouldBeASingleHorizontalLine()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawRect(5, 5, 3, 0, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(5, 5), (6, 5), (7, 5), (8, 5)]);
    }

    [Fact]
    public void DrawRect_GivenZeroWidth_ShouldBeASingleVerticalLine()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawRect(5, 5, 0, 3, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(5, 5), (5, 6), (5, 7), (5, 8)]);
    }

    [Fact]
    public void DrawRect_GivenOneByOne_ShouldHaveNoInteriorGap()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawRect(5, 5, 1, 1, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(5, 5), (6, 5), (5, 6), (6, 6)]);
    }

    [Fact]
    public void DrawRect_GivenANegativeSize_ShouldDrawNothing()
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
    public void DrawRect_GivenTheRightAndBottomEdgesOffScreen_ShouldKeepTheVisibleEdges()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act. The frame at x 7 to 312 and y 7 to 192 of the GEN screens is inside; this one is cut by the corner.
        buffer.DrawRect(317, 197, 5, 5, Ink);

        // Assert. Only the top edge (x 317 to 319) and the left edge (y 197 to 199) remain.
        Lit(buffer).ShouldBe([(317, 197), (318, 197), (319, 197), (317, 198), (317, 199)]);
    }
}
