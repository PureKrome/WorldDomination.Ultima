using static WorldDomination.Ultima.Two.DomainTests.Idle.MapViewCellsTests.MapViewCellsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Idle.MapViewCellsTests;

public sealed class ResetTests
{
    [Fact]
    public void Reset_GivenADraw_ShouldMakeTheNextRedrawDrawEverything()
    {
        // Arrange.
        var cells = new MapViewCells();
        var animation = new TileAnimation();
        cells.Redraw(View(), animation);

        // Act.
        cells.Reset();

        // Assert.
        cells.Value(0).ShouldBe(MapViewCells.NotDrawn);
        cells.Redraw(View(), animation).ShouldBe(MapViewCells.Count);
    }
}
