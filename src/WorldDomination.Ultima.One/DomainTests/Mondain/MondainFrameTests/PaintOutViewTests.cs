using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests.MondainFrameFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainFrameTests;

/// <summary>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</summary>
public sealed class PaintOutViewTests
{
    [Fact]
    public void PaintOutView_GivenAnOutView_ShouldPlaceTheViewInsideTheBorderAtEightEight()
    {
        // Arrange. A view whose corners are told apart and a bordered screen.
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        view[0] = 3;
        view[^1] = 5;
        var screen = Painted();
        int[] palette = [0, 10, 11, 12, 13, 14];

        // Act.
        MondainFrame.PaintOutView(screen, view, palette);

        // Assert. The view fills (8,8)-(311,151); the border lines at 7 and 0x138 stay.
        At(screen, 8, 8).ShouldBe(12);
        At(screen, 311, 151).ShouldBe(14);
        At(screen, 7, 8).ShouldBe(Bright);
        At(screen, 0x138, 8).ShouldBe(Bright);
        At(screen, 8, 7).ShouldBe(Bright);
        At(screen, 8, 0x98).ShouldBe(Bright);
    }

    [Fact]
    public void PaintOutView_GivenTheLargeIntroBoxIsCleared_ShouldLeaveTheOutViewRingVisible()
    {
        // Arrange. The OUT view fills (8,8)-(311,151) and the intro box clears (22,15)-(300,143) (047d).
        var view = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        Array.Fill(view, (byte)1);
        var screen = new int[MondainFrame.Width * 200];
        MondainFrame.PaintOutView(screen, view, [0, 9]);
        var (left, top, right, bottom) = MondainArena.IntroPages(VideoAdapter.Ega)[0].Clear;

        // Act. 047d clears the box.
        for (int y = top; y <= bottom; y++)
        {
            Array.Fill(screen, 0, y * MondainFrame.Width + left, right - left + 1);
        }

        // Assert. Fourteen columns on the left, eleven on the right, seven rows on top and eight below stay.
        At(screen, 8, 80).ShouldBe(9);
        At(screen, 21, 80).ShouldBe(9);
        At(screen, 22, 80).ShouldBe(0);
        At(screen, 300, 80).ShouldBe(0);
        At(screen, 301, 80).ShouldBe(9);
        At(screen, 311, 80).ShouldBe(9);
        At(screen, 100, 8).ShouldBe(9);
        At(screen, 100, 14).ShouldBe(9);
        At(screen, 100, 15).ShouldBe(0);
        At(screen, 100, 143).ShouldBe(0);
        At(screen, 100, 144).ShouldBe(9);
        At(screen, 100, 151).ShouldBe(9);
    }
}
