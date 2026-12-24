using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Space;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Space;

/// <summary>The plane half of <c>L</c>, worked out by hand from the listing (<c>39fa-3b8f</c>) on synthetic maps.</summary>
public sealed class PlaneFlightTests
{
    private const int BrassButton = 0xab;
    private const byte PlaneAvatar = 0x26;
    private const byte Grass = 0x08;
    private const byte Mountain = 0x10;

    private static OverworldState InPlane(byte map = 0, byte x = 20, byte y = 20, byte fill = Grass) => InPlane(new WorldFixture(), map, x, y, fill);

    private static OverworldState InPlane(WorldFixture world, byte map = 0, byte x = 20, byte y = 20, byte fill = Grass)
    {
        world.AddMapSet(2, 0);
        if (map != 0)
        {
            world.AddMapSet(2, map, fill);
        }

        var state = world.Start(era: 2, map: map, x: x, y: y);
        if (map == 0)
        {
            Fill(state, fill);
        }

        state.AvatarTile = PlaneAvatar;
        state.PlayerBytes[BrassButton] = 1;
        state.RefreshView();
        return state;
    }

    private static void Fill(OverworldState state, byte tile)
    {
        for (int i = 0; i < WorldMap.Size; i++)
        {
            state.Map.SetTile((byte)(i % WorldMap.Side), (byte)(i / WorldMap.Side), tile);
        }
    }

    [Fact]
    public void Launch_WithoutTheBrassButton_Refuses()
    {
        // Arrange.
        var state = InPlane();
        state.PlayerBytes[BrassButton] = 0;

        // Act.
        var result = PlaneFlight.Launch(state);

        // Assert.
        result.Flight.ShouldBeNull();
        result.Text.ShouldBe("LAUNCH--PLANE\rFUNNY THIS PLANE IS\rMISSING A BRASS BUTTON!");
    }

    [Fact]
    public void Launch_WithTheBrassButton_PromptsAndKeepsTheButton()
    {
        // Arrange.
        var state = InPlane();

        // Act.
        var result = PlaneFlight.Launch(state);

        // Assert.
        result.Flight.ShouldNotBeNull();
        result.Text.ShouldBe("LAUNCH--PLANE\rCMD: ");
        state.PlayerBytes[BrassButton].ShouldBe((byte)1);
        (state.X, state.Y).ShouldBe(((byte)20, (byte)20));
    }

    [Fact]
    public void Launch_NotInThePlane_Throws()
    {
        // Arrange.
        var state = InPlane();
        state.AvatarTile = 0x28;

        // Act and assert.
        Should.Throw<ArgumentException>(() => PlaneFlight.Launch(state));
    }

    [Fact]
    public void Step_WithNoKey_FliesNorthFirst()
    {
        // Arrange.
        var state = InPlane();
        var flight = PlaneFlight.Launch(state).Flight!;

        // Act.
        var step = flight.Step(PlaneKey.None);

        // Assert.
        step.ShouldBe(new PlaneStep(PlaneOutcome.Flying, string.Empty));
        (state.X, state.Y).ShouldBe(((byte)20, (byte)19));
    }

    [Theory]
    [InlineData(PlaneKey.North, "NORTH\rCMD: ", 20, 18)]
    [InlineData(PlaneKey.South, "SOUTH\rCMD: ", 20, 22)]
    [InlineData(PlaneKey.East, "EAST\rCMD: ", 22, 20)]
    [InlineData(PlaneKey.West, "WEST\rCMD: ", 18, 20)]
    public void Step_WithADirection_TurnsMovesAndKeepsTheHeading(PlaneKey key, string text, int x, int y)
    {
        // Arrange.
        var state = InPlane();
        var flight = PlaneFlight.Launch(state).Flight!;

        // Act: the key's round and one without a key.
        var turned = flight.Step(key);
        var flown = flight.Step(PlaneKey.None);

        // Assert.
        turned.ShouldBe(new PlaneStep(PlaneOutcome.Flying, text));
        flown.Text.ShouldBeEmpty();
        (state.X, state.Y).ShouldBe(((byte)x, (byte)y));
    }

    [Theory]
    [InlineData(PlaneKey.North, 5, 0, 5, 63)]
    [InlineData(PlaneKey.South, 5, 63, 5, 0)]
    [InlineData(PlaneKey.East, 63, 5, 0, 5)]
    [InlineData(PlaneKey.West, 0, 5, 63, 5)]
    public void Step_OnTheWorldMap_WrapsAtEveryEdge(PlaneKey key, byte x, byte y, int newX, int newY)
    {
        // Arrange.
        var state = InPlane(x: x, y: y);
        var flight = PlaneFlight.Launch(state).Flight!;

        // Act.
        var step = flight.Step(key);

        // Assert.
        step.Outcome.ShouldBe(PlaneOutcome.Flying);
        (state.X, state.Y).ShouldBe(((byte)newX, (byte)newY));
    }

    [Fact]
    public void Step_OverMountainsWhileParalysed_FliesOnAndCostsNothing()
    {
        // Arrange: a walker or a taxiing plane is stopped by both; the flight loop tests neither.
        var state = InPlane(fill: Mountain);
        state.MovementBlockTimer = 5;
        var flight = PlaneFlight.Launch(state).Flight!;
        byte[] before = [.. state.PlayerBytes];

        // Act.
        for (int i = 0; i < 10; i++)
        {
            flight.Step(PlaneKey.None);
        }

        // Assert.
        state.Y.ShouldBe((byte)10);
        state.MovementBlockTimer.ShouldBe((byte)5);
        state.PlayerBytes.ShouldBe(before);
    }

    [Fact]
    public void Step_LandOnTile8_LandsWithoutMoving()
    {
        // Arrange.
        var state = InPlane();
        var flight = PlaneFlight.Launch(state).Flight!;
        flight.Step(PlaneKey.East);

        // Act.
        var step = flight.Step(PlaneKey.Land);

        // Assert: the player stays in the plane.
        step.ShouldBe(new PlaneStep(PlaneOutcome.Landed, "LAND PLANE."));
        (state.X, state.Y).ShouldBe(((byte)21, (byte)20));
        state.AvatarTile.ShouldBe(PlaneAvatar);
    }

    // 3b56 compares the whole byte, so bit 7 matters here; the rocket's test at 39ce drops it.
    [Theory]
    [InlineData(Mountain)]
    [InlineData(0x88)]
    [InlineData(0x09)]
    public void Step_LandOnAnyOtherTile_RefusesAndFliesOn(byte tile)
    {
        // Arrange.
        var state = InPlane(fill: tile);
        var flight = PlaneFlight.Launch(state).Flight!;
        flight.Step(PlaneKey.East);

        // Act.
        var step = flight.Step(PlaneKey.Land);

        // Assert: the plane moves on in the same round, on its old heading.
        step.ShouldBe(new PlaneStep(PlaneOutcome.Flying, "LAND--NOT HERE!!!!!\rCMD: "));
        (state.X, state.Y).ShouldBe(((byte)22, (byte)20));
    }

    [Theory]
    [InlineData(PlaneKey.North, 9, 1)]
    [InlineData(PlaneKey.West, 1, 9)]
    [InlineData(PlaneKey.South, 9, 63)]
    [InlineData(PlaneKey.East, 63, 9)]
    public void Step_ToRowOrColumn0InsideAMap_ReturnsToTheSavedPlaceInTheWorld(PlaneKey key, byte x, byte y)
    {
        // Arrange: the far edges wrap to 0 first, so all four sides lead out.
        var world = new WorldFixture();
        var state = InPlane(world, map: 2, x: 30, y: 31, fill: Mountain);
        state.X = x;
        state.Y = y;
        var flight = PlaneFlight.Launch(state).Flight!;

        // Act.
        var step = flight.Step(key);

        // Assert: the world map, the saved position, the PLAYER file written, still in the plane.
        step.Outcome.ShouldBe(PlaneOutcome.LeftSubMap);
        state.MapNumber.ShouldBe((byte)0);
        state.Map.TileAt(9, 9).ShouldBe(Grass);
        (state.X, state.Y).ShouldBe(((byte)30, (byte)31));
        state.AvatarTile.ShouldBe(PlaneAvatar);
        world.Store.Files["PLAYER"][PlayerOffsets.Map].ShouldBe((byte)0);
    }

    [Fact]
    public void Step_ToColumn63InsideAMap_StaysInside()
    {
        // Arrange.
        var state = InPlane(map: 2, x: 62, y: 9);
        var flight = PlaneFlight.Launch(state).Flight!;

        // Act.
        var step = flight.Step(PlaneKey.East);

        // Assert.
        step.Outcome.ShouldBe(PlaneOutcome.Flying);
        state.X.ShouldBe((byte)63);
        state.MapNumber.ShouldBe((byte)2);
    }

    [Fact]
    public void Step_LeavingAMapWhenTheWorldIsMissing_ReportsTheFile()
    {
        // Arrange.
        var world = new WorldFixture();
        var state = InPlane(world, map: 2, x: 9, y: 1);
        world.Store.Remove("MAPX20");
        var flight = PlaneFlight.Launch(state).Flight!;

        // Act.
        var step = flight.Step(PlaneKey.None);

        // Assert.
        step.Outcome.ShouldBe(PlaneOutcome.Faulted);
        step.Fault!.FileName.ShouldBe("MAPX20");
        state.MapNumber.ShouldBe((byte)2);
    }

    // Tiles 0x00, 0x08 and 0x5c have the view values 0 (water), 4 and 0x2e (the force field).
    [Theory]
    [InlineData(0x00, 1)]
    [InlineData(0x08, 1)]
    [InlineData(0x5c, 200)]
    public void DrawnCells_OverOneTerrain_IsThePlaneAndAnyForceField(byte tile, int expected)
    {
        // Arrange.
        var state = InPlane(fill: tile);
        var flight = PlaneFlight.Launch(state).Flight!;

        // Act.
        flight.Step(PlaneKey.None);

        // Assert.
        flight.DrawnCells.ShouldBe(expected);
    }

    [Fact]
    public void DrawnCells_OneOddCellInView_CountsItsOldAndNewPlace()
    {
        // Arrange: the view is x 11-30, y 15-24 around (20, 20).
        var state = InPlane();
        state.Map.SetTile(12, 17, Mountain);
        state.RefreshView();
        var flight = PlaneFlight.Launch(state).Flight!;

        // Act.
        flight.Step(PlaneKey.None);

        // Assert: both cells and the plane.
        flight.DrawnCells.ShouldBe(3);
    }
}
