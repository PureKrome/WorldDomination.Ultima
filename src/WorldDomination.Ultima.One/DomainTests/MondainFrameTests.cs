using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The border left on screen by GEN's 3ad7, and the title bands (3bf6, 3c46, 41cf) cut into it.</summary>
public sealed class MondainFrameTests
{
    private const int Black = 0, Frame = 1, Bright = 2, Dirt = 9;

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
        GenBorder.Paint(screen, Frame, Bright, Black);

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
        GenBorder.Paint(screen, Frame, Bright, Black);
        return screen;
    }

    private static int At(int[] screen, int x, int y) => screen[y * MondainFrame.Width + x];

    [Fact]
    public void PaintOutView_PutsTheViewInsideTheBorderAtEightEight()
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
    public void LargeIntroFrame_LeavesTheOutViewRingVisible()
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

    [Fact]
    public void IntroPages_PrintAtTheRowsOfTheDosCalls()
    {
        // Arrange. 1b9b: print_at(col,row) at (5,3), (5,4), (12,6), (4,9), (5,11), (11,12), (4,14), (6,15), (6,16).
        var first = MondainArena.IntroPages(VideoAdapter.Ega)[0];

        // Act.
        var cells = first.Runs.Where(run => run.Colour is null).Select(run => (run.Column, run.Row)).ToArray();

        // Assert. The row is the first-pushed argument of 04a2, so the first line is on row 3, not 2.
        cells.ShouldBe([(5, 3), (5, 4), (12, 6), (4, 9), (5, 11), (11, 12), (4, 14), (6, 15), (6, 16)]);
    }

    [Fact]
    public void InheritMessageArea_KeepsOutRowsAndMarkersUntilMondainScrollsThem()
    {
        // Arrange. OUT's rows after "West" and "Board Time Machine": markers beside both lines, an empty row 24.
        var encounter = MondainMessageTests.Begin(new(4, 4), new(7, 4), 800);

        // Act.
        encounter.InheritMessageArea(["", "West", "Board Time Machine", ""], [new(0, 22, true), new(0, 23, true)]);

        // Assert. Nothing prints during the intro, so the rows stay; 3c7c then scrolls text and markers up together.
        encounter.Log.ShouldBe(["", "West", "Board Time Machine", ""]);
        encounter.LogMarks.ShouldBe([false, true, true, true]);
        encounter.Pass();
        encounter.Log.ShouldBe(["West", "Board Time Machine", "Pass", ""]);
        encounter.LogMarks.ShouldBe([true, true, true, true]);
    }

    [Fact]
    public void RealBoardTimeMachine_InheritedRowsAreWhatDosLeavesOnScreen()
    {
        // Arrange. OUT on a time machine tile with all four gems, after a refused HyperJump command.
        byte[] player = InteriorDataFixture.Player(39, 39);
        MondainTests.Word(player, 0x16, 1);
        for (int gem = 0; gem < 4; gem++)
        {
            MondainTests.Word(player, 0x4c + 2 * gem, -1);
        }

        MondainTests.Word(player, 0xaa, 1);
        MondainTests.Word(player, 0xc4, 18);
        MondainTests.Word(player, 0xc6, 2);
        MondainTests.Word(player, 0xc8, 39);
        MondainTests.Word(player, 0xca, 39);
        var map = new byte[OutMap.FileSize];
        Array.Fill(map, (byte)0x11);
        var outlook = OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => player,
                "MAP.BIN" => map,
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
        outlook.Interact('H');

        // Act. 118d prints the Board line; ac0a/add3 end it, and 126a/1135 exec MONDAIN.
        outlook.Interact('B');
        var encounter = MondainMessageTests.Begin(new(4, 4), new(7, 4), 800);
        encounter.InheritMessageArea(outlook.MessageRows, outlook.Caps);

        // Assert. Row 22 is the older command, row 23 the Board line, each with a marker; row 24 is blank.
        outlook.PendingMondainDeparture.ShouldNotBeNull();
        encounter.Log.ShouldBe(["", OutText.HyperJump, "Board Time Machine", ""]);
        encounter.LogMarks.ShouldBe([false, true, true, true]);
    }
}
