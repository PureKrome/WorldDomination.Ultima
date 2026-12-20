using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Space;

namespace WorldDomination.Ultima.Two.DomainTests.Space;

public sealed class LandingWalkTests
{
    private static (SpaceFixture Fixture, LandingWalk Walk) LandOnPlanet(byte destination, byte fill = 0x08)
    {
        var fixture = new SpaceFixture();
        fixture.AddPlanet(destination, fill);
        fixture.State.Destination = destination;
        fixture.State.Family = MapFileFamily.Planet;
        fixture.State.Era = destination;
        fixture.State.MapNumber = 0;
        LandingWalk.Begin(fixture.State, out var walk).ShouldBeNull();
        return (fixture, walk!);
    }

    [Fact]
    public void Begin_LoadsThePlanetMapAndStartsAtTheCorner()
    {
        // Act.
        var (fixture, _) = LandOnPlanet(3);

        // Assert.
        fixture.State.X.ShouldBe((byte)0);
        fixture.State.Y.ShouldBe((byte)0);
        fixture.State.ViewMode.ShouldBe(OverworldState.WrapViewMode);
        fixture.State.Map.TileAt(5, 5).ShouldBe((byte)0x08);
    }

    [Fact]
    public void Begin_MapMissing_ReportsTheFile()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        fixture.State.Family = MapFileFamily.Planet;
        fixture.State.Era = 6;

        // Act.
        var fault = LandingWalk.Begin(fixture.State, out var walk);

        // Assert.
        fault!.FileName.ShouldBe("MAPG60");
        walk.ShouldBeNull();
    }

    [Fact]
    public void Tick_MovesYByTwoAndXWhenYIsAMultipleOfEight()
    {
        // Arrange.
        var (fixture, walk) = LandOnPlanet(3);
        var positions = new List<(byte X, byte Y)>();

        // Act.
        for (int i = 0; i < 5; i++)
        {
            walk.Tick();
            positions.Add((fixture.State.X, fixture.State.Y));
        }

        // Assert: y 2, 4, 6, 8 (x steps), 10.
        positions.ShouldBe([((byte)0, (byte)2), (0, 4), (0, 6), (1, 8), (1, 10)]);
    }

    [Fact]
    public void Tick_WrapsAtSixtyFour()
    {
        // Arrange.
        var (fixture, walk) = LandOnPlanet(3);
        fixture.State.X = 63;
        fixture.State.Y = 62;

        // Act.
        walk.Tick();

        // Assert: y wraps to 0, a multiple of 8, so x wraps too.
        fixture.State.Y.ShouldBe((byte)0);
        fixture.State.X.ShouldBe((byte)0);
    }

    [Fact]
    public void Touchdown_OnALandingTile_ParksTheRocketOnAPlanet()
    {
        // Arrange: the high bit of the tile is ignored (39ce).
        var (fixture, walk) = LandOnPlanet(3, fill: 0x88);
        walk.Tick();

        // Act.
        bool survived = walk.Touchdown();

        // Assert.
        survived.ShouldBeTrue();
        fixture.Record[0x33].ShouldBe((byte)1);
        fixture.Record[0x34].ShouldBe((byte)fixture.State.X);
        fixture.Record[0x35].ShouldBe((byte)fixture.State.Y);
    }

    [Fact]
    public void Touchdown_OnEarth_ClearsTheParkedRocket()
    {
        // Arrange.
        var (fixture, walk) = LandOnPlanet(3);
        fixture.State.Destination = 0;
        fixture.Record[0x33] = 1;

        // Act.
        bool survived = walk.Touchdown();

        // Assert.
        survived.ShouldBeTrue();
        fixture.Record[0x33].ShouldBe((byte)0);
    }

    [Fact]
    public void Touchdown_OnAnyOtherTile_IsDeath()
    {
        // Arrange.
        var (fixture, walk) = LandOnPlanet(3, fill: 0x0a);
        fixture.Record[0x1b] = 0x04;
        fixture.Record[0x22] = 0x12;

        // Act.
        bool survived = walk.Touchdown();

        // Assert.
        survived.ShouldBeFalse();
        fixture.Record[0x1b].ShouldBe((byte)0);
        fixture.Record[0x22].ShouldBe((byte)0);
    }
}
