using static WorldDomination.Ultima.Two.DomainTests.Space.LandingWalkTests.LandingWalkFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.LandingWalkTests;

public sealed class TouchdownTests
{
    [Fact]
    public void Touchdown_GivenALandingTile_ShouldParkTheRocketOnAPlanet()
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
    public void Touchdown_GivenEarth_ShouldClearTheParkedRocket()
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
    public void Touchdown_GivenAnyOtherTile_ShouldBeDeath()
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
