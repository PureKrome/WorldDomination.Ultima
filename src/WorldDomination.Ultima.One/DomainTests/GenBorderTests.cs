using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The border GEN's 3ad7 leaves on screen under OUT and MONDAIN.</summary>
public sealed class GenBorderTests
{
    private const int Black = 0, Frame = 1, Bright = 2;

    [Fact]
    public void Paint_DrawsTheBarsAndTheEdgeLines()
    {
        // Arrange.
        var screen = new int[GenBorder.Width * GenBorder.Height];

        // Act.
        GenBorder.Paint(screen, Frame, Bright, Black);

        // Assert. Bars, then the inner edge lines at x 7 and 0x138 and y 7 and 0x98.
        At(screen, 3, 100).ShouldBe(Frame);
        At(screen, 0x13b, 100).ShouldBe(Frame);
        At(screen, 100, 3).ShouldBe(Frame);
        At(screen, 100, 0x9b).ShouldBe(Frame);
        At(screen, 7, 100).ShouldBe(Bright);
        At(screen, 0x138, 100).ShouldBe(Bright);
        At(screen, 100, 7).ShouldBe(Bright);
        At(screen, 100, 0x98).ShouldBe(Bright);
        At(screen, 100, 0x9f).ShouldBe(Bright);
        At(screen, 8, 8).ShouldBe(Black);
        At(screen, 100, 0xa0).ShouldBe(Black);
    }

    [Fact]
    public void Paint_SplitsTheStatusColumnUnderTheMessageArea()
    {
        // Arrange.
        var screen = new int[GenBorder.Width * GenBorder.Height];

        // Act.
        GenBorder.Paint(screen, Frame, Bright, Black);

        // Assert. Lines at x 0xf1 and 0xf6, frame colour between them, nothing below the message area's left part.
        At(screen, 0xf1, 180).ShouldBe(Bright);
        At(screen, 0xf6, 199).ShouldBe(Bright);
        At(screen, 0xf3, 180).ShouldBe(Frame);
        At(screen, 0xf5, 0x9f).ShouldBe(Frame);
        At(screen, 0xf0, 180).ShouldBe(Black);
        At(screen, 0xf7, 180).ShouldBe(Black);
        At(screen, 10, 199).ShouldBe(Black);
    }

    [Fact]
    public void Paint_NotchesTheTopCornersOnly()
    {
        // Arrange.
        var screen = new int[GenBorder.Width * GenBorder.Height];

        // Act.
        GenBorder.Paint(screen, Frame, Bright, Black);

        // Assert. Top notches are black; the bottom corners of the frame are not notched (no 048a bottom pair).
        At(screen, 0, 0).ShouldBe(Black);
        At(screen, 3, 1).ShouldBe(Black);
        At(screen, 0, 5).ShouldBe(Black);
        At(screen, 5, 0).ShouldBe(Black);
        At(screen, 0x13f, 0).ShouldBe(Black);
        At(screen, 0x13f, 3).ShouldBe(Black);
        At(screen, 0x13a, 0).ShouldBe(Black);
        At(screen, 4, 4).ShouldBe(Frame);
        At(screen, 0, 0x9f).ShouldBe(Bright);
        At(screen, 0x13f, 0x9f).ShouldBe(Bright);
        At(screen, 0, 0x9e).ShouldBe(Frame);
        At(screen, 0x13f, 0x9e).ShouldBe(Frame);
    }

    [Fact]
    public void Paint_LeavesTheViewAndTheMessageAreaForOutToClear()
    {
        // Arrange. OUT's view (8,8)-(0x137,0x97) and message rows hold what OUT puts there.
        var screen = new int[GenBorder.Width * GenBorder.Height];
        Array.Fill(screen, 9);

        // Act.
        GenBorder.Paint(screen, Frame, Bright, Black);

        // Assert. The painter draws the border and the black corners only, so the view is untouched.
        At(screen, 8, 8).ShouldBe(9);
        At(screen, 0x137, 0x97).ShouldBe(9);
        At(screen, 100, 0xa0).ShouldBe(9);
    }

    private static int At(int[] screen, int x, int y) => screen[y * GenBorder.Width + x];
}
