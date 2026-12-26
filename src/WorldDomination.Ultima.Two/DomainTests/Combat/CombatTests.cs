using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Combat;

public sealed class CombatTests
{
    private const int X = 0;
    private const int Y = 1;
    private const int Health = 2;
    private const int Tile = 3;
    private const int Under = 4;
    private const int Mode = 5;

    private static OverworldState StartWorld(WorldFixture fixture)
    {
        fixture.AddMapSet(2, 0);
        fixture.Player[0x1c] = 0x00;
        fixture.Player[PlayerOffsets.HitPoints] = 0x04;
        return fixture.Start();
    }

    private static OverworldState StartTown(WorldFixture fixture)
    {
        fixture.AddMapSet(2, 0);
        fixture.AddMapSet(2, 2);
        var state = fixture.Start();
        state.MapNumber = 2;
        state.X = 20;
        state.Y = 20;
        return state;
    }

    private static void Place(OverworldState state, int slot, byte x, byte y, byte tile, byte health, byte mode = 0)
    {
        state.Monsters[X, slot] = x;
        state.Monsters[Y, slot] = y;
        state.Monsters[Tile, slot] = tile;
        state.Monsters[Health, slot] = health;
        state.Monsters[Under, slot] = state.Map.TileAt(x, y);
        state.Monsters[Mode, slot] = mode;
        state.Map.SetTile(x, y, tile);
    }

    [Fact]
    public void MonsterTurn_FarMonster_StepsTowardThePlayerAndKeepsTheTileItLeft()
    {
        // Arrange: spawn is skipped by an out of range x.
        var state = StartWorld(new WorldFixture());
        Place(state, 5, 25, 20, 0x30, 0x40);

        // Act.
        var result = MonsterTurn.Run(state, new FixedRandom(0xff));

        // Assert.
        state.Monsters[X, 5].ShouldBe((byte)24);
        state.Map.TileAt(24, 20).ShouldBe((byte)0x30);
        state.Map.TileAt(25, 20).ShouldBe((byte)0x08);
        result.Attacks.ShouldBe(0);
        result.Died.ShouldBeFalse();
    }

    [Fact]
    public void MonsterTurn_AdjacentMonsterHits_TakesHitPointsAsBcd()
    {
        // Arrange: gate draw 0xff (no special), hit roll 0, spawn x 0xff, damage roll 0xff.
        var state = StartWorld(new WorldFixture());
        Place(state, 5, 21, 20, 0x30, 0x40);

        // Act.
        var result = MonsterTurn.Run(state, new FixedRandom(0xff, 0x00, 0xff, 0xff));

        // Assert: 0x40 >> 2 + 0 + 1 = 0x11, rolled (0xff and 0x11 and 0x77) + 1 = 0x12; 0400 - 12 = 0388.
        result.Attacks.ShouldBe(1);
        result.Hits.ShouldBe(1);
        result.Damage.ShouldBe((byte)0x12);
        state.PlayerBytes[PlayerOffsets.HitPoints].ShouldBe((byte)0x03);
        state.PlayerBytes[PlayerOffsets.HitPoints + 1].ShouldBe((byte)0x88);
        state.Monsters[X, 5].ShouldBe((byte)21);
    }

    [Fact]
    public void MonsterTurn_ArmourBeatsTheRoll_MissesWithoutDamage()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x2c] = 3;
        Place(state, 5, 21, 20, 0x30, 0x40);

        var result = MonsterTurn.Run(state, new FixedRandom(0xff, 0x02, 0xff));

        result.Attacks.ShouldBe(1);
        result.Hits.ShouldBe(0);
        state.PlayerBytes[PlayerOffsets.HitPoints].ShouldBe((byte)0x04);
    }

    [Fact]
    public void MonsterTurn_DamageBeyondHitPoints_KillsThePlayer()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[PlayerOffsets.HitPoints] = 0;
        state.PlayerBytes[PlayerOffsets.HitPoints + 1] = 0x05;
        Place(state, 5, 21, 20, 0x30, 0x40);

        var result = MonsterTurn.Run(state, new FixedRandom(0xff, 0x00, 0xff, 0xff));

        result.Died.ShouldBeTrue();
        state.PlayerBytes[PlayerOffsets.HitPoints + 1].ShouldBe((byte)0);
    }

    [Fact]
    public void MonsterTurn_FreeSlot_SpawnsOneMonsterOnItsTerrain()
    {
        var state = StartWorld(new WorldFixture());

        var result = MonsterTurn.Run(state, new FixedRandom(5, 7));

        state.Monsters[Tile, 31].ShouldBe((byte)0x30);
        state.Monsters[Health, 31].ShouldBe((byte)0x10);
        state.Map.TileAt(5, 7).ShouldBe((byte)0x30);
        state.PlayerBytes[0x2a].ShouldBe((byte)1);
        result.Events.ShouldContain(new CombatEvent(CombatEventKind.Spawned, 31, 0x30));
    }

    [Fact]
    public void MonsterTurn_SpawnOnTheWrongTerrain_GivesTheCounterBack()
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0, fill: 0x20);
        var state = fixture.Start();

        MonsterTurn.Run(state, new FixedRandom(5, 7));

        state.Monsters[Tile, 31].ShouldBe((byte)0);
        state.PlayerBytes[0x2a].ShouldBe((byte)0);
    }

    [Fact]
    public void MonsterTurn_SpecialMonsterInRange_SetsTheMovementTimer()
    {
        // Arrange: gate 0, no boots so the timer draw 0x0b, then the spawn is skipped.
        var state = StartWorld(new WorldFixture());
        Place(state, 5, 22, 20, 0x34, 0x40);

        MonsterTurn.Run(state, new FixedRandom(0x00, 0x0b, 0xff));

        state.MovementBlockTimer.ShouldBe((byte)0x0b);
    }

    [Fact]
    public void MonsterTurn_ProtectiveItem_TurnsTheSpecialAside()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0xa0 + 3] = 1;
        Place(state, 5, 22, 20, 0x34, 0x40);

        var result = MonsterTurn.Run(state, new FixedRandom(0x00, 0x80, 0xff));

        state.MovementBlockTimer.ShouldBe((byte)0);
        result.Events.ShouldContain(new CombatEvent(CombatEventKind.SpecialResisted, 5, 0x34));
    }

    [Fact]
    public void MonsterTurn_BigSpecialMonster_AddsTwoAttacksTwoHitsAndTheFortyDamage()
    {
        // Arrange: gate 0, spawn skipped (0xff), damage roll 0xff.
        var state = StartWorld(new WorldFixture());
        Place(state, 5, 22, 20, 0xf8, 0xe0);

        var result = MonsterTurn.Run(state, new FixedRandom(0x00, 0xff, 0xff));

        // Assert: [22] = 0x40, rolled (0xff and 0x40 and 0x77) + 1 = 0x41; 0400 - 41 = 0359.
        result.Attacks.ShouldBe(2);
        result.Hits.ShouldBe(2);
        result.Damage.ShouldBe((byte)0x41);
        state.PlayerBytes[PlayerOffsets.HitPoints].ShouldBe((byte)0x03);
        state.PlayerBytes[PlayerOffsets.HitPoints + 1].ShouldBe((byte)0x59);
        result.Events.ShouldContain(new CombatEvent(CombatEventKind.SpecialAttack, 5, 0xf8));
    }

    [Fact]
    public void MonsterTurn_ThievingMonster_TakesOneOfARandomItemItHas()
    {
        // Arrange: gate skip, steal chance 0, item 5, then a missing hit roll (bit 7), spawn skip.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0xa0 + 5] = 0x03;
        Place(state, 5, 21, 20, 0xfc, 0x40);

        var result = MonsterTurn.Run(state, new FixedRandom(0xff, 0x00, 0x05, 0xff, 0xff));

        state.PlayerBytes[0xa0 + 5].ShouldBe((byte)0x02);
        result.Events.ShouldContain(new CombatEvent(CombatEventKind.ItemStolen, 5, 0xfc, 5));
    }

    [Fact]
    public void MonsterTurn_ThievingMonsterAndAnEmptyItem_StealsNothing()
    {
        var state = StartWorld(new WorldFixture());
        Place(state, 5, 21, 20, 0xfc, 0x40);

        var result = MonsterTurn.Run(state, new FixedRandom(0xff, 0x00, 0x05, 0xff, 0xff));

        result.Events.ShouldNotContain(e => e.Kind == CombatEventKind.ItemStolen);
    }

    [Fact]
    public void MonsterTurn_OnTheHorseWithTheToggleSet_SlowMonstersSkipAndFastOnesAct()
    {
        // Arrange: a land monster (0x30) and a water monster (0x2c) two cells away, the water one with water in front of it.
        var state = StartWorld(new WorldFixture());
        state.AvatarTile = 0x22;
        state.StepToggle = 0xff;
        state.Map.SetTile(24, 20, 0x00);
        Place(state, 5, 26, 20, 0x30, 0x40);
        Place(state, 6, 25, 21, 0x2c, 0x40);

        MonsterTurn.Run(state, new FixedRandom(0xff));

        state.Monsters[X, 5].ShouldBe((byte)26);
        state.Monsters[X, 6].ShouldBe((byte)24);
    }

    [Fact]
    public void MonsterTurn_StoppedTime_KeepsMonstersStill()
    {
        var state = StartWorld(new WorldFixture());
        state.NegateTimeTimer = 3;
        Place(state, 5, 25, 20, 0x30, 0x40);

        MonsterTurn.Run(state, new FixedRandom(0xff));

        state.Monsters[X, 5].ShouldBe((byte)25);
    }

    [Fact]
    public void MonsterTurn_MinaxInReach_CostsAHundredHitPointsInATown()
    {
        var state = StartTown(new WorldFixture());
        state.PlayerBytes[PlayerOffsets.HitPoints] = 0x05;
        Place(state, 3, 22, 20, 0x40, 0xff);

        var result = MonsterTurn.Run(state, new FixedRandom());

        state.PlayerBytes[PlayerOffsets.HitPoints].ShouldBe((byte)0x04);
        result.Events.ShouldContain(new CombatEvent(CombatEventKind.MinaxStrike, 3, 0x40));
    }

    [Theory]
    [InlineData(0x05, true)]
    [InlineData(0x00, false)]
    public void MonsterTurn_MinaxStrikeThatKills_DoesNotReachTheTail(byte hitPointsHigh, bool reached)
    {
        // Arrange.
        var state = StartTown(new WorldFixture());
        state.PlayerBytes[PlayerOffsets.HitPoints] = hitPointsHigh;
        Place(state, 3, 22, 20, 0x40, 0xff);

        // Act.
        var result = MonsterTurn.Run(state, new FixedRandom());

        // Assert: the attacks are sounded and flashed in the tail (0baf).
        result.ReachedTail.ShouldBe(reached);
    }

    [Fact]
    public void MonsterTurn_SubMapDamage_AlsoTakesTheMapNumberFromTheHighByte()
    {
        var state = StartTown(new WorldFixture());
        state.PlayerBytes[PlayerOffsets.HitPoints] = 0x05;
        Place(state, 5, 21, 20, 0x30, 0x40, mode: 1);

        MonsterTurn.Run(state, new FixedRandom(0xff, 0x00, 0xff));

        // 0500 - 12 = 0488, then 04 - 02 (the map number).
        state.PlayerBytes[PlayerOffsets.HitPoints].ShouldBe((byte)0x02);
        state.PlayerBytes[PlayerOffsets.HitPoints + 1].ShouldBe((byte)0x88);
    }

    [Fact]
    public void MonsterTurn_WanderingTownsperson_MovesAlongItsStoredStep()
    {
        var state = StartTown(new WorldFixture());
        state.Map.SetTile(10, 10, 0x70);
        state.Map.SetTile(11, 10, 0x70);
        Place(state, 4, 10, 10, 0x50, 0x20, mode: 3);
        state.Monsters[6, 4] = 1;

        MonsterTurn.Run(state, new FixedRandom(0xff));

        state.Monsters[X, 4].ShouldBe((byte)11);
    }

    [Fact]
    public void Attack_NobodyThere_Misses()
    {
        var state = StartWorld(new WorldFixture());

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom());

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
    }

    [Fact]
    public void Attack_AgilityTooLow_Misses()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x10;
        Place(state, 5, 21, 20, 0x30, 0x40);

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0xff));

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
        state.Monsters[Health, 5].ShouldBe((byte)0x40);
    }

    [Fact]
    public void Attack_Hit_SubtractsWeaponAndStrengthOverFour()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x2b] = 2;
        Place(state, 5, 21, 20, 0x30, 0x40);

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        // (2 * 8 + 0x10) / 4 = 8.
        state.Monsters[Health, 5].ShouldBe((byte)0x38);
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.MonsterHit, 5, 0x30)]);
    }

    [Fact]
    public void Attack_MonsterInSlotZero_IsNeverFoundAndEveryAttackMisses()
    {
        // Arrange: bugs row 27, the slot search stops at slot 1; agility 0x50 and a random 0 would hit anything it found.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        Place(state, 0, 21, 20, 0x3c, 0x40);

        // Act.
        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        // Assert.
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
        state.Monsters[Health, 0].ShouldBe((byte)0x40);
    }

    [Fact]
    public void Attack_MonsterInSlotZeroWithTheFix_TakesTheHit()
    {
        // Arrange.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x2b] = 2;
        Place(state, 0, 21, 20, 0x3c, 0x40);

        // Act.
        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0), new OriginalBugs { FixAttackSlotZero = true });

        // Assert: (2 * 8 + 0x10) / 4 = 8.
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.MonsterHit, 0, 0x3c)]);
        state.Monsters[Health, 0].ShouldBe((byte)0x38);
    }

    [Fact]
    public void Attack_MonsterInSlotZeroWithTheFix_CanBeKilled()
    {
        // Arrange.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        Place(state, 0, 21, 20, 0x3c, 0x03);

        // Act.
        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0, 0, 0), new OriginalBugs { FixAttackSlotZero = true });

        // Assert.
        state.Monsters[Tile, 0].ShouldBe((byte)0);
    }

    [Fact]
    public void Attack_NobodyThereWithTheFix_StillMisses()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        Place(state, 0, 30, 30, 0x3c, 0x40);

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0), new OriginalBugs { FixAttackSlotZero = true });

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.PlayerMissed)]);
    }

    [Fact]
    public void Attack_WeaponByteWithTheThirdDoublingCarry_AddsOneBeforeTheShift()
    {
        // Arrange: weapon 0x20 doubles to 0x80 on the second add and carries out of the third (2bfb-2c04), then ADC adds the carry.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x13;
        state.PlayerBytes[0x2b] = 0x20;
        Place(state, 5, 21, 20, 0x30, 0x40);

        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        // (0x00 + 0x13 + 1) >> 2 = 5.
        state.Monsters[Health, 5].ShouldBe((byte)0x3b);
    }

    [Fact]
    public void Attack_HealthEqualToDamage_LeavesTheMonsterAliveAtZero()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        Place(state, 5, 21, 20, 0x30, 0x04);

        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        state.Monsters[Tile, 5].ShouldBe((byte)0x30);
        state.Monsters[Health, 5].ShouldBe((byte)0);
    }

    [Fact]
    public void Attack_Kill_ClearsTheSlotAndPaysGoldAndExperience()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x22] = 0x04;
        Place(state, 5, 21, 20, 0x30, 0x03);

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom(0, 0, 0));

        state.Monsters[Tile, 5].ShouldBe((byte)0);
        state.Map.TileAt(21, 20).ShouldBe((byte)0x08);
        state.PlayerBytes[0x23].ShouldBe((byte)0x01);
        state.PlayerBytes[0x21].ShouldBe((byte)0x01);
        step.Events.ShouldBe([new CombatEvent(CombatEventKind.MonsterKilled, 5, 0x30, 1, 1)]);
    }

    // Bugs row 18: ADC; DAA drops the carry out of the pair, so a full counter wraps (faithful, no switch).
    [Fact]
    public void Attack_KillWithFullCounters_WrapsKeysGoldAndExperience()
    {
        // Arrange: keys 99, gold 9999 and experience 9999.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x2f] = 0x99;
        state.PlayerBytes.AsSpan(0x20, 4).Fill(0x99);
        Place(state, 5, 21, 20, 0x60, 0x03);

        // Act: a kill that pays 1 gold and 1 experience.
        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0, 0, 0));

        // Assert: the key monster adds two keys.
        state.PlayerBytes[0x2f].ShouldBe((byte)0x01);
        state.PlayerBytes.AsSpan(0x20, 4).ToArray().ShouldBe([0x00, 0x00, 0x00, 0x00]);
    }

    [Theory]
    [InlineData(0xfc, 0x30)] // Tool.
    [InlineData(0xfc, 0xa3)] // Item.
    [InlineData(0xf0, 0xa5)] // Helm.
    [InlineData(0xf0, 0x2e)] // Torches.
    [InlineData(0xf8, 0xa2)] // Wand or staff.
    public void Attack_KillWithAFullCounter_WrapsItToZero(int tile, int offset)
    {
        // Arrange.
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[offset] = 0x99;
        Place(state, 5, 21, 20, (byte)tile, 0x03);

        // The draws after the hit: the thief's tool roll succeeds and it finds item 3; the torch monster's helm roll succeeds and it pays one torch;
        // the magic monster drops item 2.
        byte[] randoms = tile switch
        {
            0xfc => [0x00, 0x00, 0x03, 0x00, 0x00],
            0xf0 => [0x00, 0x00, 0x00, 0x00, 0x00],
            _ => [0x00, 0x01, 0x00, 0x00]
        };

        // Act.
        PlayerAttack.Attack(state, Direction.East, new FixedRandom(randoms));

        // Assert.
        state.PlayerBytes[offset].ShouldBe((byte)0x00);
    }

    private static OverworldState KillOne(byte tile, params byte[] randoms)
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        Place(state, 5, 21, 20, tile, 0x03);
        PlayerAttack.Attack(state, Direction.East, new FixedRandom([0, .. randoms]));
        return state;
    }

    [Fact]
    public void Attack_KillingTheKeyMonster_AddsTwoKeys()
    {
        var state = KillOne(0x60, 0, 0);

        state.PlayerBytes[0x2f].ShouldBe((byte)0x02);
    }

    [Fact]
    public void Attack_KillingTheThiefMonster_MayDropAToolAndAnItem()
    {
        // Draws after the hit roll: tool chance 0 (below 0x40), item 3, gold 0, experience 0.
        var state = KillOne(0xfc, 0x00, 0x03, 0, 0);

        state.PlayerBytes[0x30].ShouldBe((byte)0x01);
        state.PlayerBytes[0xa0 + 3].ShouldBe((byte)0x01);
    }

    [Fact]
    public void Attack_KillingTheThiefMonsterWithItemRollZero_DropsNoItem()
    {
        var state = KillOne(0xfc, 0xff, 0x00, 0, 0);

        state.PlayerBytes[0x30].ShouldBe((byte)0);
        state.PlayerBytes[0xa0].ShouldBe((byte)0);
    }

    [Fact]
    public void Attack_KillingTheTorchMonster_AddsTorchesAndMayDropAnItem()
    {
        // Draws: item chance 0, torch roll 2 (+3), gold, experience.
        var fixture = new WorldFixture();
        var state = StartWorld(fixture);
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.PlayerBytes[0x2e] = 0x08;
        Place(state, 5, 21, 20, 0xf0, 0x03);

        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0, 0x00, 0x02, 0, 0));

        state.PlayerBytes[0xa0 + 5].ShouldBe((byte)0x01);
        state.PlayerBytes[0x2e].ShouldBe((byte)0x11);
    }

    [Theory]
    [InlineData(0x00, 1)]
    [InlineData(0x01, 2)]
    public void Attack_KillingTheMagicMonster_AddsOneWandOrStaff(int roll, int item)
    {
        var state = KillOne(0xf8, (byte)roll, 0, 0);

        state.PlayerBytes[0xa0 + item].ShouldBe((byte)0x01);
    }

    [Fact]
    public void Attack_Paralysed_IsRefused()
    {
        var state = StartWorld(new WorldFixture());
        state.AttackBlockTimer = 2;

        var step = PlayerAttack.Attack(state, Direction.East, new FixedRandom());

        step.Events.ShouldBe([new CombatEvent(CombatEventKind.AttackRefused)]);
    }

    [Fact]
    public void Attack_SurvivingMinax_JumpsToTheTransposedCellAndStopsActing()
    {
        var state = StartTown(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        state.X = 20;
        state.Y = 30;
        Place(state, 5, 21, 30, 0x40, 0x80);

        PlayerAttack.Attack(state, Direction.East, new FixedRandom(0));

        state.Monsters[X, 5].ShouldBe((byte)30);
        state.Monsters[Y, 5].ShouldBe((byte)21);
        state.Monsters[Mode, 5].ShouldBe((byte)0x84);
        state.Map.TileAt(30, 21).ShouldBe((byte)0x40);
        state.Monsters[Mode, 0].ShouldBe((byte)1);
    }
}
