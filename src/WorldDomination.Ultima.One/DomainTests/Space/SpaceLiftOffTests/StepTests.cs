using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceLiftOffTests;

public sealed class StepTests
{
    [Fact]
    public void Step_GivenNoKeys_ShouldCountTenToOneAtEighteenTicksThenLiftOff()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();
        var waits = new List<int>();

        // Act.
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => 0);
            waits.Add(liftOff.WaitTicks);
        }

        // Assert.
        waits.ShouldBe([18, 18, 18, 18, 18, 18, 18, 18, 18, 18, 0]);
        liftOff.Lines.ShouldBe(["", Countdown, SpaceTexts.LiftedOff, ""]);
    }

    [Fact]
    public void Step_GivenAKeyOnTheThirdStep_ShouldStopAfterThatStepWithoutWaiting()
    {
        // Arrange.
        var liftOff = new SpaceLiftOff();
        int reads = 0;

        // Act.
        while (!liftOff.IsComplete)
        {
            liftOff.Step(() => ++reads == 3 ? (byte)' ' : (byte)0);
        }

        // Assert.
        reads.ShouldBe(3);
        liftOff.Lines.ShouldBe(["", "10" + SpaceTexts.CountdownDots + "9" + SpaceTexts.CountdownDots + "8" + SpaceTexts.CountdownDots, SpaceTexts.LiftedOff, ""]);
    }
}
