using static WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests.PixelBufferFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests;

/// <summary>
/// The software primitives against the pixel coverage of the GDI calls they replace: FillRectangle covers a half-open
/// box, DrawRectangle with a 1-pixel pen covers width + 1 by height + 1 pixels, and the line is the inclusive DOS
/// Bresenham of 1000:3a1d. A one-off Windows run compared both paths on whole scenes; these tests pin the edges.
/// </summary>
public sealed class SetPixelTests
{
    [Fact]
    public void SetPixel_GivenPointsInsideAndOutside_ShouldClipToTheFrame()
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
}
