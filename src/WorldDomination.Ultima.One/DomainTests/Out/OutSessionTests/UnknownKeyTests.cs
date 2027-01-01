using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OverworldSurvivalFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

public sealed class UnknownKeyTests
{
    [Fact]
    public void UnknownKey_GivenSoundOn_ShouldQueueSoundOne()
    {
        // Arrange.
        var session = OutSoundFixture.Start(soundOn: true);

        // Act.
        session.UnknownKey('?');

        // Assert.
        session.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void UnknownKey_GivenAPrintableFallback_ShouldSpendOneTurnAndResetTheIdleCounter()
    {
        // Arrange.
        var session = OverworldSurvivalFixture.Start(OverworldSurvivalFixture.Player());
        Advance(session, 3 * 1499);

        // Act.
        bool ignored = session.UnknownKey('\t') || session.UnknownKey('B');
        bool unknown = session.UnknownKey('?');
        bool nextPollPassed = session.PollWithoutKey();

        // Assert.
        ignored.ShouldBeFalse();
        unknown.ShouldBeTrue();
        nextPollPassed.ShouldBeFalse();
        session.Turns.ShouldBe(StartingTurns + 1);
    }
}
