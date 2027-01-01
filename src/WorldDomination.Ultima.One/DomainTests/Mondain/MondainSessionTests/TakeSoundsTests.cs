using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </summary>
public sealed class TakeSoundsTests
{
    [Fact]
    public void TakeSounds_GivenTheSoundFlagIsClear_ShouldRequestNothing()
    {
        // Arrange. The default record has the flag off, so 053d skips 3d20.
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Unrecognized();
        encounter.Move(OutDirection.West);

        // Assert.
        encounter.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void TakeSounds_GivenQueuedSounds_ShouldClearTheQueue()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));
        encounter.Unrecognized();

        // Act.
        var first = encounter.TakeSounds();
        var second = encounter.TakeSounds();

        // Assert.
        first.ShouldBe([1]);
        second.ShouldBeEmpty();
    }
}
