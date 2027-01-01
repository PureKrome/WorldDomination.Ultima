using static WorldDomination.Ultima.Two.DomainTests.Space.PlaneFlightTests.PlaneFlightFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.PlaneFlightTests;

/// <summary>The plane half of <c>L</c>, worked out by hand from the listing (<c>39fa-3b8f</c>) on synthetic maps.</summary>
public sealed class DrawnCellsTests
{
    // Tiles 0x00, 0x08 and 0x5c have the view values 0 (water), 4 and 0x2e (the force field).
    [Theory]
    [InlineData(0x00, 1)]
    [InlineData(0x08, 1)]
    [InlineData(0x5c, 200)]
    public void DrawnCells_GivenOneTerrain_ShouldBeThePlaneAndAnyForceField(byte tile, int expected)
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
    public void DrawnCells_GivenOneOddCellInView_ShouldCountItsOldAndNewPlace()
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
