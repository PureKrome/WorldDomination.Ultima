using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class DungeonCombatTests
{
    private const int Ranger = 0;

    [Fact]
    public void Generate_EpochContents_ContinuesItemStreamIntoThreeSpawns()
    {
        // Arrange.
        var random = new DungeonRandom(0);

        // Act.
        var grid = CreateRun(random).Grid;

        // Assert.
        (grid.MonsterAt((1, 5)), grid.HitsAt((1, 5))).ShouldBe((4, 16));
        (grid.MonsterAt((5, 9)), grid.HitsAt((5, 9))).ShouldBe((2, 14));
        (grid.MonsterAt((9, 9)), grid.HitsAt((9, 9))).ShouldBe((1, 13));
        grid.MonsterAt((1, 1)).ShouldBe(DungeonLevel.Empty);
    }

    [Fact]
    public void Act_ForwardScan_MovesTypeOnceAndKeepsCellHpAndItem()
    {
        // Arrange.
        var run = CreateRun(new DungeonRandom(0));
        var record = RecordWithStats();
        run.Forward();
        run.Grid[2, 1] = DungeonCell.Door;
        run.Grid.SetMonster((1, 4), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 5), DungeonLevel.Empty);
        run.Grid.SetMonster((2, 2), 0);
        run.Grid.SetHits((2, 2), 17);
        run.Grid.SetMonster((3, 1), 3);
        run.Grid.SetMonster((3, 3), 2);
        run.Grid.SetItem((2, 3), DungeonLevel.Coffin);
        run.Grid[2, 3] = DungeonCell.Door;

        // Act.
        run.Act(record, []);

        // Assert.
        // (2,2) attacks; the monsters scanning at x=3 then move through the doors.
        run.Grid.MonsterAt((2, 1)).ShouldBe(3);
        run.Grid.MonsterAt((2, 3)).ShouldBe(2);
        run.Grid.MonsterAt((3, 1)).ShouldBe(DungeonLevel.Empty);
        run.Grid.HitsAt((2, 2)).ShouldBe(17);
        run.Grid.HitsAt((2, 3)).ShouldBe(0);
        run.Grid.ItemAt((2, 3)).ShouldBe(DungeonLevel.Coffin);
    }

    [Fact]
    public void Act_EastwardStepAndVerticalChaser_RespectsMoveMarkerAndPriorStepResult()
    {
        // Arrange.
        var run = CreateRun(new DungeonRandom(0));
        var record = RecordWithStats();
        run.Turn((1, 0));
        run.Grid[2, 1] = DungeonCell.Open;
        run.Forward();
        run.Grid[2, 2] = DungeonCell.Open;
        run.Grid[2, 3] = DungeonCell.Open;
        run.Grid.SetMonster((1, 3), 0);
        run.Grid.SetHits((1, 3), 17);
        run.Grid.SetMonster((2, 4), 3);
        run.Grid.SetItem((2, 3), DungeonLevel.Coffin);

        // Act.
        run.Act(record, []);

        // Assert.
        run.Grid.MonsterAt((2, 3)).ShouldBe(0);
        run.Grid.MonsterAt((2, 2)).ShouldBe(DungeonLevel.Empty);
        run.Grid.MonsterAt((2, 4)).ShouldBe(3);
        run.Grid.HitsAt((1, 3)).ShouldBe(17);
        run.Grid.HitsAt((2, 3)).ShouldBe(0);
        run.Grid.ItemAt((2, 3)).ShouldBe(DungeonLevel.Coffin);
    }

    [Theory]
    [InlineData(2, 0, 145, 200, 0)]
    [InlineData(9, 1, 150, 200, 0)]
    [InlineData(16, 0, 150, 100, 0)]
    [InlineData(21, 0, 0, 200, 0)]
    public void Act_AdjacentMonster_AppliesDamageOrSpecial(
        int type,
        int armour,
        int health,
        int food,
        int readiedArmour)
    {
        // Arrange. 78 hits even with armour 1; 147 is not a mental attack.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        record.Inventory.SetReadied(OutItemKind.Armour, armour);
        record.Inventory.ChangeOwned(
            OutItemKind.Armour,
            1,
            1);
        record.Inventory.ChangeOwned(
            OutItemKind.Weapon,
            1,
            2);
        run.Grid.SetMonster((1, 2), type);
        random.Reseed(0);

        // Act.
        run.Act(record, []);

        // Assert.
        record.HitPoints.ShouldBe(health);
        record.Food.ShouldBe(food);
        record.Armour.ShouldBe(readiedArmour);
        record.Inventory.Owned(OutItemKind.Armour, 1).ShouldBe(type == 9 ? 0 : 1);
        record.Inventory.Owned(OutItemKind.Weapon, 1).ShouldBe(type == 2 ? 1 : 2);
        record.Intelligence.ShouldBe(30);
    }

    [Fact]
    public void Act_MindWhipperMentalHit_DrawsDamageButOnlyChangesIntelligence()
    {
        // Arrange. Seed 6968 gives hit 179, special 2, and still draws damage at 8879.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        run.Grid.SetMonster((1, 2), 21);
        random.Reseed(6968);

        // Act.
        run.Act(record, []);
        int draw = random.Next(0, 255);

        // Assert.
        record.Intelligence.ShouldBe(20);
        record.HitPoints.ShouldBe(150);
        draw.ShouldBe(230);
    }

    [Fact]
    public void Attack_Kill_NotifiesBeforeRewardsAndPaysBonusOnlyOnExit()
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        run.Grid.SetMonster((5, 9), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 14);
        (int Type, int Coins, int Experience)? notified = null;
        run.MonsterKilled += type => notified = (type, record.Coins, record.Experience);
        random.Reseed(0);

        // Act.
        var result = run.Attack(
            record,
            1,
            []);
        int beforeExit = record.HitPoints;
        var climbed = run.Climb();
        run.AwardExitBonus(record, []);

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        notified.ShouldBe((2, 0, 0));
        record.Coins.ShouldBe(13);
        record.Experience.ShouldBe(7);
        run.Grid.MonsterAt((1, 2)).ShouldBe(DungeonLevel.Empty);
        run.Grid.HitsAt((1, 2)).ShouldBe(0);
        run.Grid.MonsterAt((9, 2)).ShouldBe(2);
        run.Grid.HitsAt((9, 2)).ShouldBe(14);
        beforeExit.ShouldBe(150);
        climbed.ShouldBe(DungeonCommandResult.Exited);
        record.HitPoints.ShouldBe(164);
    }

    [Theory]
    [InlineData((int)DungeonCell.Open, 50, 30, DungeonCommandResult.Hit, 13, 219)]
    [InlineData((int)DungeonCell.Door, 50, 30, DungeonCommandResult.Missed, 40, 219)]
    [InlineData((int)DungeonCell.Open, -20, 30, DungeonCommandResult.Missed, 40, 219)]
    [InlineData((int)DungeonCell.Open, 50, 2, DungeonCommandResult.StalledRoll, 40, 146)]
    public void Attack_DamageBeforeHitRoll_PreservesWoundsAndTypedFailures(
        int current,
        int agility,
        int strength,
        DungeonCommandResult expected,
        int hits,
        int nextDraw)
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats(strength: strength, agility: agility);
        run.Grid[1, 1] = (DungeonCell)current;
        run.Grid[1, 2] = DungeonCell.Door;
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 40);
        random.Reseed(0);

        // Act.
        var result = run.Attack(
            record,
            1,
            []);
        int draw = random.Next(0, 255);

        // Assert.
        result.ShouldBe(expected);
        run.Grid.HitsAt((1, 2)).ShouldBe(hits);
        draw.ShouldBe(nextDraw);
        record.Experience.ShouldBe(0);
    }

    [Theory]
    [InlineData(0, DungeonCommandResult.Trapped, 149, 0, DungeonLevel.Chest)]
    [InlineData(3, DungeonCommandResult.Looted, 150, 9, 0)]
    public void Unlock_LowAgility_OnlyThiefBypassesTrap(
        int characterClass,
        DungeonCommandResult expected,
        int health,
        int coins,
        int item)
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats(agility: 20, characterClass: characterClass);
        run.Grid.SetItem(run.Position, DungeonLevel.Chest);
        random.Reseed(0);

        // Act.
        var result = run.Unlock(record, []);

        // Assert.
        result.ShouldBe(expected);
        record.HitPoints.ShouldBe(health);
        record.Coins.ShouldBe(coins);
        run.Grid.ItemAt(run.Position).ShouldBe(item);
    }

    [Fact]
    public void Attack_KillWithCoinsAtTheCap_LeavesThePrefixOpenWithTheCursorAtColumnOne()
    {
        // Arrange. 0953 calls bd65 after 0761, and bd65 ends with 9fd6(1,0x18).
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        record.Earn(9999, 0);
        run.Grid.SetMonster((5, 9), DungeonLevel.Empty);
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 14);
        random.Reseed(0);

        // Act.
        var result = run.Attack(record, 1, []);
        var open = run.TakeOpenRow();

        // Assert.
        result.ShouldBe(DungeonCommandResult.Killed);
        open.ShouldBe(new OutOpenRow(OutText.ThouDostFind, 0));
    }

    [Fact]
    public void Unlock_CoinsAtTheCap_PrintsNothingAfterThePrefixAndLeavesItOpen()
    {
        // Arrange. 1351 prints "Thou dost find: " (DS:01c7) before 0761; a gain capped to 0 prints nothing in 0761, so no
        // line is finished and the cursor stays after the prefix.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats(agility: 20, characterClass: 3);
        record.Earn(9999, 0);
        run.Grid.SetItem(run.Position, DungeonLevel.Chest);
        random.Reseed(0);
        var messages = new List<string>();

        // Act.
        var result = run.Unlock(record, messages);
        var open = run.TakeOpenRow();
        var taken = run.TakeOpenRow();

        // Assert.
        result.ShouldBe(DungeonCommandResult.Looted);
        record.Coins.ShouldBe(9999);
        messages.ShouldBeEmpty();
        open.ShouldBe(new OutOpenRow(OutText.ThouDostFind, OutText.ThouDostFind.Length));
        taken.ShouldBe(default);
    }

    [Theory]
    [InlineData((int)DungeonCell.Open, DungeonCommandResult.Ambushed, 0, DungeonLevel.Coffin, 0)]
    [InlineData((int)DungeonCell.Door, DungeonCommandResult.AmbushBlocked, 0, DungeonLevel.Coffin, DungeonLevel.Empty)]
    [InlineData((int)DungeonCell.Wall, DungeonCommandResult.Looted, 9, 0, DungeonLevel.Empty)]
    public void Open_CoffinBranch_RespectsBothTerrainChecks(
        int ahead,
        DungeonCommandResult expected,
        int coins,
        int item,
        int monster)
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var record = RecordWithStats();
        run.Grid.SetItem(run.Position, DungeonLevel.Coffin);
        run.Grid[1, 2] = (DungeonCell)ahead;
        random.Reseed(0);

        // Act.
        var result = run.Open(record, []);

        // Assert.
        result.ShouldBe(expected);
        record.Coins.ShouldBe(coins);
        run.Grid.ItemAt(run.Position).ShouldBe(item);
        run.Grid.MonsterAt((1, 2)).ShouldBe(monster);
    }

    [Theory]
    [InlineData(1, DungeonLevel.Coffin, DungeonCommandResult.Looted, 7)]
    [InlineData(2, DungeonLevel.Chest, DungeonCommandResult.Looted, 7)]
    [InlineData(1, DungeonLevel.Chest, DungeonCommandResult.SpellFailed, 0)]
    [InlineData(2, DungeonLevel.Coffin, DungeonCommandResult.SpellFailed, 0)]
    public void Cast_ContainerSpell_UsesChargeWithoutPhysicalAmbushOrTrap(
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
    public void Cast_Missile_UsesWeaponModifierAtFiveCells()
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
    public void Cast_PrayerOrKill_UsesSharedKillPathWithOnlyTheReadiedCharge(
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
    public void Cast_FieldLadderAndBlink_ChangesOnlyVerifiedTerrainAndPosition()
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
    public void NavigateDungeon_EntryIdleAndBlockedMove_ActorsRunOnEveryCompletedTurn()
    {
        // Arrange.
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? DungeonDataFixture.Player() : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);

        // Act.
        session.EnterDungeon();
        _ = DungeonDataFixture.MonsterAhead(session, Ranger, 10);
        session.Pass();
        for (int i = 0; i < 1499; i++)
        {
            session.PollWithoutKey();
        }

        uint beforeTimeout = session.Turns;
        bool timeout = session.PollWithoutKey();
        var result = session.NavigateDungeon(DungeonCommand.Forward);

        // Assert.
        beforeTimeout.ShouldBe(PlayerRecordFixture.Turns + 2);
        timeout.ShouldBeTrue();
        result.ShouldBe(DungeonCommandResult.Blocked);
        session.DungeonPosition.ShouldBe((1, 1));
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 4);
        session.Food.ShouldBe(PlayerRecordFixture.Food);
        session.TurnMessages[^1].ShouldBe("Ranger"); // 3ba5 names the visible monster after the monsters acted.
        session.TurnMessages.Count.ShouldBe(3);// "Attacked by", "Missed!" and the visible monster label.
    }

    [Fact]
    public void NavigateDungeon_EqualBoundDamage_DoesNotAdvanceActorsOrCompleteTurn()
    {
        // Arrange.
        byte[] record = DungeonDataFixture.Player();
        Word(record, 0x18, 2);
        var session = OutSession.Start(
            new OutHandoff(VideoAdapter.Ega, 2),
            (file, _) => file == "PLAYER2.U1" ? record : DungeonDataFixture.ReadAsset(file),
            DungeonDataFixture.Clock);
        session.EnterDungeon();
        _ = DungeonDataFixture.MonsterAhead(session, Ranger, 10);
        session.Pass();
        session.Pass();
        int hitPoints = session.HitPoints;

        // Act.
        var result = session.NavigateDungeon(DungeonCommand.Attack);

        // Assert.
        result.ShouldBe(DungeonCommandResult.StalledRoll);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 3);
        session.HitPoints.ShouldBe(hitPoints); // The ranger did not get a turn.
        session.TurnMessages.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(50, new[] { 7, 2 })]
    [InlineData(-20, new[] { 7 })]
    public void Attack_SwingAndHit_RequestsSoundsSevenAndTwoOnlyWhenTheHitLands(int agility, int[] expected)
    {
        // Arrange. 0c52 plays sound 7 first; 0953 plays its sound argument only after the hit roll succeeds.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats(agility: agility);
        run.Grid.SetMonster((1, 2), 2);
        run.Grid.SetHits((1, 2), 40);
        random.Reseed(0);

        // Act.
        run.Attack(
            record,
            1,
            []);

        // Assert.
        sounds.ShouldBe(expected);
    }

    [Fact]
    public void Attack_NothingInReach_StillRequestsSoundSeven()
    {
        // Arrange.
        var run = CreateRun(new DungeonRandom(0));
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        run.Grid.SetMonster((1, 2), DungeonLevel.Empty);

        // Act.
        var result = run.Attack(
            RecordWithStats(),
            1,
            []);

        // Assert.
        result.ShouldBe(DungeonCommandResult.NoTarget);
        sounds.ShouldBe([7]);
    }

    [Fact]
    public void Cast_MissileHitFailureAndField_RequestSpellHitFailureAndSuccessSounds()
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
    public void Cast_UsedUpSpell_RequestsSoundSix()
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
    public void Cast_KillSpell_PlaysSoundFiveOnceFromTheHit()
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

    [Fact]
    public void Open_NothingHereAndBlockedAmbush_OnlyTheFormerRequestsSoundOne()
    {
        // Arrange. A coffin whose ambush roll picks a door ahead spawns nothing (58f8) and prints nothing.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats();
        var none = run.Open(record, []);
        int[] noneSounds = [.. sounds];
        sounds.Clear();
        run.Grid.SetItem(run.Position, DungeonLevel.Coffin);
        run.Grid[1, 2] = DungeonCell.Door;
        random.Reseed(0);

        // Act.
        var blocked = run.Open(record, []);

        // Assert.
        none.ShouldBe(DungeonCommandResult.NothingToOpen);
        noneSounds.ShouldBe([1]);
        blocked.ShouldBe(DungeonCommandResult.AmbushBlocked);
        sounds.ShouldBeEmpty();
    }

    [Fact]
    public void Unlock_NoChestAndTrap_RequestSoundsOneAndTwo()
    {
        // Arrange.
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats(agility: 20);
        var none = run.Unlock(record, []);
        int[] noneSounds = [.. sounds];
        sounds.Clear();
        var messages = new List<string>();
        run.Grid.SetItem(run.Position, DungeonLevel.Chest);
        random.Reseed(0);

        // Act.
        var trapped = run.Unlock(record, messages);

        // Assert.
        none.ShouldBe(DungeonCommandResult.NothingToOpen);
        noneSounds.ShouldBe([1]);
        trapped.ShouldBe(DungeonCommandResult.Trapped);
        sounds.ShouldBe([2]);
        messages.ShouldBe([OutText.SetOffTrap]);
    }

    [Theory]
    [InlineData(2, 0, new[] { 3, 2 })]
    [InlineData(21, 6968, new[] { 3 })]
    public void Act_AdjacentMonster_RequestsSoundThreeThenTwoOnlyForPlainDamage(int type, ushort seed, int[] expected)
    {
        // Arrange. 873d: sound 3 after the name; sound 2 only when the hit applied damage (a mind whipper's mental attack does not).
        var random = new DungeonRandom(0);
        var run = CreateRun(random);
        var sounds = new List<int>();
        run.Sound = sounds.Add;
        var record = RecordWithStats();
        run.Grid.SetMonster((1, 2), type);
        random.Reseed(seed);

        // Act.
        run.Act(record, []);

        // Assert.
        sounds.ShouldBe(expected);
    }

    private static void OpenColumn(DungeonRun run)
    {
        for (int y = 2; y <= 6; y++)
        {
            run.Grid[1, y] = DungeonCell.Open;
        }
    }

    private static DungeonRun CreateRun(DungeonRandom random) => new(
        (0, 1),
        PlayerRecordFixture.Seed,
        DungeonDataFixture.Clock,
        random);

    private static OutRecord RecordWithStats(
        int strength = 30,
        int agility = 50,
        int characterClass = 0)
    {
        var bytes = PlayerRecordFixture.Create();
        Word(bytes, 0x12, characterClass);
        Word(bytes, 0x18, strength);
        Word(bytes, 0x1a, agility);
        Word(bytes, 0x22, 30);
        return new OutRecord(new PlayerRecord(bytes), "synthetic");
    }

    private static void ReadySpell(OutRecord record, int spell)
    {
        record.Inventory.SetReadied(OutItemKind.Spell, spell);
        record.Inventory.ChangeOwned(
            OutItemKind.Spell,
            spell,
            1);
    }

    private static void Word(
        byte[] bytes,
        int offset,
        int value) => BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(offset), (short)value);
}
