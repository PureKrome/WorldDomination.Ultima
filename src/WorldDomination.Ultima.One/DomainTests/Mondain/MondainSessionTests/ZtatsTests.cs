using WorldDomination.Ultima.One.DomainTests.Mondain.MondainStatsTests;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainSoundFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainStatsTests.MondainStatsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// <para>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </para>
/// <para>Z)tats (478e) and its helpers 40e9, 461c, 4645, 468f, 46ca and 46e5.</para>
/// </summary>
public sealed class ZtatsTests
{
    [Fact]
    public void Ztats_GivenTheZtatsCommand_ShouldRunTheEnemyTurnOnlyAfterTheScreens()
    {
        // Arrange. The adjacent boss would attack as soon as the turn ends.
        var encounter = MondainMessageFixture.Begin(
            new(4, 4),
            new(5, 4),
            800,
            Loud(MondainSoundFixture.Player()),
            roll: (low, _) => low,
            active: true);

        // Act.
        encounter.Ztats();
        var duringScreens = encounter.TakeSounds();
        int messagesDuringScreens = encounter.Messages.Count;
        encounter.ResumeAfterZtats();

        // Assert. 21d4 shows the screens (478e) before 186f.
        duringScreens.ShouldBeEmpty();
        messagesDuringScreens.ShouldBe(1);
        encounter.TakeSounds().ShouldBe([3, 2]);
        encounter.Messages.ShouldContain("Attacked by Mondain!");
    }

    [Fact]
    public void Ztats_GivenAPostponedTurn_ShouldFinishItOnTheNextCommand()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(
            new(4, 4),
            new(5, 4),
            800,
            Loud(MondainSoundFixture.Player()),
            roll: (low, _) => low,
            active: true);
        encounter.Ztats();

        // Act.
        encounter.Pass();

        // Assert. The turn after Z (3, 2) runs before Pass's own turn (3, 2).
        encounter.TakeSounds().ShouldBe([3, 2, 3, 2]);
    }

    [Fact]
    public void Ztats_GivenTheZtatsCommand_ShouldPrintTheCommandAndKeepTheScreensForOneCommand()
    {
        // Arrange.
        var encounter = Begin(MondainStatsFixture.Player());

        // Act.
        var action = encounter.Ztats();
        var screens = encounter.Stats;
        string echo = encounter.Messages[0];
        encounter.Pass();

        // Assert.
        action.ShouldBe(MondainAction.Ztats);
        echo.ShouldBe("Ztats");
        screens.ShouldNotBeNull().Pages.Count.ShouldBe(1);
        encounter.Stats.ShouldBeNull();
    }

    [Fact]
    public void Ztats_GivenTheZtatsCommand_ShouldRestartTheGemGlow()
    {
        // Arrange. 21d4 sets DS:204e; the redraw runs in 21f9 after the screens and sets the glow back to its first frame.
        var encounter = Begin(MondainStatsFixture.Player());
        encounter.Refuse(MondainRefusal.Hyperjump);
        encounter.PollWithoutKey();
        encounter.PollWithoutKey();
        encounter.PollWithoutKey();
        int midCycle = encounter.DisplayTileAt(new(14, 4));

        // Act.
        encounter.Ztats();
        int duringScreens = encounter.DisplayTileAt(new(14, 4));
        encounter.ResumeAfterZtats();

        // Assert.
        midCycle.ShouldBe(8);
        duringScreens.ShouldBe(9); // The command's own poll advanced the cycle; no redraw yet.
        encounter.DisplayTileAt(new(14, 4)).ShouldBe(6);
    }
}
