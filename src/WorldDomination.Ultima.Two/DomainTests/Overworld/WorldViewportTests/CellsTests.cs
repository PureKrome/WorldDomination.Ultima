namespace WorldDomination.Ultima.Two.DomainTests.Overworld.WorldViewportTests;

public sealed class CellsTests
{
    [Fact]
    public void Cells_GivenTheWorldMapAndWrap_ShouldWrapAroundTheEdges()
    {
        // Act: the view starts 9 columns and 5 rows before the player, so at (0, 0) it starts at (55, 59).
        var cells = WorldViewport.Cells(0, 0, wrap: true).ToList();

        // Assert.
        cells.Count.ShouldBe(OverworldState.ViewColumns * OverworldState.ViewRows);
        cells.ShouldContain((55, 59));
        cells.ShouldContain((0, 0));
        cells.ShouldContain((10, 4));
        cells.All(cell => cell.X is >= 0 and < 64 && cell.Y is >= 0 and < 64).ShouldBeTrue();
    }

    [Fact]
    public void Cells_GivenNoWrap_ShouldLeaveOutTheCellsOutsideTheMap()
    {
        // Act.
        var cells = WorldViewport.Cells(0, 0, wrap: false).ToList();

        // Assert: columns 0 to 10 and rows 0 to 4 are on the map.
        cells.Count.ShouldBe(11 * 5);
        cells.ShouldAllBe(cell => cell.X <= 10 && cell.Y <= 4);
    }
}
