using static WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests.PixelBufferFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests;

/// <summary>
/// The software primitives against the pixel coverage of the GDI calls they replace: FillRectangle covers a half-open
/// box, DrawRectangle with a 1-pixel pen covers width + 1 by height + 1 pixels, and the line is the inclusive DOS
/// Bresenham of 1000:3a1d. A one-off Windows run compared both paths on whole scenes; these tests pin the edges.
/// </summary>
public sealed class ClearTests
{
    [Fact]
    public void Clear_GivenAnyFrame_ShouldFillTheWholeFrame()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.Clear(Ink);

        // Assert.
        buffer.Pixels.Length.ShouldBe(320 * 200);
        buffer.Pixels.ShouldAllBe(pixel => pixel == Ink);
    }
}
