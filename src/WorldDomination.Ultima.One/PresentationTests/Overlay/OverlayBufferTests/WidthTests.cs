namespace WorldDomination.Ultima.One.PresentationTests.Overlay.OverlayBufferTests;

/// <summary>
/// The 640 x 400 overlay buffer. Solid glyphs ink every non-space cell, so a snapshot of cell colours shows exactly where the panel,
/// the selection bar and each kind of text sit, independent of the font.
/// </summary>
public sealed class WidthTests
{
    [Fact]
    public void Width_GivenTheOverlayBuffer_ShouldBeTwiceTheFrameAndTheSameShape()
    {
        // Arrange.
        // Act.
        // Assert.
        OverlayBuffer.Width.ShouldBe(PixelBuffer.Width * 2);
        OverlayBuffer.Height.ShouldBe(PixelBuffer.Height * 2);
        (OverlayBuffer.Width * PixelBuffer.Height).ShouldBe(OverlayBuffer.Height * PixelBuffer.Width);
    }
}
