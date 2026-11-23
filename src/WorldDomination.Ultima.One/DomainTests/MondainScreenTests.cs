using System.Text;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</summary>
public sealed class MondainScreenTests
{
    private const int Data = MondainTests.Data;

    [Fact]
    public void IntroPages_FourScreens_PlaceEveryLineAtItsDosCell()
    {
        // Arrange.
        var arena = Arena();

        // Act.
        var pages = arena.IntroPages(VideoAdapter.Ega);

        // Assert. 1b9b, 1caf, 1d53 and 1d94 call 04a2 with these (column, row) pairs.
        pages.Count.ShouldBe(4);
        pages.ShouldAllBe(page => page.Size == MondainDialogSize.Large);
        pages[0].Runs.Where(run => run.Colour is null).Select(run => (run.Column, run.Row)).ShouldBe(
            [(5, 3), (5, 4), (12, 6), (4, 9), (5, 11), (11, 12), (4, 14), (6, 15), (6, 16)]);
        pages[1].Runs.Select(run => (run.Column, run.Row)).ShouldBe(
            [(4, 4), (4, 5), (4, 6), (16, 7), (4, 9), (12, 10), (4, 12), (8, 13), (9, 14)]);
        pages[2].Runs.Select(run => (run.Column, run.Row)).ShouldBe([(4, 8), (4, 9), (12, 10)]);
        pages[3].Runs.Select(run => (run.Column, run.Row)).ShouldBe([(11, 6), (9, 7), (4, 8), (9, 13)]);
        pages[0].Runs[0].Text.ShouldBe("Entering the craft, thou dost");
        pages[3].Runs[^1].Text.ShouldBe("Good luck, this is it!");
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, new[] { 2, 1, 1, 3 })]
    [InlineData(VideoAdapter.Ega, new[] { 12, 10, 9, 15 })]
    [InlineData(VideoAdapter.Tandy, new[] { 12, 10, 9, 15 })]
    public void IntroPages_GemHoles_AreColouredRedGreenBlueWhite(
        VideoAdapter adapter,
        int[] colours)
    {
        // Arrange.
        var arena = Arena();

        // Act.
        var holes = arena.IntroPages(adapter)[0].Runs.Where(run => run.Colour is not null).ToList();

        // Assert.
        holes.Select(run => run.Colour!.Value).ShouldBe(colours);
        holes.Select(run => (run.Column, run.Row)).ShouldBe([(12, 7), (17, 7), (22, 7), (27, 7)]);
    }

    [Fact]
    public void Dialogs_Rectangles_MatchTheFrameRoutines()
    {
        // Arrange.
        var arena = Arena();

        // Act.
        var large = arena.IntroPages(VideoAdapter.Ega)[0];
        var small = arena.DeathDialog();

        // Assert. 047d clears (22,15)-(300,143) and 0423 draws (25,18)-(297,140); 0518 and 04be use the small box.
        large.Clear.ShouldBe((22, 15, 300, 143));
        large.Frame.ShouldBe((25, 18, 297, 140));
        small.Clear.ShouldBe((31, 23, 287, 127));
        small.Frame.ShouldBe((34, 26, 284, 124));
    }

    [Fact]
    public void DeathDialog_ThreeLines_AreCentredByTheirOwnPadding()
    {
        // Arrange.
        var arena = Arena();

        // Act.
        var runs = arena.DeathDialog().Runs;

        // Assert.
        runs.Select(run => (run.Column, run.Row, run.Text)).ShouldBe(
            [
                (5, 6, "   Thou hast been defeated by"),
                (5, 7, "      Mondain the Wizard!"),
                (5, 12, "    THE UNIVERSE IS DOOMED!")
            ]);
    }

    [Fact]
    public void Intro_SpaceAndEnter_AdvanceOtherKeysDoNot()
    {
        // Arrange.
        var intro = new MondainIntro(Arena(), VideoAdapter.Ega);

        // Act and assert.
        intro.Prompt.ShouldBe("Press Space to continue: ");
        intro.Press('x').ShouldBeFalse();
        intro.Press(' ').ShouldBeTrue();
        intro.Press('\r').ShouldBeTrue();
        intro.Press('\n').ShouldBeFalse();
        intro.IsComplete.ShouldBeFalse();
        intro.Press(' ').ShouldBeTrue();
        intro.Press(' ').ShouldBeTrue();
        intro.IsComplete.ShouldBeTrue();
        intro.Page.ShouldBeNull();
        intro.Press(' ').ShouldBeFalse();
    }

    [Fact]
    public void Defeat_ProvidesTheBoxAndKeepsTheLossHold()
    {
        // Arrange.
        var encounter = Start(new(6, 4), new(7, 4), health: 1);

        // Act.
        encounter.Move(OutDirection.East);

        // Assert.
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        encounter.DefeatDialog.Runs.Count.ShouldBe(3);
    }

    [Fact]
    public void Victory_PreludeThenImageThenRestartLine()
    {
        // Arrange. The boss is down with the gem intact; destroying the gem wins (1119).
        var encounter = Start(new(13, 4), new(2, 2), health: 100, bossHealth: 0);

        // Act.
        encounter.Get();
        var ending = encounter.Ending.ShouldNotBeNull();
        bool early = ending.Press(MondainEnding.PreludeDelayTicks - 1);
        var duringDelay = ending.Phase;
        bool accepted = ending.Press(MondainEnding.PreludeDelayTicks);
        ending.Advance(MondainEnding.ImageHoldTicks - 1);
        var beforeHold = ending.Phase;
        ending.Advance(MondainEnding.ImageHoldTicks);

        // Assert.
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Victory>();
        early.ShouldBeFalse();
        duringDelay.ShouldBe(MondainEndingPhase.Prelude);
        accepted.ShouldBeTrue();
        beforeHold.ShouldBe(MondainEndingPhase.Image);
        ending.Phase.ShouldBe(MondainEndingPhase.Restart);
        ending.Dialog.Runs.Select(run => (run.Column, run.Row, run.Text)).ShouldBe([(11, 8, "THOU ART VICTORIOUS!")]);
        ending.RestartText.ShouldBe("Press CONTROL-ALT-DEL to Restart");
    }

    [Fact]
    public void Victory_NoEndingBeforeTheWin()
    {
        // Arrange.
        var encounter = Start(new(4, 4), new(7, 7), health: 100);

        // Act.
        encounter.Pass();

        // Assert.
        encounter.Ending.ShouldBeNull();
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, 3, 2, 1)]
    [InlineData(VideoAdapter.Ega, 11, 1, 12)]
    [InlineData(VideoAdapter.Tandy, 11, 1, 12)]
    public void Colours_FollowThe3f58RoleTable(
        VideoAdapter adapter,
        int text,
        int frame,
        int low)
    {
        // Arrange, act and assert. 3f58 stores DS:2046, DS:2042 and DS:2044 per adapter.
        MondainColours.Text(adapter).ShouldBe(text);
        MondainColours.Frame(adapter).ShouldBe(frame);
        MondainColours.Highlight(adapter).ShouldBe(low);
    }

    private static MondainArena Arena()
    {
        byte[] exe = MondainTests.Executable(new(4, 4), new(7, 7), 800);
        Place(exe);
        return MondainTests.ReadArena(exe);
    }

    private static MondainSession Start(
        MondainPosition player,
        MondainPosition boss,
        int health,
        int bossHealth = 800)
    {
        byte[] exe = MondainTests.Executable(player, boss, bossHealth);
        Place(exe);
        return MondainTests.Start(exe, MondainTests.Player(health, 800));
    }

    private static void Place(byte[] exe)
    {
        (int Offset, string Text)[] strings =
        [
            (0x509, "   Thou hast been defeated by"), (0x527, "      Mondain the Wizard!"),
            (0x541, "    THE UNIVERSE IS DOOMED!"), (0x61a, "Entering the craft, thou dost"),
            (0x638, "remark upon four holes marked:"), (0x657, "R    G    B    W"),
            (0x668, "The proper gems fit in each hole."), (0x68a, "Further examination leads thee"),
            (0x6a9, "to two discoveries:"), (0x6bd, "There is a button marked LAUNCH,"),
            (0x6de, "and thou art locked in, with"), (0x6fb, "nothing to do but press it!"),
            (0x717, "As soon as thou hast pressed the"), (0x738, "large black button, lights begin"),
            (0x759, "  to dance across the control"), (0x777, "screens."),
            (0x780, " Generators shake the very floor"), (0x7a1, "beneath thy feet."),
            (0x7b3, "The small craft begins to tremble"), (0x7d5, "and rattle as thy journey"),
            (0x7ef, "through time begins..."), (0x806, "After but a few moments thou dost"),
            (0x828, "feel a strong magic pulling thee"), (0x849, "from thy craft..."),
            (0x85b, "...A moment later,"), (0x86e, "thou art face to face"),
            (0x884, " with the evil Mondain himself!"), (0x8a4, "Good luck, this is it!"),
            (0x8c3, "THOU ART VICTORIOUS!"), (0x8e0, "Press CONTROL-ALT-DEL to Restart"),
            (0xa82, "Press Space to continue: ")
        ];
        foreach (var (offset, text) in strings)
        {
            Encoding.ASCII.GetBytes(text).CopyTo(exe, Data + offset);
        }
    }
}
