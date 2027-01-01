using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainAnimationFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// <para>The per-poll frames drawn by 1477: hazard, gem glow and boss body.</para>
/// <para>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</para>
/// <para>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </para>
/// </summary>
public sealed class GetTests
{
    [Fact]
    public void Get_GivenTheGemIsDestroyed_ShouldStopGlowing()
    {
        // Arrange.
        var encounter = MondainFixture.Start(
            MondainFixture.Fixture(new(13, 4), new(2, 2), 800),
            MondainFixture.Player(100, 800));
        encounter.Move(OutDirection.North);
        encounter.Move(OutDirection.South);

        // Act.
        encounter.Get();
        encounter.PollWithoutKey();

        // Assert.
        encounter.DisplayTileAt(Gem).ShouldBe(0);
    }

    [Fact]
    public void Get_GivenNoGemIsAdjacent_ShouldPrintNothingHere()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Get();

        // Assert.
        encounter.Messages[0].ShouldBe("Get (Gem)..'tis nothing here!");
    }

    [Fact]
    public void Get_GivenAnAdjacentGem_ShouldPrintTheDamageAndDestruction()
    {
        // Arrange. Three quarters of 100 Hits.
        var encounter = Begin(new(13, 4), new(2, 2), 800);

        // Act.
        encounter.Get();

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Get (Gem)... 75 damage!", "The Gem is DESTROYED!"]);
    }

    [Fact]
    public void Get_GivenNoGemIsAdjacent_ShouldPlaySoundOne()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Get();

        // Assert.
        encounter.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Get_GivenAnAdjacentGem_ShouldPlayFiveHitSounds()
    {
        // Arrange.
        var encounter = Loud(new(13, 4), new(2, 2));

        // Act.
        encounter.Get();

        // Assert.
        encounter.TakeSounds().ShouldBe([2, 2, 2, 2, 2]);
    }

    [Fact]
    public void Get_GivenACollapsedBossAndSoundOff_ShouldPlayThreeVictoryTones()
    {
        // Arrange. 1ea8 forces the flag on, but the five hit sounds before it respect the clear flag.
        var encounter = MondainMessageFixture.Begin(new(13, 4), new(2, 2), 0);

        // Act.
        encounter.Get();

        // Assert.
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Victory>();
        encounter.TakeSounds().ShouldBe([5, 5, 5]);
    }

    [Fact]
    public void Get_GivenDiagonalProximityToTheGem_ShouldChargeTheTruncatedCostOnce()
    {
        // Arrange.
        var encounter = Start(
            Fixture(
                new(12, 3),
                new(18, 8),
                800),
            MondainFixture.Player(101, 800));

        // Act.
        var outOfReach = encounter.Get();
        encounter.Move(OutDirection.East);
        bool activatedByMovement = encounter.IsActive;
        var got = encounter.Get();
        var again = encounter.Get();

        // Assert.
        outOfReach.ShouldBe(MondainAction.NoGem);
        activatedByMovement.ShouldBeTrue();
        got.ShouldBe(MondainAction.GemDestroyed);
        again.ShouldBe(MondainAction.NoGem);
        encounter.TileAt(new(14, 4)).ShouldBe((byte)0);
        encounter.Health.ShouldBe(26);
        encounter.GemDestroyed.ShouldBeTrue();
        encounter.Outcome.ShouldBeNull();
    }

    [Fact]
    public void Get_GivenACollapsedBossAndEmptyFood_ShouldProcessVictoryBeforeLoss()
    {
        // Arrange.
        var exe = Fixture(
            new(13, 3),
            new(11, 3),
            -10);
        exe.Form = MondainForm.Collapsed;
        var encounter = Start(exe, MondainFixture.Player(100, 0));

        // Act.
        var action = encounter.Get();

        // Assert.
        action.ShouldBe(MondainAction.GemDestroyed);
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Victory>();
    }
}
