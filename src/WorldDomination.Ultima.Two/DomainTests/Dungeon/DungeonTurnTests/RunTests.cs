namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonTurnTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenEveryEmptySlot_ShouldGiveOneTryOnLevelSlotOverTwo()
    {
        // Arrange.
        var world = new DungeonWorld(level: 15);

        // Every draw is 0: x 1, y 1, monster 1. Slots 31 and 30 share level 15, so only the higher one finds the cell free.
        var random = new QueueRandom(new byte[200]);

        // Act.
        var result = DungeonTurn.Run(world.State, random);

        // Assert.
        result.Events.Count(e => e.Kind == DungeonEventKind.Spawned).ShouldBe(16);
        world.State.Monsters[3, 31].ShouldBe((byte)1);
        world.State.Monsters[3, 30].ShouldBe((byte)0);
        world.State.Monsters[4, 30].ShouldBe((byte)15);
    }

    [Fact]
    public void Run_GivenASpawn_ShouldStoreHealthFromMonsterAndLevelAndMarkTheCell()
    {
        // Arrange.
        var world = new DungeonWorld();
        world.State.Monsters[3, 1] = 0;

        // Slot 31 (level 15): x = 7, y = 9, monster draw 6 gives monster 7.
        var random = new QueueRandom(3, 4, 6);

        // Act.
        DungeonTurn.Run(world.State, random);

        // Assert.
        world.State.Monsters[0, 31].ShouldBe((byte)7);
        world.State.Monsters[1, 31].ShouldBe((byte)9);
        world.State.Monsters[2, 31].ShouldBe((byte)0xf8);
        world.State.Monsters[3, 31].ShouldBe((byte)7);
        world.Cells.CellAt(15, 7, 9).ShouldBe((byte)7);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(1)]
    public void Run_GivenASpawnOfMonsterSevenOrOneTooStrongForTheLevel_ShouldRefuseIt(int draw)
    {
        // Arrange. Slots 2 to 31 are full; slot 1 is on level 0, where only monster 1 fits.
        var world = new DungeonWorld(level: 3);
        for (int slot = 2; slot < MonsterBlock.SlotCount; slot++)
        {
            world.State.Monsters[3, slot] = 1;
            world.State.Monsters[4, slot] = 9;
        }

        // Act.
        DungeonTurn.Run(world.State, new QueueRandom(0, 0, (byte)draw));

        // Assert.
        world.State.Monsters[3, 1].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public void Run_GivenASpawnOnThePlayersCell_ShouldHappenUnlessFixed(bool fixedSpawn, int number)
    {
        // Arrange. Only slot 1 (level 0) is free; x 5 and y 5 is the player's cell.
        var world = new DungeonWorld();
        for (int slot = 2; slot < MonsterBlock.SlotCount; slot++)
        {
            world.State.Monsters[3, slot] = 1;
            world.State.Monsters[4, slot] = 9;
        }

        var bugs = new OriginalBugs { FixDungeonSpawnOnPlayer = fixedSpawn };

        // Act.
        DungeonTurn.Run(world.State, new QueueRandom(2, 2, 0), bugs);

        // Assert.
        world.State.Monsters[3, 1].ShouldBe((byte)number);
        world.Cells.CellAt(0, 5, 5).ShouldBe((byte)number);
    }

    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 2)]
    public void Run_GivenParalysisAndNegateTime_ShouldCountDownOnlyWhenFixed(bool fixedTimers, int left)
    {
        // Arrange.
        var world = new DungeonWorld();
        world.State.MovementBlockTimer = 3;
        world.State.AttackBlockTimer = 3;
        world.State.NegateTimeTimer = 3;
        var bugs = new OriginalBugs { FixDungeonFrozenTimers = fixedTimers };

        // Act.
        DungeonTurn.Run(world.State, world.Random(), bugs);

        // Assert.
        world.State.MovementBlockTimer.ShouldBe((byte)left);
        world.State.AttackBlockTimer.ShouldBe((byte)left);
        world.State.NegateTimeTimer.ShouldBe((byte)left);
    }

    [Fact]
    public void Run_GivenFixedTimersAtZero_ShouldStayAtZero()
    {
        // Arrange.
        var world = new DungeonWorld();

        // Act.
        DungeonTurn.Run(world.State, world.Random(), new OriginalBugs { FixDungeonFrozenTimers = true });

        // Assert.
        world.State.AttackBlockTimer.ShouldBe((byte)0);
    }

    [Fact]
    public void Run_GivenAMonsterAway_ShouldStepAlongXAndCarryItsNumberInTheCells()
    {
        // Arrange.
        var world = new DungeonWorld().Cell(9, 7, 0x10).Monster(1, 9, 7, 3);

        // Act.
        DungeonTurn.Run(world.State, world.Random());

        // Assert.
        world.State.Monsters[0, 1].ShouldBe((byte)8);
        world.State.Monsters[1, 1].ShouldBe((byte)7);
        world.Cells.CellAt(0, 9, 7).ShouldBe((byte)0x10);
        world.Cells.CellAt(0, 8, 7).ShouldBe((byte)3);
    }

    [Fact]
    public void Run_GivenAWallAlongX_ShouldTryY()
    {
        // Arrange.
        var world = new DungeonWorld().Cell(8, 7, 0x80).Monster(1, 9, 7, 3);

        // Act.
        DungeonTurn.Run(world.State, world.Random());

        // Assert.
        (world.State.Monsters[0, 1], world.State.Monsters[1, 1]).ShouldBe(((byte)9, (byte)6));
    }

    [Fact]
    public void Run_GivenAMonsterAlongX_ShouldNotTryY()
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 9, 7, 3).Cell(8, 7, 0x02);

        // Act.
        DungeonTurn.Run(world.State, world.Random());

        // Assert.
        (world.State.Monsters[0, 1], world.State.Monsters[1, 1]).ShouldBe(((byte)9, (byte)7));
    }

    [Theory]
    [InlineData(0x90)]
    [InlineData(0xc0)]
    [InlineData(0x20)]
    public void Run_GivenADoorOrLadderAlongX_ShouldWalkIntoIt(int cell)
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 9, 5, 3).Cell(8, 5, (byte)cell);

        // Act.
        DungeonTurn.Run(world.State, world.Random());

        // Assert.
        world.Cells.CellAt(0, 8, 5).ShouldBe((byte)(cell | 3));
    }

    [Fact]
    public void Run_GivenANearlyDeadMonster_ShouldFlee()
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 9, 5, 3, health: 0x0e);

        // Act.
        DungeonTurn.Run(world.State, world.Random());

        // Assert.
        world.State.Monsters[0, 1].ShouldBe((byte)10);
    }

    [Fact]
    public void Run_GivenAnAdjacentMonsterHits_ShouldSubtractTheDamageFromHitPoints()
    {
        // Arrange. Special roll 0x40 (none), hit roll 0x02 (armour 2), damage draw 0x15.
        var world = new DungeonWorld().Monster(1, 6, 5, 3);
        world.Record[PlayerOffsets.WornArmour] = 2;

        // Act.
        var result = DungeonTurn.Run(world.State, world.Random(0x40, 0x02, 0x15));

        // Assert.
        world.Record[DungeonWorld.HitPoints + 1].ShouldBe((byte)0x85);
        world.Record[DungeonWorld.HitPoints].ShouldBe((byte)0x03);
        result.Events.Select(e => e.Kind).ShouldBe([DungeonEventKind.Attacked, DungeonEventKind.Hit]);
    }

    [Theory]
    [InlineData(0x80)]
    [InlineData(0x01)]
    public void Run_GivenAHighBitOrARollBelowArmour_ShouldMiss(int roll)
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 6, 5, 3);
        world.Record[PlayerOffsets.WornArmour] = 2;

        // Act.
        var result = DungeonTurn.Run(world.State, world.Random(0x40, (byte)roll));

        // Assert.
        result.Events.Select(e => e.Kind).ShouldBe([DungeonEventKind.Attacked]);
        world.Record[DungeonWorld.HitPoints].ShouldBe((byte)0x04);
    }

    [Theory]
    [InlineData(false, 0x0f)]
    [InlineData(true, 0x09)]
    public void Run_GivenADeepHit_ShouldAddTheTwoPartsInBinaryUnlessFixed(bool fixedSum, int lowByte)
    {
        // Arrange. Level 5 adds 0x14; the draw gives 0x77. Binary 0x8b leaves 0x030f, decimal 91 leaves 0x0309.
        var world = new DungeonWorld(level: 5).Monster(1, 6, 5, 3);
        var bugs = new OriginalBugs { FixDungeonDamageSum = fixedSum };

        // Act.
        DungeonTurn.Run(world.State, world.Random(0x40, 0x00, 0x77), bugs);

        // Assert.
        world.Record[DungeonWorld.HitPoints].ShouldBe((byte)0x03);
        world.Record[DungeonWorld.HitPoints + 1].ShouldBe((byte)lowByte);
    }

    [Theory]
    [InlineData(false, 0x00ab, 0x03, 0xef)]
    [InlineData(true, 0x0111, 0x02, 0x89)]
    public void Run_GivenAHitOfAHundredOrMore_ShouldReportAllTheDamageTaken(bool fixedSum, int damage, int high, int low)
    {
        // Arrange. Level 15 adds 0x34; the draw gives 0x77. Fixed, 400 - 111 = 289; faithful, the binary sum 0xab leaves 0x03ef (SBB, then DAS).
        var world = new DungeonWorld(level: 15).Monster(1, 6, 5, 3);
        var bugs = new OriginalBugs { FixDungeonDamageSum = fixedSum };

        // Act.
        var result = DungeonTurn.Run(world.State, world.Random(0x40, 0x00, 0x77), bugs);

        // Assert.
        result.Events.Single(e => e.Kind == DungeonEventKind.Hit).Value.ShouldBe((ushort)damage);
        world.Record[DungeonWorld.HitPoints].ShouldBe((byte)high);
        world.Record[DungeonWorld.HitPoints + 1].ShouldBe((byte)low);
    }

    [Fact]
    public void Run_GivenAHitPastZero_ShouldKillThePlayerAndSkipTheRestOfTheTurn()
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 6, 5, 3);
        world.Record[DungeonWorld.HitPoints] = 0;
        world.Record[DungeonWorld.HitPoints + 1] = 0x10;
        world.State.StepToggle = 1;

        // Act.
        var result = DungeonTurn.Run(world.State, world.Random(0x40, 0x00, 0x77));

        // Assert.
        result.Died.ShouldBeTrue();
        world.State.StepToggle.ShouldBe((byte)1);
    }

    [Fact]
    public void Run_GivenATorchMonsterSpecial_ShouldPutTheLightOutWithoutAnAttack()
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 6, 5, 2);
        world.State.StepToggle = 0x40;

        // Act.
        var result = DungeonTurn.Run(world.State, world.Random(0x3f));

        // Assert.
        result.Events.Select(e => e.Kind).ShouldBe([DungeonEventKind.TorchBlownOut]);
        result.Light.ShouldBe(DungeonLight.Dark);
    }

    [Fact]
    public void Run_GivenAGremlinSpecial_ShouldTakeAHundredFood()
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 6, 5, 5);

        // Act.
        DungeonTurn.Run(world.State, world.Random(0x3f));

        // Assert. 400 less 100, less the turn's 0.10 from the fraction byte.
        world.Record.AsSpan(DungeonWorld.Food, 3).ToArray().ShouldBe([0x02, 0x99, 0x90]);
    }

    [Fact]
    public void Run_GivenAMagicSpecial_ShouldPutThePlayerToSleep()
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 6, 5, 7);

        // Act.
        var result = DungeonTurn.Run(world.State, world.Random(0x3f, 0x0d));

        // Assert.
        world.State.ActionBlockTimer.ShouldBe((byte)5);
        result.Events.ShouldHaveSingleItem().Kind.ShouldBe(DungeonEventKind.StrongMagic);
    }

    [Fact]
    public void Run_GivenAnAdjacentMonsterOnAnotherLevel_ShouldDrawOneByteAndDoNothing()
    {
        // Arrange.
        var world = new DungeonWorld().Monster(1, 6, 5, 3, level: 7);
        var random = world.Random();

        // Act.
        var result = DungeonTurn.Run(world.State, random);

        // Assert.
        result.Events.ShouldBeEmpty();
        random.Calls.ShouldBe((2 * 30) + 1);
    }

    [Theory]
    [InlineData(0, DungeonLight.Dark, 0)]
    [InlineData(1, DungeonLight.BurnedOut, 0)]
    [InlineData(0x96, DungeonLight.Lit, 0x95)]
    public void Run_GivenALitLight_ShouldBurnDownOneATurn(int light, DungeonLight expected, int left)
    {
        // Arrange.
        var world = new DungeonWorld();
        world.State.StepToggle = (byte)light;

        // Act.
        var result = DungeonTurn.Run(world.State, world.Random());

        // Assert.
        result.Light.ShouldBe(expected);
        world.State.StepToggle.ShouldBe((byte)left);
    }

    [Fact]
    public void Run_GivenAnyTurn_ShouldEatATenthOfAFoodUnit()
    {
        // Arrange.
        var world = new DungeonWorld();

        // Act.
        DungeonTurn.Run(world.State, world.Random());

        // Assert.
        world.Record.AsSpan(DungeonWorld.Food, 3).ToArray().ShouldBe([0x03, 0x99, 0x90]);
    }

    [Fact]
    public void Run_GivenNoFoodLeft_ShouldStarve()
    {
        // Arrange.
        var world = new DungeonWorld();
        world.Record[DungeonWorld.Food] = 0;

        // Act.
        var result = DungeonTurn.Run(world.State, world.Random());

        // Assert.
        result.Died.ShouldBeTrue();
    }
}
