using static WorldDomination.Ultima.Two.DomainTests.Commands.StealCommandTests.StealFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Commands.StealCommandTests;

/// <summary>
/// The letters whose handlers have no tower or dungeon branch, run on maps 4 and 5 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player is at (5, 5) of level 0,
/// byte 0x55 of the map; <c>50b3</c> still addresses the map as 64 x 64, so the cell it calls (6, 5) is byte 5 * 64 + 6 = 0x146 (level 1) and (7, 5) is 0x147.
/// </summary>
public sealed class RunTests
{
    [Fact]
    public void Run_GivenAVillageNorthEast_ShouldStealFood()
    {
        // Arrange.
        var shop = Shop(1, 40, 10);
        var random = new FixedRandom(0x00, 0x00);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, random);

        // Assert: two rolls without bit 7, then one more food hundred.
        result.ShouldBe(new CommandResult(Echo + "STEAL FOOD!", CommandEnd.Completed));
        shop.Record[0x1d].ShouldBe((byte)0x01);
        random.Calls.ShouldBe(2);
    }

    [Fact]
    public void Run_GivenAThief_ShouldSkipTheFirstRoll()
    {
        // Arrange.
        var shop = Shop(1, 40, 10);
        shop.Record[0x11] = 3;
        var random = new FixedRandom(0x00);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, random);

        // Assert.
        result.Text.ShouldEndWith("STEAL FOOD!");
        random.Calls.ShouldBe(1);
    }

    [Fact]
    public void Run_GivenATownEast_ShouldStealArmourOneToFour()
    {
        // Arrange: the third roll 0x02 picks armour 3 (random and 3, plus one).
        var shop = Shop(2, 40, 10);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x00, 0x00, 0x02));

        // Assert.
        result.ShouldBe(new CommandResult(Echo + "STEAL ARMOUR!", CommandEnd.Completed));
        shop.Record[0x60 + 3].ShouldBe((byte)0x01);
    }

    [Fact]
    public void Run_GivenATownWest_ShouldStealWeaponsOneToEight()
    {
        // Arrange: the third roll 0x0f picks weapon 8 (random and 7, plus one).
        var shop = Shop(2, 10, 10);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x00, 0x00, 0x0f));

        // Assert.
        result.ShouldBe(new CommandResult(Echo + "STEAL WEAPONS!", CommandEnd.Completed));
        shop.Record[0x40 + 8].ShouldBe((byte)0x01);
    }

    [Theory]
    [InlineData(1, 10, 10)]
    [InlineData(1, 40, 40)]
    [InlineData(2, 40, 40)]
    [InlineData(3, 40, 10)]
    public void Run_GivenOutsideTheLootQuadrant_ShouldHaveNoLuck(byte map, byte x, byte y)
    {
        // Arrange.
        var shop = Shop(map, x, y);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x00, 0x00, 0x01));

        // Assert.
        result.ShouldBe(new CommandResult(Echo + "NO LUCK!", CommandEnd.Completed));
        shop.Record[0x1d].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(0x80, 0x00)]
    [InlineData(0x00, 0x80)]
    public void Run_GivenABadRoll_ShouldHaveNoLuck(byte first, byte second)
    {
        // Arrange.
        var shop = Shop(1, 40, 10);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom(first, second, 0x01));

        // Assert.
        result.Text.ShouldEndWith("NO LUCK!");
        shop.Record[0x1d].ShouldBe((byte)0);
    }

    [Fact]
    public void Run_GivenTheFirstGuardIsAlreadyHostile_ShouldHaveNoLuck()
    {
        // Arrange: slot 0's array 5 byte is 1.
        var shop = Shop(1, 40, 10);
        shop.State.Monsters[5, 0] = 1;

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x00, 0x00, 0x01));

        // Assert.
        result.Text.ShouldEndWith("NO LUCK!");
    }

    [Fact]
    public void Run_GivenNoShopkeeperBehindTheCounter_ShouldHaveNoLuck()
    {
        // Arrange.
        var shop = new TalkFixture(1, 40, 10);
        shop.State.Map.SetTile(41, 10, 0x7c);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x00, 0x00));

        // Assert.
        result.Text.ShouldEndWith("NO LUCK!");
    }

    [Fact]
    public void Run_GivenASignBitTileInFront_ShouldCountLikeTheCounter()
    {
        // Arrange.
        var shop = Shop(1, 40, 10);
        shop.State.Map.SetTile(41, 10, 0x80);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x00, 0x00));

        // Assert.
        result.Text.ShouldEndWith("STEAL FOOD!");
    }

    [Fact]
    public void Run_GivenNoLuckWithAnEighthChance_ShouldTurnTheGuardsHostile()
    {
        // Arrange: the failing roll, then 0x08 (and 7 is 0) fires the alarm (113a).
        var shop = Shop(2, 10, 10);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x80, 0x08), pollCountHigh: 12);

        // Assert: slots 0-7 and the slot in [20] become hostile.
        result.Text.ShouldEndWith("NO LUCK!");
        for (int slot = 0; slot < 8; slot++)
        {
            shop.State.Monsters[5, slot].ShouldBe((byte)1);
        }

        shop.State.Monsters[5, 8].ShouldBe((byte)0);
        shop.State.Monsters[5, 12].ShouldBe((byte)1);
    }

    [Fact]
    public void Run_GivenNoLuckAndNoAlarmRoll_ShouldLeaveTheGuardsAlone()
    {
        // Arrange.
        var shop = Shop(2, 10, 10);

        // Act.
        StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x80, 0x09));

        // Assert.
        shop.State.Monsters[5, 0].ShouldBe((byte)0);
    }

    [Fact]
    public void Run_GivenAnAlarmOnTheWorldMap_ShouldDoNothing()
    {
        // Arrange: 113a returns at once when [4a] is 0.
        var world = new CommandWorld();

        // Act.
        StealCommand.Run(world.State, Direction.East, new FixedRandom(0x00));

        // Assert.
        world.State.Monsters[5, 0].ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(40, 6, 8)]
    [InlineData(95, 7, 31)]
    public void Run_GivenThePollByte_ShouldIndexArrays5To7OfTheMonsterBlock(byte poll, int array, int slot)
    {
        // Arrange: array 5 starts at 0x1d7, so [20] = 40 is array 6 slot 8; 95 is array 7 slot 31, the last byte of the block (flat 255).
        var shop = Shop(2, 10, 10);
        // Act.
        StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x80, 0x00), poll);

        // Assert.
        shop.State.Monsters[array, slot].ShouldBe((byte)1);
    }

    [Fact]
    public void Run_GivenAPollByteBeyondTheBlock_ShouldBeRefused()
    {
        // Arrange: 96 would write one byte past the 0x100 block, into other variables of the program (D30).
        var shop = Shop(2, 10, 10);
        var before = shop.State.Monsters.ToBytes();

        // Act.
        StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x80, 0x00), 96);

        // Assert: only slots 0-7 of array 5 changed.
        var after = shop.State.Monsters.ToBytes();
        after.Where((value, index) => value != before[index]).Count().ShouldBe(8);
    }

    [Fact]
    public void Run_GivenAFoodCountOf99_ShouldStopAt99()
    {
        // Arrange.
        var shop = Shop(1, 40, 10);
        shop.Record[0x1d] = 0x99;

        // Act.
        StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x00, 0x00));

        // Assert: the original wraps to 00; the port stops at 99 (owner decision, bugs row 20).
        shop.Record[0x1d].ShouldBe((byte)0x99);
    }

    [Fact]
    public void Run_GivenCellsOutsideTheMap_ShouldBeRefused()
    {
        // Arrange: (64, 63) addresses byte 0x1000.
        var shop = new TalkFixture(2, 63, 63);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom());

        // Assert.
        result.ShouldBe(new CommandResult(Echo, CommandEnd.OutsideMap));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void Run_GivenADungeonAndOneRandomByte_ShouldHaveNoLuck(byte map)
    {
        // Arrange: a random byte whose low three bits are not 0 leaves 113a out.
        var world = new DungeonWorld(map: map).Monster(3, 6, 5, kind: 2);
        var before = world.State.Monsters.ToBytes();
        var random = new QueueRandom(0x01);

        // Act.
        var result = StealCommand.Run(world.State, Direction.East, random);

        // Assert.
        result.ShouldBe(new CommandResult("STEAL DIRECT-EAST\nNO LUCK!", CommandEnd.Completed));
        random.Calls.ShouldBe(1);
        world.State.Monsters.ToBytes().ShouldBe(before);
    }

    [Fact]
    public void Run_GivenBadLuckInADungeon_ShouldMarkEightSlotsAndLeaveTheMonstersAlone()
    {
        // Arrange: random and 7 = 0 calls 113a, which has no test that keeps a dungeon out.
        var world = new DungeonWorld().Monster(3, 6, 5, kind: 2, health: 0x40);
        var before = world.State.Monsters.ToBytes();

        // Act.
        StealCommand.Run(world.State, Direction.East, new QueueRandom(0x08));

        // Assert: array 5 (bytes 0xa0 to 0xa7) becomes 1. The dungeon keeps x, y, health, number and level in arrays 0 to 4.
        var after = world.State.Monsters.ToBytes();
        after[..0xa0].ShouldBe(before[..0xa0]);
        after[0xa0..0xa8].ShouldAllBe(value => value == 1);
        after[0xa8..].ShouldBe(before[0xa8..]);
    }

    [Fact]
    public void Run_GivenAShopAtThe64WideAddress_ShouldStillHaveNoLuck()
    {
        // Arrange: a sign-bit byte at 0x146 and 0x68 at 0x147 pass the tile tests; both luck rolls pass too, but only maps 1 and 2 have loot (3fb2-3fbb).
        var world = new DungeonWorld().Cell(6, 4, 0x80, level: 1).Cell(7, 4, 0x68, level: 1);
        var random = new QueueRandom(0x00, 0x00, 0x01);

        // Act.
        var result = StealCommand.Run(world.State, Direction.East, random);

        // Assert.
        result.ShouldBe(new CommandResult("STEAL DIRECT-EAST\nNO LUCK!", CommandEnd.Completed));
        random.Calls.ShouldBe(3);
    }
}
