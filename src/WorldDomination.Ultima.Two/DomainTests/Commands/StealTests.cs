using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class StealTests
{
    private const string Echo = "STEAL DIRECT-EAST\n";

    // A shop east of the player: the counter at x + 1 and the shopkeeper behind it.
    private static TalkFixture Shop(byte map, byte x, byte y)
    {
        var shop = new TalkFixture(map, x, y).WithShopEast();
        shop.Record[0x1d] = 0;
        return shop;
    }

    [Fact]
    public void Run_InAVillageNorthEast_StealsFood()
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
    public void Run_AThief_SkipsTheFirstRoll()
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
    public void Run_InATownEast_StealsArmourOneToFour()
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
    public void Run_InATownWest_StealsWeaponsOneToEight()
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
    public void Run_OutsideTheLootQuadrant_HasNoLuck(byte map, byte x, byte y)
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
    public void Run_ABadRoll_HasNoLuck(byte first, byte second)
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
    public void Run_WhenTheFirstGuardIsAlreadyHostile_HasNoLuck()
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
    public void Run_NoShopkeeperBehindTheCounter_HasNoLuck()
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
    public void Run_ASignBitTileInFront_CountsLikeTheCounter()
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
    public void Run_NoLuckWithAnEighthChance_TurnsTheGuardsHostile()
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
    public void Run_NoLuckAndNoAlarmRoll_LeavesTheGuardsAlone()
    {
        // Arrange.
        var shop = Shop(2, 10, 10);

        // Act.
        StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x80, 0x09));

        // Assert.
        shop.State.Monsters[5, 0].ShouldBe((byte)0);
    }

    [Fact]
    public void Run_AlarmOnTheWorldMap_DoesNothing()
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
    public void Run_ThePollByteIndexesArrays5To7OfTheMonsterBlock(byte poll, int array, int slot)
    {
        // Arrange: array 5 starts at 0x1d7, so [20] = 40 is array 6 slot 8; 95 is array 7 slot 31, the last byte of the block (flat 255).
        var shop = Shop(2, 10, 10);
        // Act.
        StealCommand.Run(shop.State, Direction.East, new FixedRandom(0x80, 0x00), poll);

        // Assert.
        shop.State.Monsters[array, slot].ShouldBe((byte)1);
    }

    [Fact]
    public void Run_APollByteBeyondTheBlock_IsRefused()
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
    public void Run_AFoodCountOf99_WrapsUnlessFixed()
    {
        // Arrange.
        var faithful = Shop(1, 40, 10);
        faithful.Record[0x1d] = 0x99;
        var fixedUp = Shop(1, 40, 10);
        fixedUp.Record[0x1d] = 0x99;

        // Act.
        StealCommand.Run(faithful.State, Direction.East, new FixedRandom(0x00, 0x00));
        StealCommand.Run(fixedUp.State, Direction.East, new FixedRandom(0x00, 0x00), 0, new OriginalBugs { FixFoundCounterWrap = true });

        // Assert.
        faithful.Record[0x1d].ShouldBe((byte)0x00);
        fixedUp.Record[0x1d].ShouldBe((byte)0x99);
    }

    [Fact]
    public void Run_CellsOutsideTheMap_AreRefused()
    {
        // Arrange: (64, 63) addresses byte 0x1000.
        var shop = new TalkFixture(2, 63, 63);

        // Act.
        var result = StealCommand.Run(shop.State, Direction.East, new FixedRandom());

        // Assert.
        result.ShouldBe(new CommandResult(Echo, CommandEnd.OutsideMap));
    }

    [Fact]
    public void Run_InATower_IsNotPorted()
    {
        // Arrange.
        var world = new CommandWorld();
        world.State.MapNumber = 5;

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => StealCommand.Run(world.State, Direction.East, new FixedRandom()));
    }
}
