using static WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests.PixelBufferFixture;

namespace WorldDomination.Ultima.One.PresentationTests.Frames.PixelBufferTests;

/// <summary>
/// The software primitives against the pixel coverage of the GDI calls they replace: FillRectangle covers a half-open
/// box, DrawRectangle with a 1-pixel pen covers width + 1 by height + 1 pixels, and the line is the inclusive DOS
/// Bresenham of 1000:3a1d. A one-off Windows run compared both paths on whole scenes; these tests pin the edges.
/// </summary>
public sealed class DrawLineTests
{
    [Fact]
    public void DrawLine_GivenASinglePoint_ShouldLightThatPixel()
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
    public void DrawLine_GivenAnAxisAlignedLine_ShouldBeInclusiveOfBothEnds(int x0, int y0, int x1, int y1)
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
    public void DrawLine_GivenADiagonal_ShouldLightOnePixelPerStep()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act. The 048a notches are four such lines in each corner.
        buffer.DrawLine(4, 0, 0, 4, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(4, 0), (3, 1), (2, 2), (1, 3), (0, 4)]);
    }

    [Fact]
    public void DrawLine_GivenAShallowLine_ShouldFollowTheDosBresenhamSteps()
    {
        // Arrange. The right cap edge of GEN's 387e: (0,0) to (7,3).
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawLine(0, 0, 7, 3, Ink);

        // Assert. The error term starts at dx + dy = 4 and steps y when 2 * error <= dx.
        Lit(buffer).ShouldBe([(0, 0), (1, 0), (2, 1), (3, 1), (4, 2), (5, 2), (6, 3), (7, 3)]);
    }

    [Fact]
    public void DrawLine_GivenReversedEndpoints_ShouldLightTheSamePixelCountEndToEnd()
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
    public void DrawLine_GivenALineRunningOffTheFrame_ShouldClipPerPixel()
    {
        // Arrange.
        var buffer = new PixelBuffer();

        // Act.
        buffer.DrawLine(-3, 0, 2, 0, Ink);

        // Assert.
        Lit(buffer).ShouldBe([(0, 0), (1, 0), (2, 0)]);
    }
}
