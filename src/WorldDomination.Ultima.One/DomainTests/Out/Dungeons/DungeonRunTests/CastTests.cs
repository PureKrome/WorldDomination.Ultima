using static WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests.DungeonCombatFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonRunTests;

public sealed class CastTests
{
    [Theory]
    [InlineData(1, DungeonLevel.Coffin, DungeonCommandResult.Looted, 7)]
    [InlineData(2, DungeonLevel.Chest, DungeonCommandResult.Looted, 7)]
    [InlineData(1, DungeonLevel.Chest, DungeonCommandResult.SpellFailed, 0)]
    [InlineData(2, DungeonLevel.Coffin, DungeonCommandResult.SpellFailed, 0)]
    public void Cast_GivenAContainerSpell_ShouldUseAChargeWithoutAPhysicalAmbushOrTrap(
        int spell,
        int item,
        DungeonCommandResult expected,
        int coins)
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        ReadySpell(record, spell);
        run.Grid.SetItem(run.Position, item);
        random.Reseed(0);

        // Act.
        var result = run.Cast(record, []);
        var empty = run.Cast(record, []);

        // Assert.
        result.ShouldBe(expected);
        empty.ShouldBe(DungeonCommandResult.NoSpell);
        record.HitPoints.ShouldBe(150);
        record.Coins.ShouldBe(coins);
        record.Inventory.Owned(OutItemKind.Spell, spell).ShouldBe(0);
        record.Inventory.Readied(OutItemKind.Spell).ShouldBe(spell);
        run.Grid.ItemAt(run.Position).ShouldBe(coins == 0 ? item : 0);
    }

    [Fact]
    public void Cast_GivenAMissile_ShouldUseTheWeaponModifierAtFiveCells()
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        ReadySpell(record, 3);
        record.Inventory.SetReadied(OutItemKind.Weapon, 8);
        OpenColumn(run); // The DOS block table leaves a force field at (1,4) on this floor.
        run.Grid.SetMonster((1, 5), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 6), 4);
        run.Grid.SetHits((1, 6), 40);
        random.Reseed(0);

        // Act.
        var result = run.Cast(record, []);
        int draw = random.Next(0, 255);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Hit);
        // random(1,30) = 6, multiplied by 3/2.
        run.Grid.HitsAt((1, 6)).ShouldBe(31);
        draw.ShouldBe(219);
    }

    [Theory]
    [InlineData(0, 13, -1)]
    [InlineData(10, 5, 0)]
    public void Cast_GivenAPrayerOrKillSpell_ShouldUseTheSharedKillPathWithOnlyTheReadiedCharge(
        int spell,
        int coins,
        int remaining)
    {
        // Arrange. With seed zero Prayer rolls 10, then Kill draws hit chance.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        if (spell != 0)
        {
            ReadySpell(record, spell);
        }

        run.Grid.SetMonster((5, 9), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 300);
        random.Reseed(0);

        // Act.
        var result = run.Cast(record, []);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        record.Coins.ShouldBe(coins);
        record.Inventory.Owned(OutItemKind.Spell, spell).ShouldBe(remaining);
        run.Grid.MonsterAt((1, 2)).ShouldBe(DungeonLevel.Empty);
    }

    [Fact]
    public void Cast_GivenAFieldLadderAndBlink_ShouldChangeOnlyVerifiedTerrainAndPosition()
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        ReadySpell(record, 8);

        // Act.
        var created = run.Cast(record, []);
        bool blocked = !run.Forward();
        ReadySpell(record, 9);
        var destroyed = run.Cast(record, []);
        bool moved = run.Forward();
        ReadySpell(record, 5);
        var ladder = run.Cast(record, []);
        var terrain = run.Grid.TerrainAt(run.Position);
        ReadySpell(record, 7);
        random.Reseed(0);
        var blink = run.Cast(record, []);

        // Assert.
        created.ShouldBe(DungeonCommandResult.FieldCreated);
        blocked.ShouldBeTrue();
        destroyed.ShouldBe(DungeonCommandResult.FieldDestroyed);
        moved.ShouldBeTrue();
        ladder.ShouldBe(DungeonCommandResult.LadderCreated);
        terrain.ShouldBe(DungeonCell.LadderDown);
        blink.ShouldBe(DungeonCommandResult.Teleported);
        run.Position.ShouldBe((2, 3));
        run.Facing.ShouldBe(OutDirection.South);
    }

    [Fact]
    public void Cast_GivenAMissileHitFailureAndField_ShouldRequestTheSpellHitFailureAndSuccessSounds()
    {
        // Arrange. 13a8 plays 5 for effects, 6 for failures; the attack spells play 5 from 0953 on a hit instead.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats();
        ReadySpell(record, 3);
        OpenColumn(run); // The DOS block table leaves a force field at (1,4) on this floor.
        run.Grid.SetMonster((5, 9), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 6), 4);
        run.Grid.SetHits((1, 6), 400);
        random.Reseed(0);

        // Act.
        var missile = run.Cast(record, []);
        int[] missileSounds = [.. sounds];
        sounds.Clear();
        ReadySpell(record, 9);
        var failure = run.Cast(record, []);
        int[] failureSounds = [.. sounds];
        sounds.Clear();
        ReadySpell(record, 8);
        var field = run.Cast(record, []);

        // Assert.
        missile.ShouldBe(DungeonCommandResult.Hit);
        missileSounds.ShouldBe([5]);
        failure.ShouldBe(DungeonCommandResult.SpellFailed);
        failureSounds.ShouldBe([6]);
        field.ShouldBe(DungeonCommandResult.FieldCreated);
        sounds.ShouldBe([5]);
    }

    [Fact]
    public void Cast_GivenAUsedUpSpell_ShouldRequestSoundSix()
    {
        // Arrange. cmd_cast (19ff): "You've used up that spell!" and sound 6.
        var run = CreateRun(new DungeonRandom(0));
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats();
        record.Inventory.SetReadied(OutItemKind.Spell, 8);

        // Act.
        var result = run.Cast(record, []);

        // Assert.
        result.ShouldBe(DungeonCommandResult.NoSpell);
        sounds.ShouldBe([6]);
    }

    [Fact]
    public void Cast_GivenAKillSpell_ShouldPlaySoundFiveOnceFromTheHit()
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats();
        ReadySpell(record, 10);
        run.Grid.SetMonster((5, 9), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 300);
        random.Reseed(0);

        // Act.
        var result = run.Cast(record, []);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        sounds.ShouldBe([5]);
    }
}
