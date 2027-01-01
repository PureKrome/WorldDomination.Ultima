using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainMessageFixture;
using static WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests.MondainSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>
/// <para>The lines MONDAIN prints through 3b46 and 30f2, ported from the DOS data segment.</para>
/// <para>
/// The sound requests MONDAIN makes through 053d (gated on the record's sound flag, word 0x38) into 3d20, whose
/// ten routines at DS:0aa2 are byte-identical to OUT's table.
/// </para>
/// </summary>
public sealed class AttackTests
{
    [Fact]
    public void Attack_GivenADirectionWithNothingInLine_ShouldPrintTheEchoThenMissed()
    {
        // Arrange. Nothing in line with the west shot.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        encounter.Attack(OutDirection.West);

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Attack with bow: West", "Missed!"]);
    }

    [Fact]
    public void Attack_GivenTheBossIsInLine_ShouldPrintTheHitDamage()
    {
        // Arrange. The damage roll is roll(2, Strength + 3 x weapon) = roll(2, 51) = 51 for the bow and the hit roll 100 is within Agility + 50 = 149.
        var encounter = Begin(new(4, 4), new(6, 4), 800);

        // Act.
        encounter.Attack(OutDirection.East);

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Attack with bow: East", "Hit Mondain! 51 damage!"]);
    }

    [Fact]
    public void Attack_GivenNoDirection_ShouldPrintNothing()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800);

        // Act.
        var action = encounter.Attack(null);

        // Assert.
        action.ShouldBe(MondainAction.Cancelled);
        encounter.Messages[0].ShouldBe("Attack with bow: nothing");
    }

    [Fact]
    public void Attack_GivenARangeZeroWeapon_ShouldPrintTheQuestionMark()
    {
        // Arrange. Weapon 4 (rope) has range 0 at DS:0cd2.
        byte[] player = MondainFixture.Player(100, 800);
        MondainFixture.Word(player, 0x2a, 4);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.Attack(null);

        // Assert.
        encounter.Messages[0].ShouldBe("Attack with rope?");
    }

    [Fact]
    public void Attack_GivenTheAttackDropsTheBossToZeroHealth_ShouldPrintDeadThenOrIsHe()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(6, 4), 20);

        // Act.
        encounter.Attack(OutDirection.East);

        // Assert. 19c8 prints the first half inline and the question on the same line.
        encounter.Messages.ShouldContain("Mondain is dead!...or is he?");
    }

    [Fact]
    public void Attack_GivenARangeZeroWeapon_ShouldPlaySoundOne()
    {
        // Arrange.
        byte[] player = MondainSoundFixture.Player();
        MondainFixture.Word(player, 0x2a, 4);
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 7), 800, Loud(player));

        // Act.
        encounter.Attack(null);

        // Assert.
        encounter.TakeSounds().ShouldBe([1]);
    }

    [Fact]
    public void Attack_GivenACancelledDirection_ShouldPlayNothing()
    {
        // Arrange.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Attack(null);

        // Assert. 09c0 prints "nothing" without calling 0944.
        encounter.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void Attack_GivenAFiredWeapon_ShouldPlaySoundSevenBeforeTheTrace()
    {
        // Arrange. The boss is dormant and out of reach, so only the weapon is heard.
        var encounter = Loud(new(4, 4), new(7, 7));

        // Act.
        encounter.Attack(OutDirection.North);

        // Assert.
        encounter.TakeSounds().ShouldBe([7]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Attack_GivenTheGemAndTheCollapseInEitherOrder_ShouldGiveVictoryWithNoTransfer(bool gemFirst)
    {
        // Arrange.
        var exe = Fixture(
            new(13, 3),
            new(11, 3),
            20);
        Tile(exe, new(10, 3), 1);
        Tile(exe, new(11, 4), 1);
        var encounter = Start(exe, MondainFixture.Player(100, 800));

        // Act.
        var first = gemFirst ? encounter.Get() : encounter.Attack(OutDirection.West);
        var interimOutcome = encounter.Outcome;
        var second = gemFirst ? encounter.Attack(OutDirection.West) : encounter.Get();

        // Assert.
        first.ShouldBe(gemFirst ? MondainAction.GemDestroyed : MondainAction.Hit);
        second.ShouldBe(gemFirst ? MondainAction.Hit : MondainAction.GemDestroyed);
        interimOutcome.ShouldBeNull();
        encounter.Health.ShouldBe(25);
        encounter.Outcome.ShouldBeOfType<MondainOutcome.Victory>();
        encounter.Pass().ShouldBe(MondainAction.Ignored);
    }

    [Fact]
    public void Attack_GivenAnIntactGem_ShouldCollapseThenRegenerateAtDispatchBoundaries()
    {
        // Arrange.
        var encounter = Start(
            Fixture(
                new(13, 3),
                new(11, 3),
                41), // The bow hits for 51, leaving -10 as before.
            MondainFixture.Player(100, 800));

        // Act.
        var action = encounter.Attack(OutDirection.West);
        var collapsed = encounter.Form;
        int recovered = encounter.BossHealth;
        encounter.Pass();

        // Assert.
        action.ShouldBe(MondainAction.Hit);
        collapsed.ShouldBe(MondainForm.Collapsed);
        recovered.ShouldBe(15);
        encounter.Form.ShouldBe(MondainForm.Fleeing);
        encounter.Outcome.ShouldBeNull();
    }

    [Theory]
    [InlineData(0, 100, MondainAction.Missed)]
    [InlineData(1, 1, MondainAction.Hit)]
    [InlineData(2, 1, MondainAction.Hit)]
    public void Attack_GivenATraceAndRoll_ShouldUseTileTwoAndTheWeaponHitChance(
        int intermediate,
        int hitRoll,
        MondainAction expected)
    {
        // Arrange.
        var exe = Fixture(
            new(4, 4),
            new(7, 4),
            800);
        Tile(exe, new(5, 4), (byte)intermediate);
        byte[] player = MondainFixture.Player(100, 800);
        Word(player, 0x1a, 0);
        var encounter = Start(
            exe,
            player,
            (_, high) => high == 100 ? hitRoll : high);

        // Act.
        var action = encounter.Attack(OutDirection.East);

        // Assert.
        action.ShouldBe(expected);
        encounter.BossHealth.ShouldBe(expected == MondainAction.Hit ? 749 : 800);
    }

    [Fact]
    public void Attack_GivenACancelledDirection_ShouldStillActivateAdjacentEnemyDamage()
    {
        // Arrange.
        var encounter = Start(
            Fixture(
                new(7, 4),
                new(8, 4),
                800),
            MondainFixture.Player(100, 800));

        // Act.
        var action = encounter.Attack(null);

        // Assert.
        action.ShouldBe(MondainAction.Cancelled);
        encounter.IsActive.ShouldBeTrue();
        encounter.Health.ShouldBe(77);
        encounter.BossHealth.ShouldBe(800);
    }

    [Fact]
    public void Attack_GivenASpawnedHazard_ShouldBeRemovedOnTheSeventhPoll()
    {
        // Arrange.
        var rolls = new Queue<int>([150, 35, 1, 1, 2, 2, 255, 150, 150, 150, 150, 150, 150, 150]);
        var encounter = Start(
            Fixture(
                new(10, 5),
                new(18, 8),
                800),
            MondainFixture.Player(100, 800),
            (_, _) => rolls.Dequeue());
        var hazard = new MondainPosition(2, 4);

        // Act.
        encounter.Attack(null);
        byte spawned = encounter.TileAt(hazard);
        for (int poll = 0; poll < 6; poll++)
        {
            encounter.PollWithoutKey();
        }

        byte beforeExpiration = encounter.TileAt(hazard);
        encounter.PollWithoutKey();

        // Assert.
        spawned.ShouldBe((byte)14);
        beforeExpiration.ShouldBe((byte)14);
        encounter.TileAt(hazard).ShouldBe((byte)0);
        rolls.ShouldBeEmpty();
    }
}
