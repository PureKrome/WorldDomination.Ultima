using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Commands;

public sealed class UnlockTests
{
    private static CommandWorld Town(byte keys)
    {
        var world = new CommandWorld(map: 2).Terrain(0x08);
        world.Record[0x2f] = keys;
        return world;
    }

    [Fact]
    public void Run_East_OpensTheDoorWithTheTerrainOfThePlayersCellAndUsesAKey()
    {
        // Arrange.
        var world = Town(0x10);
        world.Tile(21, 20, 0xa0).Terrain(0x08);

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert: the door cell becomes [14] * 2 and the keys go from 10 to 09 (decimal).
        result.ShouldBe(new CommandResult("UNLOCK DIRECTION-EAST", CommandEnd.Completed));
        world.State.Map.TileAt(21, 20).ShouldBe((byte)0x10);
        world.Record[0x2f].ShouldBe((byte)0x09);
    }

    [Fact]
    public void Run_NorthWithADoor_FaithfulAnswersNoDoor()
    {
        // Arrange: the original reads only the east-west step, so a door to the north is never found.
        var world = Town(0x03);
        world.Tile(20, 19, 0xa0).Terrain(0x08);

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.North);

        // Assert.
        result.ShouldBe(new CommandResult("UNLOCK DIRECTION-NORTH\nNO DOOR THERE!", CommandEnd.Beeped));
        world.State.Map.TileAt(20, 19).ShouldBe((byte)0xa0);
        world.Record[0x2f].ShouldBe((byte)0x03);
    }

    [Theory]
    [InlineData(Direction.North, 20, 19)]
    [InlineData(Direction.South, 20, 21)]
    [InlineData(Direction.West, 19, 20)]
    public void Run_WithTheFix_OpensDoorsInEveryDirection(Direction direction, byte x, byte y)
    {
        // Arrange.
        var world = Town(0x03);
        world.Tile(x, y, 0xa0).Terrain(0x08);

        // Act.
        var result = UnlockCommand.Run(world.State, direction, new OriginalBugs { FixUnlockNorthSouth = true });

        // Assert.
        result.End.ShouldBe(CommandEnd.Completed);
        world.State.Map.TileAt(x, y).ShouldBe((byte)0x10);
        world.Record[0x2f].ShouldBe((byte)0x02);
    }

    [Fact]
    public void Run_WestInTheOriginalStillWorks()
    {
        // Arrange.
        var world = Town(0x01);
        world.Tile(19, 20, 0xa0).Terrain(0x08);

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.West);

        // Assert.
        result.End.ShouldBe(CommandEnd.Completed);
        world.Record[0x2f].ShouldBe((byte)0x00);
    }

    [Fact]
    public void Run_NotADoor_AnswersNoDoorAndKeepsTheKey()
    {
        // Arrange.
        var world = Town(0x05);

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert.
        result.ShouldBe(new CommandResult("UNLOCK DIRECTION-EAST\nNO DOOR THERE!", CommandEnd.Beeped));
        world.Record[0x2f].ShouldBe((byte)0x05);
    }

    [Fact]
    public void Run_NoKeys_AnswersNoKeysThatFit()
    {
        // Arrange.
        var world = Town(0x00);
        world.Tile(21, 20, 0xa0);

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert.
        result.ShouldBe(new CommandResult("UNLOCK DIRECTION-EAST\nNO KEYS THAT FIT!", CommandEnd.Beeped));
        world.State.Map.TileAt(21, 20).ShouldBe((byte)0xa0);
    }

    [Fact]
    public void Run_CellOutsideTheMap_IsRefused()
    {
        // Arrange: (64, 63) addresses byte 0x1000, one past the map (D16).
        var world = new CommandWorld(map: 2, x: 63, y: 63);

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert.
        result.ShouldBe(new CommandResult("UNLOCK DIRECTION-EAST", CommandEnd.OutsideMap));
    }

    [Fact]
    public void Run_InATower_IsNotPorted()
    {
        // Arrange.
        var world = new CommandWorld();
        world.State.MapNumber = 4;

        // Act and assert.
        Should.Throw<ArgumentOutOfRangeException>(() => UnlockCommand.Run(world.State, Direction.East));
    }
}
