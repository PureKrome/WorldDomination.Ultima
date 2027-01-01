using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutCastFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutVerbatimFixture;
using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.TownNpcFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

/// <summary>
/// <para>OUT cmd_cast (19ff) outside dungeons: prayer (1769) and the outdoor Magic Missile and Kill (18fc).</para>
/// <para>
/// Decision U1-16: the command lines and message lines OUT prints are the DOS strings at their DS offsets, ported
/// into source. These tests prove each call site prints the right one. Synthetic data only.
/// </para>
/// <para>OUT 2a73 runs town NPCs (zone 1) with the castle code. Synthetic layouts and actors only.</para>
/// </summary>
public sealed class BeginCastTests
{
    [Fact]
    public void BeginCast_GivenAPrayerWithLowHitPoints_ShouldRaiseThemToFifteenAfterTheIncantation()
    {
        // Arrange.
        byte[] record = OutCastFixture.Player(0, owned: 0);
        OutCastFixture.Word(record, HitPoints, 5);
        var session = OutCastFixture.Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast();

        // Assert. 1769: incantation DS:2b56[0], DS:0332, sound 5, no charge used.
        result.ShouldBe(OutCastResult.Blessed);
        session.CastLine.ShouldBe(OutText.CastWord + "Prayer");
        session.TurnMessages.ShouldBe(["\"POTENTIS-LAUDIS!\"", OutText.ShazamSpaced]);
        session.HitPoints.ShouldBe(15);
        session.TakeSounds().ShouldBe([5]);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void BeginCast_GivenAPrayerWithLowFood_ShouldRaiseFoodToFifteen()
    {
        // Arrange.
        byte[] record = OutCastFixture.Player(0, owned: 0);
        OutCastFixture.Word(record, Food, 5);
        var session = OutCastFixture.Start(record);

        // Act.
        var result = session.BeginCast();

        // Assert. Food is checked only when hit points are at least 15. Ten turns pass before it can fall again.
        result.ShouldBe(OutCastResult.Blessed);
        session.Food.ShouldBeInRange(14, 15);
        session.TurnMessages.ShouldBe(["\"POTENTIS-LAUDIS!\"", OutText.ShazamSpaced]);
    }

    [Theory]
    [InlineData(PassSeed, 58, Monster, OutCastResult.Banished, new[] { 5 })]
    [InlineData(PassSeed, 59, Monster, OutCastResult.PrayerIgnored, new[] { 6 })] // Two squares away is out of reach.
    [InlineData(PassSeed, 60, 0x17, OutCastResult.Banished, new[] { 5 })] // Tile 0x17 reaches three squares.
    [InlineData(MissSeed, 58, Monster, OutCastResult.PrayerIgnored, new[] { 6 })] // The 25% roll failed.
    public void BeginCast_GivenAPrayerWithFullVitalsAndANearbyMonster_ShouldRemoveItOnlyAfterTheQuarterRoll(
        int seed,
        int monsterX,
        int tile,
        OutCastResult expected,
        int[] sounds)
    {
        // Arrange.
        byte[] record = OutCastFixture.Player(0, owned: 0);
        OutCastFixture.Word(record, OutCastFixture.Seed, seed);
        AddObject(record, 1, tile, monsterX, 22, 5);
        var session = OutCastFixture.Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast();

        // Assert. 1769 draws random(1, 100) < 25, then 8194 range-checks the objects in order.
        result.ShouldBe(expected);
        session.TurnMessages[0].ShouldBe("\"POTENTIS-LAUDIS!\"");
        session.TurnMessages[1].ShouldBe(expected == OutCastResult.Banished ? OutText.MonsterRemoved : OutText.PrayerIgnored);
        session.TakeSounds().Take(1).ShouldBe(sounds);
    }

    [Fact]
    public void BeginCast_GivenASpellWithoutCharges_ShouldBeUsedUpWithSoundSix()
    {
        // Arrange.
        var session = OutCastFixture.Start(OutCastFixture.Player(3, owned: 0));
        session.TakeSounds();

        // Act.
        var result = session.BeginCast();

        // Assert. 19ff: DS:0394 and sound 6.
        result.ShouldBe(OutCastResult.UsedUp);
        session.CastLine.ShouldBe(OutText.CastWord + "Magic Missile");
        session.TurnMessages.ShouldBe([OutText.UsedUp]);
        session.TakeSounds().ShouldBe([6]);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void BeginCast_GivenADungeonSpellOutdoors_ShouldSpendTheChargeAndFailWithSoundSix()
    {
        // Arrange.
        var session = OutCastFixture.Start(OutCastFixture.Player(5, owned: 2));
        session.TakeSounds();

        // Act.
        var result = session.BeginCast();

        // Assert. The charge goes before the outdoor check (19ff).
        result.ShouldBe(OutCastResult.DungeonSpellOnly);
        session.TurnMessages.ShouldBe([OutText.DungeonSpellOnly]);
        Owned(session, 5).ShouldBe(1);
        session.TakeSounds().ShouldBe([6]);
    }

    [Theory]
    [InlineData(3, OutText.MissileIncantation)]
    [InlineData(10, OutText.KillIncantation)]
    public void BeginCast_GivenAClericWithADirection_ShouldAlwaysSucceedAndKillAnAdjacentMonster(int spell, string incantation)
    {
        // Arrange. Class 1 skips the Wisdom roll (18fc tests [3a8a] == 1); the hit chance is 101.
        byte[] record = OutCastFixture.Player(spell, owned: 2);
        OutCastFixture.Word(record, OutCastFixture.Class, OutCastFixture.Cleric);
        OutCastFixture.Word(record, OutCastFixture.Wisdom, 0);
        OutCastFixture.Word(record, OutCastFixture.Intelligence, 30);
        AddObject(record, 1, Monster, 58, 22, 1);
        var session = OutCastFixture.Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. Sound 5 first, then 0cf3's swing sound 7 and the kill's sound 2.
        result.ShouldBe(OutCastResult.Killed);
        session.CastLine.ShouldEndWith(OutText.ColonSpace + "East");
        session.TurnMessages[0].ShouldBe(incantation);
        session.TakeSounds().Take(3).ShouldBe([5, 7, 2]);
        Owned(session, spell).ShouldBe(1);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void BeginCast_GivenAMonsterThreeSquaresAway_ShouldFlyWithoutATarget()
    {
        // Arrange.
        byte[] record = OutCastFixture.Player(10, owned: 1);
        OutCastFixture.Word(record, OutCastFixture.Class, OutCastFixture.Cleric);
        AddObject(record, 1, Monster, 61, 22, 5);
        var session = OutCastFixture.Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. The ray covers three squares (0cf3 range 3).
        result.ShouldBe(OutCastResult.NoTarget);
        session.TakeSounds().Take(2).ShouldBe([5, 7]);
    }

    [Fact]
    public void BeginCast_GivenANonClericRollingAboveWisdomPlusFifty_ShouldFailWithSoundSix()
    {
        // Arrange.
        byte[] record = OutCastFixture.Player(10, owned: 1);
        OutCastFixture.Word(record, OutCastFixture.Class, Wizard);
        OutCastFixture.Word(record, OutCastFixture.Wisdom, 0);
        OutCastFixture.Word(record, OutCastFixture.Seed, MissSeed);
        AddObject(record, 1, Monster, 58, 22, 5);
        var session = OutCastFixture.Start(record);
        session.TakeSounds();

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. 18fc: random(1, 100) < Wisdom + 50, else DS:032a and sound 6; the charge is gone.
        result.ShouldBe(OutCastResult.Failed);
        session.TurnMessages[0].ShouldBe(OutText.KillIncantation + OutText.SpellFailed);
        session.TakeSounds().Take(1).ShouldBe([6]);
        Owned(session, 10).ShouldBe(0);
    }

    [Fact]
    public void BeginCast_GivenAPrayerBanishingAMonster_ShouldFlashTileThirtyOneOverItWhileSoundFivePlays()
    {
        // Arrange. 1769: a5b4(0x31) over the monster, ac0a(DS:033b), play_sound(5), a5b4(map_tile_at), remove_object.
        byte[] record = OutCastFixture.Player(0, owned: 0);
        OutCastFixture.Word(record, OutCastFixture.Seed, PassSeed);
        AddObject(record, 1, Monster, 58, 22, 5);
        var session = OutCastFixture.Start(record);

        // Act.
        var result = session.BeginCast();
        bool animating = session.IsAnimating;
        var flash = Cell(session, 10, 4);
        string[] rows = [.. session.MessageRows];
        int ticks = 0;
        while (session.IsAnimating)
        {
            session.AdvanceDosTimerTick();
            ticks++;
        }

        // Assert.
        result.ShouldBe(OutCastResult.Banished);
        animating.ShouldBeTrue();
        flash.ShouldBe(Cell(OutCastFixture.Start(Flash()), 10, 4));
        rows.Skip(1).Take(2).ToArray().ShouldBe(["\"POTENTIS-LAUDIS!\"", OutText.MonsterRemoved]);
        ticks.ShouldBe(SoundTicks(5));
        Cell(session, 10, 4).ShouldBe(Cell(OutCastFixture.Start(OutCastFixture.Player(0, owned: 0)), 10, 4));
        OutCastFixture.Read(session.CaptureTransfer().Record.Bytes, OutCastFixture.ObjectCount).ShouldBe(0);
    }

    [Fact]
    public void BeginCast_GivenASpell_ShouldKeepTheIncantationOpenWhileSoundFivePlays()
    {
        // Arrange. 18fc prints the incantation with a043, plays sound 5, and only then ends the line with ac0a(DS:019b).
        byte[] record = OutCastFixture.Player(3, owned: 2);
        OutCastFixture.Word(record, OutCastFixture.Class, OutCastFixture.Cleric);
        OutCastFixture.Word(record, OutCastFixture.Intelligence, 30);
        AddObject(record, 1, Monster, 58, 22, 100);
        var session = OutCastFixture.Start(record);

        // Act.
        session.BeginCast(OutDirection.East);
        string[] casting = [.. session.MessageRows];
        for (int i = 0; i < SoundTicks(5); i++)
        {
            session.AdvanceDosTimerTick();
        }

        string[] flying = [.. session.MessageRows];

        // Assert.
        casting[3].ShouldBe(OutText.MissileIncantation);
        flying[2].ShouldBe(OutText.MissileIncantation);
        flying[3].ShouldBeEmpty();
    }

    [Theory]
    [InlineData(ShortMonster, "Hood")]
    [InlineData(LongMonster, "Pirate ship")]
    public void BeginCast_GivenAKillSpell_ShouldPrintKilledTheNameAndTheCoinBreakdown(int tile, string name)
    {
        // Arrange.
        var session = OutVerbatimFixture.Start(OutVerbatimFixture.Player(10, owned: 1, tile, hits: 1));

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. 0cf3: DS:01f7 and the name, then DS:018f after a short name or DS:018d on its own line.
        result.ShouldBe(OutCastResult.Killed);
        string[] messages = [.. session.TurnMessages];
        messages[1].ShouldStartWith(OutText.KilledThe + name + (name.Length < 7 ? "! " : "!"));
    }

    [Theory]
    [InlineData(ShortMonster, "Hood")]
    [InlineData(LongMonster, "Pirate ship")]
    public void BeginCast_GivenAMagicMissileThatWounds_ShouldPrintHitTheNameAndTheDamage(int tile, string name)
    {
        // Arrange. The monster has far more hit points than any missile does.
        var session = OutVerbatimFixture.Start(OutVerbatimFixture.Player(3, owned: 1, tile, hits: 5000));

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. 0cf3: DS:0203 and the name, DS:018f or DS:018d, and the damage two wide before DS:020c.
        result.ShouldBe(OutCastResult.Hit);
        string[] messages = [.. session.TurnMessages];
        if (name.Length < 7)
        {
            messages[1].ShouldStartWith(OutText.HitThe + name + "! ");
            messages[1].ShouldEndWith(OutText.DamageWord);
        }
        else
        {
            messages[1].ShouldBe(OutText.HitThe + name + "!");
            messages[2].ShouldEndWith(OutText.DamageWord);
        }
    }

    [Fact]
    public void BeginCast_GivenAKillSpellAtNothing_ShouldPrintMiss()
    {
        // Arrange.
        var session = OutVerbatimFixture.Start(OutVerbatimFixture.Player(10, owned: 1, ShortMonster, hits: 1, objects: 0));

        // Act.
        var result = session.BeginCast(OutDirection.East);

        // Assert. 0cf3: DS:01f1 when the ray reaches no monster.
        result.ShouldBe(OutCastResult.NoTarget);
        session.TurnMessages.Last().ShouldBe(OutText.Miss);
    }

    [Fact]
    public void BeginCast_GivenBeingInATown_ShouldHaveNoEffectWithSoundSixAndSpendTheTurn()
    {
        // Arrange.
        var session = TownNpcFixture.Start();
        Enter(session);
        session.TakeSounds();
        uint before = session.Turns;

        // Act.
        var result = session.BeginCast();

        // Assert. 19ff zones 1 and 2: DS:0385 + DS:034c ("Cast -- Hmmmm... no effect!") and sound 6.
        result.ShouldBe(OutCastResult.NoEffect);
        session.CastLine.ShouldBe(OutText.CastDash + OutText.PrayerIgnored);
        session.TakeSounds().Take(1).ShouldBe([6]);
        session.Turns.ShouldBe(before + 1);
    }
}
