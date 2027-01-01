namespace WorldDomination.Ultima.One.PresentationTests.Frames.CellCanvasTests;

/// <summary>
/// The 640 x 400 overlay buffer. Solid glyphs ink every non-space cell, so a snapshot of cell colours shows exactly where the panel,
/// the selection bar and each kind of text sit, independent of the font.
/// </summary>
public sealed class FillRectTests
{
    [Fact]
    public void FillRect_GivenShapesOutsideTheBuffer_ShouldClipWhatItDraws()
    {
        // Arrange.
        var buffer = new OverlayBuffer();

        // Act.
        buffer.FillRect(-5, -5, 10, 10, 0x123456);
        buffer.FillRect(OverlayBuffer.Width - 3, OverlayBuffer.Height - 3, 10, 10, 0x654321);
        buffer.DrawFrame(-2, -2, OverlayBuffer.Width + 4, OverlayBuffer.Height + 4, 0xabcdef);
        buffer.DrawText(new SyntheticScenes.SolidGlyphs(), "AB", OverlayBuffer.Columns - 1, OverlayBuffer.Rows - 1, 0x111111);

        // Assert.
        buffer.Pixels[0].ShouldBe(0x123456);
        buffer.Pixels[4 * OverlayBuffer.Width + 4].ShouldBe(0x123456);
        buffer.Pixels[5 * OverlayBuffer.Width + 5].ShouldBe(0);
        buffer.Pixels[^1].ShouldBe(0x111111);
        buffer.Pixels[(OverlayBuffer.Height - 1) * OverlayBuffer.Width + OverlayBuffer.Width - 4].ShouldBe(0x111111);
    }
}
