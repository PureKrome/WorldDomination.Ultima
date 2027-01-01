using static WorldDomination.Ultima.Two.DomainTests.Combat.PlayerAttackTests.CombatFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Combat.MonsterTurnTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenAFarMonster_ShouldStepTowardThePlayerAndKeepTheTileItLeft()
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
    public void Run_GivenAnAdjacentMonsterHits_ShouldTakeHitPointsAsBcd()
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
    public void Run_GivenArmourBeatsTheRoll_ShouldMissWithoutDamage()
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
    public void Run_GivenDamageBeyondHitPoints_ShouldKillThePlayer()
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
    public void Run_GivenAFreeSlot_ShouldSpawnOneMonsterOnItsTerrain()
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
    public void Run_GivenASpawnOnTheWrongTerrain_ShouldGiveTheCounterBack()
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0, fill: 0x20);
        var state = fixture.Start();

        MonsterTurn.Run(state, new FixedRandom(5, 7));

        state.Monsters[Tile, 31].ShouldBe((byte)0);
        state.PlayerBytes[0x2a].ShouldBe((byte)0);
    }

    [Fact]
    public void Run_GivenASpecialMonsterInRange_ShouldSetTheMovementTimer()
    {
        // Arrange: gate 0, no boots so the timer draw 0x0b, then the spawn is skipped.
        var state = StartWorld(new WorldFixture());
        Place(state, 5, 22, 20, 0x34, 0x40);

        MonsterTurn.Run(state, new FixedRandom(0x00, 0x0b, 0xff));

        state.MovementBlockTimer.ShouldBe((byte)0x0b);
    }

    [Fact]
    public void Run_GivenAProtectiveItem_ShouldTurnTheSpecialAside()
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0xa0 + 3] = 1;
        Place(state, 5, 22, 20, 0x34, 0x40);

        var result = MonsterTurn.Run(state, new FixedRandom(0x00, 0x80, 0xff));

        state.MovementBlockTimer.ShouldBe((byte)0);
        result.Events.ShouldContain(new CombatEvent(CombatEventKind.SpecialResisted, 5, 0x34));
    }

    [Fact]
    public void Run_GivenABigSpecialMonster_ShouldAddTwoAttacksTwoHitsAndTheFortyDamage()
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
    public void Run_GivenAThievingMonster_ShouldTakeOneOfARandomItemItHas()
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
    public void Run_GivenAThievingMonsterAndAnEmptyItem_ShouldStealNothing()
    {
        var state = StartWorld(new WorldFixture());
        Place(state, 5, 21, 20, 0xfc, 0x40);

        var result = MonsterTurn.Run(state, new FixedRandom(0xff, 0x00, 0x05, 0xff, 0xff));

        result.Events.ShouldNotContain(e => e.Kind == CombatEventKind.ItemStolen);
    }

    [Fact]
    public void Run_GivenOnTheHorseWithTheToggleSet_ShouldSkipSlowMonstersAndLetFastOnesAct()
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
    public void Run_GivenStoppedTime_ShouldKeepMonstersStill()
    {
        var state = StartWorld(new WorldFixture());
        state.NegateTimeTimer = 3;
        Place(state, 5, 25, 20, 0x30, 0x40);

        MonsterTurn.Run(state, new FixedRandom(0xff));

        state.Monsters[X, 5].ShouldBe((byte)25);
    }

    [Fact]
    public void Run_GivenMinaxInReachInATown_ShouldCostAHundredHitPoints()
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
    public void Run_GivenAMinaxStrikeThatKills_ShouldNotReachTheTail(byte hitPointsHigh, bool reached)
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
    public void Run_GivenSubMapDamage_ShouldAlsoTakeTheMapNumberFromTheHighByte()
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
    public void Run_GivenAWanderingTownsperson_ShouldMoveAlongItsStoredStep()
    {
        var state = StartTown(new WorldFixture());
        state.Map.SetTile(10, 10, 0x70);
        state.Map.SetTile(11, 10, 0x70);
        Place(state, 4, 10, 10, 0x50, 0x20, mode: 3);
        state.Monsters[6, 4] = 1;

        MonsterTurn.Run(state, new FixedRandom(0xff));

        state.Monsters[X, 4].ShouldBe((byte)11);
    }
}
