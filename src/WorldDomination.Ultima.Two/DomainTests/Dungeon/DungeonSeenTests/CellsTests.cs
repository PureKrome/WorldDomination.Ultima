namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonSeenTests;

public sealed class CellsTests
{
    [Fact]
    public void Cells_GivenAnOpenCorridor_ShouldShowEachDepthWithItsSides()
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
    public void Cells_GivenAWall_ShouldStopTheViewAndShowTheWallItself()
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
    public void Cells_GivenADoorInTheCellTheViewStartsIn_ShouldLookThroughItButNotADoorFartherOn()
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
    public void Cells_GivenStandingInADoor_ShouldShowTheCellsEitherSideButASecretDoorStillStopsTheView(byte door)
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
    public void Cells_GivenAHiddenDoor_ShouldTreatItAsAWall()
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
    public void Cells_GivenTheWallPastTheEastEdge_ShouldBeItsOwnPlaceNotTheWestWallOfTheNextRow()
    {
        // Arrange: facing east from (14, 5) in an open level: the view runs to x = 15, 16 and 17.
        var cells = DungeonSeen.Cells(DungeonMap.Empty, new DungeonViewpoint(0, 14, 5, 1, 0));

        // Assert: x = 16 is column 16 of row 5, and the west wall of row 6 is not in the view.
        cells.ShouldContain((16, 5));
        cells.ShouldNotContain((0, 6));
    }

    [Fact]
    public void Cells_GivenAViewPastTheEdge_ShouldUseTheCellTheRendererReads()
    {
        // Arrange: facing west from (1, 0): the cells at x = -1 and beyond alias others, as DungeonMap.CellAt does.
        var cells = DungeonSeen.Cells(DungeonMap.Empty, new DungeonViewpoint(0, 1, 0, -1, 0));

        // Assert: every cell is a cell of the 16 x 16 level.
        cells.All(cell => cell.X is >= 0 and < 16 && cell.Y is >= 0 and < 16).ShouldBeTrue();
        cells.ShouldContain((1, 0));
    }
}
