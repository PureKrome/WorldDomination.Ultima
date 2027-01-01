using static WorldDomination.Ultima.Two.DomainTests.Space.PlaneFlightTests.PlaneFlightFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.PlaneFlightTests;

/// <summary>The plane half of <c>L</c>, worked out by hand from the listing (<c>39fa-3b8f</c>) on synthetic maps.</summary>
public sealed class StepTests
{
    [Fact]
    public void Step_GivenNoKey_ShouldFlyNorthFirst()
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
    public void Step_GivenADirection_ShouldTurnMoveAndKeepTheHeading(PlaneKey key, string text, int x, int y)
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
    public void Step_GivenTheWorldMap_ShouldWrapAtEveryEdge(PlaneKey key, byte x, byte y, int newX, int newY)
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
    public void Step_GivenMountainsWhileParalysed_ShouldFlyOnAndCostNothing()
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
    public void Step_GivenLandOnTile8_ShouldLandWithoutMoving()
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
    public void Step_GivenLandOnAnyOtherTile_ShouldRefuseAndFlyOn(byte tile)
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
    public void Step_GivenRowOrColumn0InsideAMap_ShouldReturnToTheSavedPlaceInTheWorld(PlaneKey key, byte x, byte y)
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
    public void Step_GivenColumn63InsideAMap_ShouldStayInside()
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
    public void Step_GivenLeavingAMapWhenTheWorldIsMissing_ShouldReportTheFile()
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
}
