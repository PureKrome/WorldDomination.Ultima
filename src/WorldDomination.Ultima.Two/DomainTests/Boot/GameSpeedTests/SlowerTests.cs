using static WorldDomination.Ultima.Two.DomainTests.Sound.SpeakerConditionsTests.SteadySoundFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Boot.GameSpeedTests;

public sealed class SlowerTests
{
    [Fact]
    public void Slower_GivenAWrappedHighValue_ShouldBeRefused()
    {
        // Arrange.
        var speed = new GameSpeed { Value = 0xfeff };

        // Act.
        bool changed = speed.Slower();

        // Assert.
        changed.ShouldBeFalse();
        speed.Value.ShouldBe((ushort)0xfeff);
    }

    [Fact]
    public void Slower_GivenRepeatedSteps_ShouldStepUpAndStopAtTheCeiling()
    {
        // Arrange.
        var speed = new GameSpeed { Value = 0x3800 };

        // Act.
        bool first = speed.Slower();
        bool second = speed.Slower();

        // Assert.
        first.ShouldBeTrue();
        second.ShouldBeFalse();
        speed.Value.ShouldBe(GameSpeed.Ceiling);
    }

    [Fact]
    public void Slower_GivenEveryStepFromTheStartSpeed_ShouldCoverTheSlowestAndTheFastestLevels()
    {
        var levels = EveryLevel();

        levels.First().Level.ShouldBe(GameSpeed.LevelCount);
        levels.Last().Level.ShouldBe(1);
        levels.Last().DelayRounds(SpeakerTiming.SpinDelayIndex).ShouldBeGreaterThan(0);
    }
}
