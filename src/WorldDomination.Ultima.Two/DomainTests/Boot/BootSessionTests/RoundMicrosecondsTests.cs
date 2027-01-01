namespace WorldDomination.Ultima.Two.DomainTests.Boot.BootSessionTests;

public sealed class RoundMicrosecondsTests : BootSessionTestsBase
{
    [Fact]
    public void RoundMicroseconds_GivenTheStartSpeed_ShouldBeTheCountedInstructionsAtTwoMicrosecondsEach()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        double wait = session.RoundMicroseconds.ShouldNotBeNull();
        Rounds(session, (BootScript.IntroWaitRounds + 1) * 2 + BootScript.IntroWaitRounds);
        double hold = session.RoundMicroseconds.ShouldNotBeNull();

        // Assert.
        wait.ShouldBe(40.0);
        session.Phase.ShouldBe(BootPhase.IntroHold);
        hold.ShouldBe(((1 + (2 * 0x2c00) + 1 + 1 + 4 + 2) * 2.0));
    }

    [Fact]
    public void RoundMicroseconds_GivenPollOnlyPhases_ShouldBeNull()
    {
        // Arrange.
        var session = ToTitle(_file);

        // Act and assert.
        session.RoundMicroseconds.ShouldBeNull();
    }

    [Fact]
    public void RoundMicroseconds_GivenTheSlowestSpeed_ShouldAddTheDelayLoopWork()
    {
        // Arrange.
        var speed = new GameSpeed();
        var session = new BootSession(_file, speed);
        speed.Value = GameSpeed.Ceiling;
        speed.Rebuild();

        // Act.
        double wait = session.RoundMicroseconds.ShouldNotBeNull();

        // Assert.
        wait.ShouldBe((20 + (28 * 23)) * 2.0);
    }
}
