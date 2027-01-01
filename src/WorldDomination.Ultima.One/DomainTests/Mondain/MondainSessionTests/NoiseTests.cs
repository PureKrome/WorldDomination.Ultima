using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// <para>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</para>
/// <para>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </para>
/// </summary>
public sealed class NoiseTests
{
    [Fact]
    public void Noise_GivenTheNoiseCommand_ShouldToggleTheRecordSoundFlag()
    {
        // Arrange.
        byte[] player = MondainFixture.Player(100, 800);
        MondainFixture.Word(player, 0x38, 1);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.Noise();
        string off = encounter.Messages[0];
        encounter.Noise();

        // Assert.
        off.ShouldBe("Noise off");
        encounter.Messages[0].ShouldBe("Noise on");
    }

    [Fact]
    public void Noise_GivenTheSoundFlagIsToggled_ShouldGateEverySound()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 7), 800);

        // Act. N turns it on (0576 itself plays nothing), the next N turns it off again.
        encounter.Noise();
        var afterOn = encounter.TakeSounds();
        encounter.Unrecognized();
        var whileOn = encounter.TakeSounds();
        encounter.Noise();
        encounter.Unrecognized();
        var afterOff = encounter.TakeSounds();

        // Assert.
        afterOn.ShouldBeEmpty();
        whileOn.ShouldBe([1]);
        afterOff.ShouldBeEmpty();
    }
}
