using static WorldDomination.Ultima.Two.DomainTests.Commands.UnlockCommandTests.DungeonLetterCommandsFixture;
using static WorldDomination.Ultima.Two.DomainTests.Commands.UnlockCommandTests.UnlockFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Commands.UnlockCommandTests;

/// <summary>
/// The letters whose handlers have no tower or dungeon branch, run on maps 4 and 5 (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player is at (5, 5) of level 0,
/// byte 0x55 of the map; <c>50b3</c> still addresses the map as 64 x 64, so the cell it calls (6, 5) is byte 5 * 64 + 6 = 0x146 (level 1) and (7, 5) is 0x147.
/// </summary>
public sealed class RunTests
{
    [Fact]
    public void Run_GivenEast_ShouldOpenTheDoorWithTheTerrainOfThePlayersCellAndUseAKey()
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

    [Theory]
    [InlineData(Direction.North, 20, 19)]
    [InlineData(Direction.South, 20, 21)]
    [InlineData(Direction.West, 19, 20)]
    public void Run_GivenEveryDirection_ShouldOpenDoors(Direction direction, byte x, byte y)
    {
        // Arrange.
        var world = Town(0x03);
        world.Tile(x, y, 0xa0).Terrain(0x08);

        // Act.
        var result = UnlockCommand.Run(world.State, direction);

        // Assert.
        result.End.ShouldBe(CommandEnd.Completed);
        world.State.Map.TileAt(x, y).ShouldBe((byte)0x10);
        world.Record[0x2f].ShouldBe((byte)0x02);
    }

    [Fact]
    public void Run_GivenNotADoor_ShouldAnswerNoDoorAndKeepTheKey()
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
    public void Run_GivenNoKeys_ShouldAnswerNoKeysThatFit()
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
    public void Run_GivenACellOutsideTheMap_ShouldBeRefused()
    {
        // Arrange: (64, 63) addresses byte 0x1000, one past the map (D16).
        var world = new CommandWorld(map: 2, x: 63, y: 63);

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert.
        result.ShouldBe(new CommandResult("UNLOCK DIRECTION-EAST", CommandEnd.OutsideMap));
    }

    [Theory]
    [InlineData(4, Direction.North, "NORTH")]
    [InlineData(4, Direction.East, "EAST")]
    [InlineData(5, Direction.South, "SOUTH")]
    [InlineData(5, Direction.West, "WEST")]
    public void Run_GivenNoDoorInADungeon_ShouldFindNoDoorAndKeepTheKeys(byte map, Direction direction, string word)
    {
        // Arrange: walls and hidden doors all round, as in the shipped maps.
        var world = new DungeonWorld(map: map).Cell(6, 5, 0xe0).Cell(4, 5, 0x80).Cell(5, 4, 0xc0).Cell(5, 6, 0x80);
        world.Record[Keys] = 0x03;

        // Act.
        var result = UnlockCommand.Run(world.State, direction);

        // Assert.
        result.ShouldBe(new CommandResult($"UNLOCK DIRECTION-{word}\nNO DOOR THERE!", CommandEnd.Beeped));
        world.Record[Keys].ShouldBe((byte)0x03);
    }

    [Fact]
    public void Run_GivenADungeon_ShouldReadTheMapAs64WideNotTheCellAhead()
    {
        // Arrange: a 0xa0 byte in the cell ahead, byte 0x56, is not the byte 433a compares.
        var world = new DungeonWorld().Cell(6, 5, 0xa0);
        world.Record[Keys] = 0x03;

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert.
        result.End.ShouldBe(CommandEnd.Beeped);
        world.Cells.CellAt(0, 6, 5).ShouldBe((byte)0xa0);
    }

    [Fact]
    public void Run_GivenADoorByteAtThe64WideAddress_ShouldBecomeTwiceThePlayersCell()
    {
        // Arrange: byte 0x146 is level 1, x 6, y 4. The player's own cell, [14] in a dungeon, is a ladder up (0x10).
        var world = new DungeonWorld().Cell(6, 4, 0xa0, level: 1).Cell(5, 5, 0x10);
        world.Record[Keys] = 0x10;

        // Act.
        var result = UnlockCommand.Run(world.State, Direction.East);

        // Assert: 0x10 * 2 = 0x20, and 10 keys less 1 is 09 in decimal digits.
        result.ShouldBe(new CommandResult("UNLOCK DIRECTION-EAST", CommandEnd.Completed));
        world.Cells.CellAt(1, 6, 4).ShouldBe((byte)0x20);
        world.Record[Keys].ShouldBe((byte)0x09);
    }
}
