using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

public sealed class ToggleSoundTests
{
    [Fact]
    public void ToggleSound_GivenTheSoundCommand_ShouldFlipTheRecordFlagAndCountATurn()
    {
        // Arrange.
        var session = Start(soundOn: true);
        uint turns = session.Turns;

        // Act.
        bool? off = session.ToggleSound();
        bool? on = session.ToggleSound();

        // Assert.
        off.ShouldBe(false);
        on.ShouldBe(true);
        session.SoundEnabled.ShouldBeTrue();
        session.Turns.ShouldBe(turns + 2);
    }

    [Fact]
    public void ToggleSound_GivenThePlayerIsDead_ShouldDoNothing()
    {
        // Arrange. Zero food kills the player after the first command.
        var session = Start(soundOn: false, food: 0);
        session.UnknownKey('?');
        session.IsDead.ShouldBeTrue();

        // Act.
        var result = session.ToggleSound();

        // Assert.
        result.ShouldBeNull();
        session.SoundEnabled.ShouldBeFalse();
    }
}
