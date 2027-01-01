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
public sealed class CastTests
{
    [Fact]
    public void Cast_GivenTheBlinkSpell_ShouldPrintTheNameThenDone()
    {
        // Arrange. The spell roll is roll(1,249) < Intelligence + 160, so the lowest roll succeeds.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(7), roll: (low, _) => low);

        // Act.
        encounter.Cast();

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Blink", "Done."]);
    }

    [Fact]
    public void Cast_GivenAnUnstockedSpell_ShouldPrintUsedUp()
    {
        // Arrange.
        byte[] player = Caster(7);
        MondainFixture.Word(player, 0x80 + 7 * 2, 0);
        var encounter = Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.Cast();

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Blink", "You've used up that spell!"]);
    }

    [Fact]
    public void Cast_GivenAFailedRoll_ShouldPrintFailed()
    {
        // Arrange. Intelligence 0 needs a roll below 160; the maximum roll is 249.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(7));

        // Act.
        encounter.Cast();

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Blink", "Failed!"]);
    }

    [Fact]
    public void Cast_GivenTheKillSpell_ShouldPrintTheIncantationAndDoubleTheBossHealth()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 4), 800, Caster(10, 1), roll: (low, _) => low);

        // Act.
        encounter.Cast();

        // Assert.
        encounter.Messages.Take(4).ShouldBe(
            ["Cast Kill", "\"INTERFICIO-NUNC!\"", "The spell doth seem", "to make him stronger!"]);
        encounter.BossHealth.ShouldBe(1600);
    }

    [Fact]
    public void Cast_GivenTheCreateSpellWithoutADirection_ShouldPrintNothingAndNoFailure()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(8));

        // Act.
        var action = encounter.Cast(null);

        // Assert. 0b07 returns 1 here, so 0e56 prints no "Failed!".
        action.ShouldBe(MondainAction.Cancelled);
        encounter.Messages.ShouldBe(["Cast Create: nothing"]);
    }

    [Fact]
    public void Cast_GivenTheMissileSpellWithoutADirection_ShouldPrintNothingThenFailed()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(7, 7), 800, Caster(3));

        // Act.
        encounter.Cast(null);

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Magic Missile: nothing", "Failed!"]);
    }

    [Fact]
    public void Cast_GivenTheCreateSpellWithADirection_ShouldPrintTheDirectionThenDone()
    {
        // Arrange.
        var encounter = Begin(new(4, 4), new(8, 8), 800, Caster(8), roll: (low, _) => low);

        // Act.
        encounter.Cast(OutDirection.West);

        // Assert.
        encounter.Messages.Take(2).ShouldBe(["Cast Create: West", "Done."]);
    }

    [Fact]
    public void Cast_GivenAMissileHit_ShouldPlayFiveThenTwoThenTheBossCast()
    {
        // Arrange. The lowest rolls succeed, hit and let the standing boss cast a missing mind blaster.
        var encounter = MondainMessageFixture.Begin(
            new(4, 4),
            new(7, 4),
            800,
            Loud(MondainMessageFixture.Caster(3, 1)),
            roll: (low, _) => low,
            active: true);

        // Act.
        encounter.Cast(OutDirection.East);

        // Assert. 0831 plays 5, 0831 plays 2 on the hit, then 16e0 plays 5 after the spell name.
        encounter.TakeSounds().ShouldBe([5, 2, 5]);
    }

    [Fact]
    public void Cast_GivenTheMissileSpellWithoutADirection_ShouldPlaySixTwice()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(
            new(4, 4),
            new(7, 7),
            800,
            Loud(MondainMessageFixture.Caster(3)));

        // Act.
        encounter.Cast(null);

        // Assert. 0d32 plays 6, then 0e56 plays it again with "Failed!".
        encounter.TakeSounds().ShouldBe([6, 6]);
    }

    [Fact]
    public void Cast_GivenTheCreateSpellWithoutADirection_ShouldPlaySixOnce()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(
            new(4, 4),
            new(7, 7),
            800,
            Loud(MondainMessageFixture.Caster(8)));

        // Act.
        encounter.Cast(null);

        // Assert. 0b07 returns success, so 0e56 plays nothing more.
        encounter.TakeSounds().ShouldBe([6]);
    }

    [Theory]
    [InlineData(8, OutDirection.West)]
    [InlineData(9, OutDirection.West)]
    public void Cast_GivenABlockSpellSucceeds_ShouldPlayFive(
        int spell,
        OutDirection direction)
    {
        // Arrange. Destroy needs a block at the target, so the arena puts one there.
        var exe = MondainFixture.Fixture(new(4, 4), new(8, 8), 800);
        if (spell == 9)
        {
            MondainFixture.Tile(exe, new(3, 4), MondainArena.Block);
        }

        var encounter = MondainFixture.Start(
            exe,
            Loud(MondainMessageFixture.Caster(spell, 1)),
            (low, _) => low);

        // Act.
        encounter.Cast(direction);

        // Assert.
        encounter.TakeSounds().ShouldBe([5]);
    }

    [Fact]
    public void Cast_GivenTheBlinkAndKillSpells_ShouldPlayFive()
    {
        // Arrange.
        var blink = MondainMessageFixture.Begin(
            new(4, 4), new(7, 7), 800, Loud(MondainMessageFixture.Caster(7, 1)), roll: (low, _) => low);
        var kill = MondainMessageFixture.Begin(
            new(4, 4), new(7, 4), 800, Loud(MondainMessageFixture.Caster(10, 1)), roll: (low, _) => low);

        // Act.
        blink.Cast();
        kill.Cast();

        // Assert. Blink plays 5 before "Done."; Kill plays 5 after the incantation.
        blink.TakeSounds().ShouldBe([5]);
        kill.TakeSounds().Take(1).ShouldBe([5]);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(1)]
    public void Cast_GivenAFailedSpell_ShouldPlaySixOnce(int spell)
    {
        // Arrange. Blink needs a roll below 160 and the maximum roll is 249; spell 1 has no handler.
        var encounter = MondainMessageFixture.Begin(
            new(4, 4),
            new(7, 7),
            800,
            Loud(MondainMessageFixture.Caster(spell)));

        // Act.
        encounter.Cast();

        // Assert.
        encounter.TakeSounds().ShouldBe([6]);
    }

    [Fact]
    public void Cast_GivenAnUnstockedSpell_ShouldPlaySix()
    {
        // Arrange.
        byte[] player = Loud(MondainMessageFixture.Caster(7));
        MondainFixture.Word(player, 0x80 + 7 * 2, 0);
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 7), 800, player);

        // Act.
        encounter.Cast();

        // Assert.
        encounter.TakeSounds().ShouldBe([6]);
    }

    [Theory]
    [InlineData(0, -1, -1, MondainAction.SpellFailed)]
    [InlineData(1, 2, 1, MondainAction.SpellFailed)]
    [InlineData(3, 1, 0, MondainAction.SpellFailed)]
    [InlineData(10, 0, 0, MondainAction.Unstocked)]
    public void Cast_GivenAFailureOrCancellation_ShouldConsumeOnlyAStockedNonzeroSpell(
        int spell,
        int stock,
        int remaining,
        MondainAction expected)
    {
        // Arrange.
        byte[] player = MondainFixture.Player(100, 0);
        Word(player, 0x2c, spell);
        int offset = 0x80 + spell * 2;
        Word(player, offset, stock);
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 4),
                800),
            player);

        // Act.
        var action = encounter.Cast();
        var loss = encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();

        // Assert.
        action.ShouldBe(expected);
        ReadWord(loss.Outlook.Record, offset).ShouldBe((short)remaining);
    }

    [Fact]
    public void Cast_GivenReadiedSpells_ShouldTraceTheMissileAndStrengthenTheBossWithKill()
    {
        // Arrange.
        byte[] player = MondainFixture.Player(100, 800);
        Word(player, 0x12, 1);
        Word(player, 0x22, 30);
        Word(player, 0x86, 1);
        Word(player, 0x94, 1);
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 4),
                800),
            player);

        // Act.
        var selectedMissile = encounter.ReadySpell(3);
        var missile = encounter.Cast(OutDirection.East);
        int afterMissile = encounter.BossHealth;
        var selectedExhausted = encounter.ReadySpell(3);
        var selectedKill = encounter.ReadySpell(10);
        var kill = encounter.Cast();

        // Assert.
        selectedMissile.ShouldBe(MondainAction.Readied);
        missile.ShouldBe(MondainAction.Hit);
        afterMissile.ShouldBe(770);
        selectedExhausted.ShouldBe(MondainAction.Cancelled);
        selectedKill.ShouldBe(MondainAction.Readied);
        kill.ShouldBe(MondainAction.SpellSucceeded);
        encounter.BossHealth.ShouldBe(1540);
        encounter.IsActive.ShouldBeFalse();
    }

    [Theory]
    [InlineData(0, 100, MondainAction.SpellSucceeded)]
    [InlineData(100, 0, MondainAction.SpellFailed)]
    [InlineData(0, 41, MondainAction.SpellSucceeded)]
    [InlineData(0, 39, MondainAction.SpellFailed)]
    public void Cast_GivenTheSpellSuccessRoll_ShouldCompareWithIntelligencePlusA0(
        int wisdom,
        int intelligence,
        MondainAction expected)
    {
        // Arrange. 0618 compares roll(1..249) with the word at DS:207a (Intelligence) + 0xa0.
        byte[] player = MondainFixture.Player(100, 800);
        Word(player, 0x20, wisdom);
        Word(player, 0x22, intelligence);
        Word(player, 0x2c, 7);
        Word(player, 0x8e, 1);
        var calls = new List<(int Low, int High)>();
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 5),
                800),
            player,
            (low, high) =>
            {
                calls.Add((low, high));
                return high == 249 ? 200 : high == 255 ? 3 : high;
            });

        // Act.
        var action = encounter.Cast();

        // Assert.
        action.ShouldBe(expected);
        calls[0].ShouldBe((1, 200));
        calls[1].ShouldBe((1, 249));
    }

    [Fact]
    public void Cast_GivenAMissile_ShouldRollDamageOnIntelligenceInDosDrawOrder()
    {
        // Arrange. 0a7a rolls roll(2..[207a]); Wisdom must not matter.
        byte[] player = MondainFixture.Player(100, 800);
        Word(player, 0x12, 1);
        Word(player, 0x20, 5);
        Word(player, 0x22, 30);
        Word(player, 0x2c, 3);
        Word(player, 0x86, 1);
        var calls = new List<(int Low, int High)>();
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 4),
                800),
            player,
            (low, high) =>
            {
                calls.Add((low, high));
                return high;
            });

        // Act.
        var action = encounter.Cast(OutDirection.East);

        // Assert. 1477 animates the standing boss first, then spell check, damage, hit chance and the dormant roll of 186f.
        action.ShouldBe(MondainAction.Hit);
        encounter.BossHealth.ShouldBe(770);
        calls.ShouldBe([(1, 200), (1, 249), (2, 30), (1, 100), (1, 200)]);
    }

    [Fact]
    public void Cast_GivenTheArenaSpells_ShouldChangeOnlyTheTargetedBlocksAndRelocateThePlayer()
    {
        // Arrange.
        byte[] player = MondainFixture.Player(100, 800);
        Word(player, 0x12, 1);
        Word(player, 0x90, 1);
        Word(player, 0x92, 1);
        Word(player, 0x8e, 1);
        var encounter = Start(
            Fixture(
                new(4, 4),
                new(7, 5),
                800),
            player,
            static (_, high) => high == 255 ? 3 : high);

        // Act.
        encounter.ReadySpell(8);
        var created = encounter.Cast(OutDirection.East);
        byte block = encounter.TileAt(new(5, 4));
        encounter.ReadySpell(9);
        var destroyed = encounter.Cast(OutDirection.East);
        encounter.ReadySpell(7);
        var blinked = encounter.Cast();

        // Assert.
        created.ShouldBe(MondainAction.SpellSucceeded);
        block.ShouldBe((byte)5);
        destroyed.ShouldBe(MondainAction.SpellSucceeded);
        encounter.TileAt(new(5, 4)).ShouldBe((byte)0);
        blinked.ShouldBe(MondainAction.SpellSucceeded);
        encounter.Player.ShouldBe(new(3, 3));
        encounter.TileAt(new(4, 4)).ShouldBe((byte)0);
        encounter.TileAt(new(3, 3)).ShouldBe((byte)20);
    }
}
