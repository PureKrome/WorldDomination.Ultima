using static WorldDomination.Ultima.Two.DomainTests.Space.LandingWalkTests.LandingWalkFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.LandingWalkTests;

public sealed class BeginTests
{
    [Fact]
    public void Begin_GivenThePlanetMap_ShouldLoadItAndStartAtTheCorner()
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
    public void Begin_GivenTheMapIsMissing_ShouldReportTheFile()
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
}
