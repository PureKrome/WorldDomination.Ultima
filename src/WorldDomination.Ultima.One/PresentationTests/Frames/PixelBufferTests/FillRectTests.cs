using static WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests.PixelBufferFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests;

/// <summary>
/// The software primitives against the pixel coverage of the GDI calls they replace: FillRectangle covers a half-open
/// box, DrawRectangle with a 1-pixel pen covers width + 1 by height + 1 pixels, and the line is the inclusive DOS
/// Bresenham of 1000:3a1d. A one-off Windows run compared both paths on whole scenes; these tests pin the edges.
/// </summary>
public sealed class FillRectTests
{
    [Fact]
    public void FillRect_GivenABox_ShouldCoverTheHalfOpenRange()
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
    public void FillRect_GivenAnEmptyOrNegativeSize_ShouldDrawNothing(int width, int height)
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.FillRect(10, 10, width, height, Ink);

        // Assert.
        Lit(buffer).ShouldBeEmpty();
    }

    [Fact]
    public void FillRect_GivenARectPartlyOffEveryEdge_ShouldKeepOnlyTheVisiblePart()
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
    public void FillRect_GivenARectFullyOutside_ShouldDrawNothing()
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
}
