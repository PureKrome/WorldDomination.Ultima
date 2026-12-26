using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

// U2-H3 (#268): what the explored-cell memory is fed with.
public sealed class ExploredMapsTests
{
    [Fact]
    public void MarkAllWorldCellsSeen_MarksEveryCellOfThatEraOnly_AndSurvivesTheFile()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("AVATAR");

        // Act.
        bool first = sidecar.MarkAllWorldCellsSeen(1);
        bool again = sidecar.MarkAllWorldCellsSeen(1);
        PlayerSidecar.Parse(sidecar.ToUtf8(), "AVATAR", out var loaded).ShouldBe(SidecarStatus.Usable);

        // Assert.
        first.ShouldBeTrue();
        again.ShouldBeFalse();
        loaded!.IsWorldCellSeen(1, 0, 0).ShouldBeTrue();
        loaded.IsWorldCellSeen(1, 63, 63).ShouldBeTrue();
        loaded.IsWorldCellSeen(0, 5, 5).ShouldBeFalse();
        Enumerable.Range(0, 4096).ShouldAllBe(i => loaded.IsWorldCellSeen(1, i % 64, i / 64));
    }

    [Fact]
    public void MarkAllWorldCellsSeen_AfterSomeCellsWereSeen_ChangesTheRest()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("AVATAR");
        sidecar.MarkWorldCellSeen(0, 3, 3);

        // Act and assert.
        sidecar.MarkAllWorldCellsSeen(0).ShouldBeTrue();
        sidecar.IsWorldCellSeen(0, 40, 40).ShouldBeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void MarkAllWorldCellsSeen_AnEraOutsideTheFive_ChangesNothing(int era)
    {
        PlayerSidecar.Create("AVATAR").MarkAllWorldCellsSeen(era).ShouldBeFalse();
    }

    [Fact]
    public void MapCells_AreKeptPerMapAndLevel()
    {
        // Arrange.
        var sidecar = PlayerSidecar.Create("AVATAR");
        sidecar.MarkMapCellSeen(21, 0, 1, 2);
        sidecar.MarkMapCellSeen(21, 7, 15, 15);
        PlayerSidecar.Parse(sidecar.ToUtf8(), "AVATAR", out var loaded).ShouldBe(SidecarStatus.Usable);

        // Assert.
        loaded!.IsMapCellSeen(21, 0, 1, 2).ShouldBeTrue();
        loaded.IsMapCellSeen(21, 7, 15, 15).ShouldBeTrue();
        loaded.IsMapCellSeen(21, 1, 1, 2).ShouldBeFalse();
        loaded.IsMapCellSeen(20, 0, 1, 2).ShouldBeFalse();
    }

    [Fact]
    public void WorldViewport_OnTheWorldMap_WrapsAroundTheEdges()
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
    public void WorldViewport_WithoutWrap_LeavesOutTheCellsOutsideTheMap()
    {
        // Act.
        var cells = WorldViewport.Cells(0, 0, wrap: false).ToList();

        // Assert: columns 0 to 10 and rows 0 to 4 are on the map.
        cells.Count.ShouldBe(11 * 5);
        cells.ShouldAllBe(cell => cell.X <= 10 && cell.Y <= 4);
    }

    [Fact]
    public void DungeonSeen_OpenCorridor_ShowsEachDepthWithItsSides()
    {
        // Arrange: all open, the player at (2, 5) facing east.
        var view = new DungeonViewpoint(0, 2, 5, 1, 0);

        // Act.
        var cells = DungeonSeen.Cells(DungeonMap.Empty, view);

        // Assert: seven depths of three cells.
        cells.Count.ShouldBe(21);
        cells.ShouldContain((2, 5));
        cells.ShouldContain((8, 5));
        cells.ShouldContain((8, 6));
        cells.ShouldContain((8, 4));
        cells.ShouldNotContain((9, 5));
    }

    [Fact]
    public void DungeonSeen_AWall_StopsTheViewAndShowsTheWallItself()
    {
        // Arrange: a wall three cells ahead.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 5, DungeonCell.Solid);

        // Act.
        var cells = DungeonSeen.Cells(map, new DungeonViewpoint(0, 2, 5, 1, 0));

        // Assert.
        cells.ShouldContain((5, 5));
        cells.ShouldNotContain((6, 5));
        cells.ShouldNotContain((5, 4));
        cells.ShouldContain((4, 4));
    }

    [Fact]
    public void DungeonSeen_ADoorInTheCellTheViewStartsIn_IsLookedThrough_ADoorFartherOnIsNot()
    {
        // Arrange: a door under the player, and another two cells on.
        var map = DungeonMap.Empty;
        map.SetCell(0, 2, 5, DungeonCell.Solid | DungeonCell.Door);
        map.SetCell(0, 4, 5, DungeonCell.Solid | DungeonCell.Door);

        // Act.
        var cells = DungeonSeen.Cells(map, new DungeonViewpoint(0, 2, 5, 1, 0));

        // Assert.
        cells.ShouldContain((3, 5));
        cells.ShouldContain((4, 5));
        cells.ShouldNotContain((5, 5));
    }

    [Theory]
    [InlineData((byte)(DungeonCell.Solid | DungeonCell.Door))]
    [InlineData((byte)(DungeonCell.Solid | DungeonCell.Door | DungeonCell.Hidden))]
    public void DungeonSeen_StandingInADoor_ShowsTheCellsEitherSide_ButASecretDoorStillStopsTheView(byte door)
    {
        // Arrange: the player at (2, 5) facing east, in a door.
        var map = DungeonMap.Empty;
        map.SetCell(0, 2, 5, door);

        // Act.
        var cells = DungeonSeen.Cells(map, new DungeonViewpoint(0, 2, 5, 1, 0));

        // Assert.
        cells.ShouldContain((2, 4));
        cells.ShouldContain((2, 6));
        cells.Contains((4, 5)).ShouldBe((door & DungeonCell.Hidden) == 0);
    }

    [Fact]
    public void DungeonSeen_AHiddenDoor_IsAWall()
    {
        // Arrange.
        var map = DungeonMap.Empty;
        map.SetCell(0, 3, 5, DungeonCell.Solid | DungeonCell.Door | DungeonCell.Hidden);

        // Act.
        var cells = DungeonSeen.Cells(map, new DungeonViewpoint(0, 2, 5, 1, 0));

        // Assert.
        cells.ShouldContain((3, 5));
        cells.ShouldNotContain((4, 5));
    }

    [Fact]
    public void DungeonSeen_TheWallPastTheEastEdge_IsItsOwnPlace_NotTheWestWallOfTheNextRow()
    {
        // Arrange: facing east from (14, 5) in an open level: the view runs to x = 15, 16 and 17.
        var cells = DungeonSeen.Cells(DungeonMap.Empty, new DungeonViewpoint(0, 14, 5, 1, 0));

        // Assert: x = 16 is column 16 of row 5, and the west wall of row 6 is not in the view.
        cells.ShouldContain((16, 5));
        cells.ShouldNotContain((0, 6));
    }

    [Fact]
    public void DungeonSeen_PastTheEdge_UsesTheCellTheRendererReads()
    {
        // Arrange: facing west from (1, 0): the cells at x = -1 and beyond alias others, as DungeonMap.CellAt does.
        var cells = DungeonSeen.Cells(DungeonMap.Empty, new DungeonViewpoint(0, 1, 0, -1, 0));

        // Assert: every cell is a cell of the 16 x 16 level.
        cells.All(cell => cell.X is >= 0 and < 16 && cell.Y is >= 0 and < 16).ShouldBeTrue();
        cells.ShouldContain((1, 0));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(15, 15)]
    [InlineData(40, 63)]
    [InlineData(63, 20)]
    public void Locate_AnyDungeonCoordinate_IsACellOfTheSixteenBySixteenLevel(byte x, byte y)
    {
        // Act
        var (column, row) = DungeonSeen.Locate(x, y);

        // Assert: the map overlay draws the player where the seen cells are stored.
        column.ShouldBeInRange(0, 15);
        row.ShouldBeInRange(0, 15);
    }
}
