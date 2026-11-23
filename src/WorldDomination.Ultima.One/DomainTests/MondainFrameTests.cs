using WorldDomination.Ultima.One.Domain.Mondain;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</summary>
public sealed class MondainFrameTests
{
    private const int Black = 0, Frame = 1, Bright = 2, Dirt = 9;

    [Fact]
    public void Paint_DrawsTheBarsAndTheEdgeLines()
    {
        // Arrange.
        var screen = new int[MondainFrame.Width * 200];

        // Act.
        MondainFrame.Paint(screen, Frame, Bright, Black);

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
    public void Paint_SplitsTheStatusColumnAndNotchesTheTopCorners()
    {
        // Arrange.
        var screen = new int[MondainFrame.Width * 200];

        // Act.
        MondainFrame.Paint(screen, Frame, Bright, Black);

        // Assert.
        At(screen, 0xf1, 180).ShouldBe(Bright);
        At(screen, 0xf6, 199).ShouldBe(Bright);
        At(screen, 0xf3, 180).ShouldBe(Frame);
        At(screen, 0, 0).ShouldBe(Black);
        At(screen, 3, 1).ShouldBe(Black);
        At(screen, 0x13f, 0).ShouldBe(Black);
        At(screen, 0x13f, 3).ShouldBe(Black);
        At(screen, 10, 10).ShouldBe(Black);
    }

    [Fact]
    public void EraseTopBand_RemovesTheTitleAndKeepsTheBorderLine()
    {
        // Arrange. A title drawn on the border.
        var screen = Painted();
        Array.Fill(screen, Dirt, 2 * MondainFrame.Width + 0x60, 10);

        // Act. 3c46.
        MondainFrame.EraseTopBand(screen, Frame, Bright);

        // Assert.
        At(screen, 0x60, 2).ShouldBe(Frame);
        At(screen, 0x50, 7).ShouldBe(Bright);
        At(screen, 0xd8, 7).ShouldBe(Bright);
        At(screen, 0x4f, 7).ShouldBe(Bright);
        At(screen, 0x60, 8).ShouldBe(Frame);
        At(screen, 0x4f, 8).ShouldBe(Black);
    }

    [Fact]
    public void EraseBottomBand_RemovesTheTitleAndKeepsBothEdgeLines()
    {
        // Arrange.
        var screen = Painted();
        Array.Fill(screen, Dirt, 0x9b * MondainFrame.Width + 0x60, 10);

        // Act. 3bf6.
        MondainFrame.EraseBottomBand(screen, Frame, Bright);

        // Assert.
        At(screen, 0x60, 0x9b).ShouldBe(Frame);
        At(screen, 0x60, 0x98).ShouldBe(Bright);
        At(screen, 0x60, 0x9f).ShouldBe(Bright);
        At(screen, 0x60, 0x99).ShouldBe(Frame);
        At(screen, 0x60, 0x9e).ShouldBe(Frame);
    }

    [Fact]
    public void RestoreTopTitle_PutsTheBorderBackUnderTheReadyTitle()
    {
        // Arrange. Ready erased the whole band and drew its title.
        var screen = Painted();
        MondainFrame.EraseTopBand(screen, Frame, Bright);
        Array.Fill(screen, Dirt, 2 * MondainFrame.Width + 0x80, 0x30);

        // Act. 41cf.
        MondainFrame.RestoreTopTitle(screen, Frame, Bright);

        // Assert. The restored span equals the original border and the rest of the band is untouched.
        var original = Painted();
        for (int y = 0; y <= 7; y++)
        {
            for (int x = MondainFrame.ReadyLeft; x <= MondainFrame.ReadyRight; x++)
            {
                At(screen, x, y).ShouldBe(At(original, x, y));
            }
        }

        At(screen, 0x7e, 8).ShouldBe(Frame);
    }

    [Fact]
    public void Paint_AfterTheZtatsTitle_MatchesTheTopBandRestoreOf478e()
    {
        // Arrange. 478e ends with a frame fill of (0x64,0)-(0xdc,6) and a bright line at y 7 over the Ztats title caps.
        var original = Painted();
        var screen = Painted();
        for (int y = 0; y < 8; y++)
        {
            Array.Fill(screen, Dirt, y * MondainFrame.Width + 0x68, 8);
            Array.Fill(screen, Dirt, y * MondainFrame.Width + 200, 8);
        }

        // Act. The arena redraw repaints the border.
        MondainFrame.Paint(screen, Frame, Bright, Black);

        // Assert.
        screen.ShouldBe(original);
        for (int x = 0x64; x <= 0xdc; x++)
        {
            At(screen, x, 0).ShouldBe(Frame);
            At(screen, x, 6).ShouldBe(Frame);
            At(screen, x, 7).ShouldBe(Bright);
        }
    }

    private static int[] Painted()
    {
        var screen = new int[MondainFrame.Width * 200];
        MondainFrame.Paint(screen, Frame, Bright, Black);
        return screen;
    }

    private static int At(int[] screen, int x, int y) => screen[y * MondainFrame.Width + x];
}
