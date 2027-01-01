using static WorldDomination.Ultima.Two.DomainTests.Commands.BoardCommandTests.BoardFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Commands.BoardCommandTests;

public sealed class RunTests
{
    [Fact]
    public void Run_GivenHorseTerrain_ShouldBoardTheHorseAndLeaveTile8()
    {
        // Arrange.
        var world = new CommandWorld().Terrain(HorseTerrain);

        // Act.
        var result = BoardCommand.Run(world.State);

        // Assert.
        result.ShouldBe(new BoardResult("BOARD HORSE", CommandEnd.Completed, BoardedVehicle.Horse));
        world.State.AvatarTile.ShouldBe((byte)0x22);
        world.State.Map.TileAt(20, 20).ShouldBe((byte)8);
    }

    [Fact]
    public void Run_GivenFrigateTerrainWithTheItem_ShouldBoardAndLeaveWater()
    {
        // Arrange: item 12 [e2].
        var world = new CommandWorld().Terrain(FrigateTerrain);
        world.Record[0xac] = 1;

        // Act.
        var result = BoardCommand.Run(world.State);

        // Assert.
        result.ShouldBe(new BoardResult("BOARD FRIGATE", CommandEnd.Completed, BoardedVehicle.Frigate));
        world.State.AvatarTile.ShouldBe((byte)0x24);
        world.State.Map.TileAt(20, 20).ShouldBe((byte)0);
    }

    [Fact]
    public void Run_GivenFrigateTerrainWithoutTheItem_ShouldHaveTheCrewRefuse()
    {
        // Arrange.
        var world = new CommandWorld().Terrain(FrigateTerrain);

        // Act.
        var result = BoardCommand.Run(world.State);

        // Assert.
        result.ShouldBe(new BoardResult("BOARD SHIP\nTHE CREW OF THIS SHIP\nWILL NOT LET YOU BOARD!", CommandEnd.Beeped, null));
        world.State.AvatarTile.ShouldBe((byte)0x78);
        world.State.Map.TileAt(20, 20).ShouldBe((byte)(FrigateTerrain * 2));
    }

    [Fact]
    public void Run_GivenPlaneTerrain_ShouldNeedItem9()
    {
        // Arrange: item 9 [df].
        var without = new CommandWorld().Terrain(PlaneTerrain);
        var with = new CommandWorld().Terrain(PlaneTerrain);
        with.Record[0xa9] = 1;

        // Act.
        var refused = BoardCommand.Run(without.State);
        var boarded = BoardCommand.Run(with.State);

        // Assert.
        refused.ShouldBe(new BoardResult("BOARD PLANE\nSTRANGE YOU CAN'T GET IN!", CommandEnd.Beeped, null));
        boarded.ShouldBe(new BoardResult("BOARD PLANE", CommandEnd.Completed, BoardedVehicle.Plane));
        with.State.AvatarTile.ShouldBe((byte)0x26);
        with.State.Map.TileAt(20, 20).ShouldBe((byte)8);
    }

    [Fact]
    public void Run_GivenRocketTerrain_ShouldNeedTheAnkh()
    {
        // Arrange: item 7 [dd].
        var without = new CommandWorld().Terrain(RocketTerrain);
        var with = new CommandWorld().Terrain(RocketTerrain);
        with.Record[0xa7] = 1;

        // Act.
        var refused = BoardCommand.Run(without.State);
        var boarded = BoardCommand.Run(with.State);

        // Assert: ROCKET is printed before the ankh test.
        refused.ShouldBe(new BoardResult("BOARD ROCKET\nA METALIC VOICE COMMANDS:\nYOU MUST HAVE AN ANKH!", CommandEnd.Beeped, null));
        boarded.ShouldBe(new BoardResult("BOARD ROCKET", CommandEnd.Completed, BoardedVehicle.Rocket));
        with.State.AvatarTile.ShouldBe((byte)0x28);
    }

    [Fact]
    public void Run_GivenOtherTerrain_ShouldAnswerWhat()
    {
        // Arrange.
        var world = new CommandWorld().Terrain(0x08);

        // Act.
        var result = BoardCommand.Run(world.State);

        // Assert.
        result.ShouldBe(new BoardResult("BOARD WHAT?", CommandEnd.Beeped, null));
    }

    [Fact]
    public void Run_GivenAlreadyInAVehicle_ShouldSayThinkAgainWithTheName()
    {
        // Arrange: the fixture's character is named "A".
        var world = new CommandWorld().Terrain(HorseTerrain);
        world.State.AvatarTile = 0x24;

        // Act.
        var result = BoardCommand.Run(world.State);

        // Assert.
        result.ShouldBe(new BoardResult("BOARD\nTHINK AGAIN A", CommandEnd.Beeped, null));
    }

    [Fact]
    public void Run_GivenATower_ShouldSayThinkAgain()
    {
        // Arrange.
        var world = new CommandWorld();
        world.State.MapNumber = 4;

        // Act.
        var result = BoardCommand.Run(world.State);

        // Assert.
        result.Text.ShouldBe("BOARD\nTHINK AGAIN A");
        result.End.ShouldBe(CommandEnd.Beeped);
    }

    [Fact]
    public void Run_GivenATown_ShouldBoardLikeTheWorldMap()
    {
        // Arrange.
        var world = new CommandWorld(map: 2).Terrain(HorseTerrain);

        // Act.
        var result = BoardCommand.Run(world.State);

        // Assert.
        result.Vehicle.ShouldBe(BoardedVehicle.Horse);
    }
}
