namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSectorGridTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenAWordSeedAndTheDosDrawOrder_ShouldProduceTheExpectedFeaturesAndBerths()
    {
        // Act.
        var grid = new SpaceSectorGrid(0);
        var wrappedSeed = new SpaceSectorGrid(16384);

        // Assert.
        var first = grid[(0, 0)];
        first.Enemies.ShouldBe(2);
        first.Station.ShouldBe((106, 51));
        first.Ships[0].ShouldBe(new SpaceStationShip(0, new(89, 52, SpaceHeading.Right), 1000, 1000));
        first.Ships[1].ShouldBe(new SpaceStationShip(2, new(124, 52, SpaceHeading.Left), 2500, 5000));
        first.Ships[2].ShouldBeNull();
        first.Ships[3].ShouldBeNull();
        wrappedSeed[(0, 0)].Hazard.ShouldBe((103, 54));
        wrappedSeed[(2, 3)].Station.ShouldBe((151, 88));
        grid[SpaceSectorGrid.Home].Hazard.ShouldBe((140, 70));
        grid[SpaceSectorGrid.Home].Station.ShouldBe((200, 100));
        grid[SpaceSectorGrid.Home].Enemies.ShouldBe(0);
    }
}
