using static WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests.PixelBufferFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests;

/// <summary>
/// The software primitives against the pixel coverage of the GDI calls they replace: FillRectangle covers a half-open
/// box, DrawRectangle with a 1-pixel pen covers width + 1 by height + 1 pixels, and the line is the inclusive DOS
/// Bresenham of 1000:3a1d. A one-off Windows run compared both paths on whole scenes; these tests pin the edges.
/// </summary>
public sealed class DrawTextTests
{
    [Fact]
    public void DrawText_GivenSpacesAndEmptyMasks_ShouldDrawNothing()
    {
        // Arrange. The source would ink every cell, so only the skipped space proves the rule.
        var glyphs = new FixedGlyphs(top: 0, [0x80, 0, 0, 0, 0, 0, 0, 0]);
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawText(glyphs, new ScreenText(1, 2, "a b", 0), Ink);

        // Assert. Columns 1 and 3, not column 2.
        Lit(buffer).ShouldBe([(8, 16), (24, 16)]);
    }
}
