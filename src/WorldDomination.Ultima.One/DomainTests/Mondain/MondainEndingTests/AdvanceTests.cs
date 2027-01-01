using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests.MondainScreenFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainEndingTests;

/// <summary>The intro screens, the death box and the victory sequence (1b9b-1de6, 12ec, 1ea8, 1f31).</summary>
public sealed class AdvanceTests
{
    [Fact]
    public void Advance_GivenTheGemIsDestroyedWithTheBossDown_ShouldGoThroughPreludeThenImageThenRestartLine()
    {
        // Arrange. The boss is down with the gem intact; destroying the gem wins (1119).
        var encounter = Start(new(13, 4), new(2, 2), health: 100, bossHealth: 0);

        // Act.
        encounter.Get();
        var ending = encounter.Ending.ShouldNotBeNull();
        bool early = ending.Press(MondainEnding.PreludeKeyTick - 1);
        var duringDelay = ending.Phase;
        bool accepted = ending.Press(MondainEnding.PreludeKeyTick);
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
}
