using WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests.MondainFrameFixture;

namespace WorldDomination.Ultima.One.DomainTests.Gen.GenBorderTests;

/// <summary>
/// <para>The border GEN's 3ad7 leaves on screen under OUT and MONDAIN.</para>
/// <para>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</para>
/// </summary>
public sealed class PaintTests
{
    [Fact]
    public void Paint_GivenTheBarsAndEdgeLines_ShouldDrawThem()
    {
        // Arrange.
        var screen = new int[GenBorder.Width * GenBorder.Height];

        // Act.
        GenBorder.Paint(screen, GenBorderFixture.Frame, GenBorderFixture.Bright, GenBorderFixture.Black);

        // Assert. Bars, then the inner edge lines at x 7 and 0x138 and y 7 and 0x98.
        GenBorderFixture.At(screen, 3, 100).ShouldBe(GenBorderFixture.Frame);
        GenBorderFixture.At(screen, 0x13b, 100).ShouldBe(GenBorderFixture.Frame);
        GenBorderFixture.At(screen, 100, 3).ShouldBe(GenBorderFixture.Frame);
        GenBorderFixture.At(screen, 100, 0x9b).ShouldBe(GenBorderFixture.Frame);
        GenBorderFixture.At(screen, 7, 100).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 0x138, 100).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 100, 7).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 100, 0x98).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 100, 0x9f).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 8, 8).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 100, 0xa0).ShouldBe(GenBorderFixture.Black);
    }

    [Fact]
    public void Paint_GivenTheStatusColumn_ShouldSplitItUnderTheMessageArea()
    {
        // Arrange.
        var screen = new int[GenBorder.Width * GenBorder.Height];

        // Act.
        GenBorder.Paint(screen, GenBorderFixture.Frame, GenBorderFixture.Bright, GenBorderFixture.Black);

        // Assert. Lines at x 0xf1 and 0xf6, frame colour between them, nothing below the message area's left part.
        GenBorderFixture.At(screen, 0xf1, 180).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 0xf6, 199).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 0xf3, 180).ShouldBe(GenBorderFixture.Frame);
        GenBorderFixture.At(screen, 0xf5, 0x9f).ShouldBe(GenBorderFixture.Frame);
        GenBorderFixture.At(screen, 0xf0, 180).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 0xf7, 180).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 10, 199).ShouldBe(GenBorderFixture.Black);
    }

    [Fact]
    public void Paint_GivenTheTopCorners_ShouldNotchThemOnly()
    {
        // Arrange.
        var screen = new int[GenBorder.Width * GenBorder.Height];

        // Act.
        GenBorder.Paint(screen, GenBorderFixture.Frame, GenBorderFixture.Bright, GenBorderFixture.Black);

        // Assert. Top notches are black; the bottom corners of the frame are not notched (no 048a bottom pair).
        GenBorderFixture.At(screen, 0, 0).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 3, 1).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 0, 5).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 5, 0).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 0x13f, 0).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 0x13f, 3).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 0x13a, 0).ShouldBe(GenBorderFixture.Black);
        GenBorderFixture.At(screen, 4, 4).ShouldBe(GenBorderFixture.Frame);
        GenBorderFixture.At(screen, 0, 0x9f).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 0x13f, 0x9f).ShouldBe(GenBorderFixture.Bright);
        GenBorderFixture.At(screen, 0, 0x9e).ShouldBe(GenBorderFixture.Frame);
        GenBorderFixture.At(screen, 0x13f, 0x9e).ShouldBe(GenBorderFixture.Frame);
    }

    [Fact]
    public void Paint_GivenAFilledScreen_ShouldLeaveTheViewAndTheMessageAreaForOutToClear()
    {
        // Arrange. OUT's view (8,8)-(0x137,0x97) and message rows hold what OUT puts there.
        var screen = new int[GenBorder.Width * GenBorder.Height];
        Array.Fill(screen, 9);

        // Act.
        GenBorder.Paint(screen, GenBorderFixture.Frame, GenBorderFixture.Bright, GenBorderFixture.Black);

        // Assert. The painter draws the border and the black corners only, so the view is untouched.
        GenBorderFixture.At(screen, 8, 8).ShouldBe(9);
        GenBorderFixture.At(screen, 0x137, 0x97).ShouldBe(9);
        GenBorderFixture.At(screen, 100, 0xa0).ShouldBe(9);
    }

    [Fact]
    public void Paint_GivenTheZtatsTitleWasPainted_ShouldMatchTheTopBandRestoreOf478e()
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
        GenBorder.Paint(screen, MondainFrameFixture.Frame, MondainFrameFixture.Bright, MondainFrameFixture.Black);

        // Assert.
        screen.ShouldBe(original);
        for (int x = 0x64; x <= 0xdc; x++)
        {
            MondainFrameFixture.At(screen, x, 0).ShouldBe(MondainFrameFixture.Frame);
            MondainFrameFixture.At(screen, x, 6).ShouldBe(MondainFrameFixture.Frame);
            MondainFrameFixture.At(screen, x, 7).ShouldBe(MondainFrameFixture.Bright);
        }
    }
}
