using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutSessionTestsBase;

namespace WorldDomination.Ultima.One.DomainTests.Out.Dungeons.DungeonSightTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class SeenTests
{
    [Fact]
    public void Seen_GivenAnOpenCorridor_ShouldListOnlyTheCellsTheViewReaches()
    {
        // Arrange.
        var run = OpenRun();

        // Act.
        var seen = Seen(run);

        // Assert. Standing cell, five cells ahead, and the cell on each side of the first five: 1 + 5 + 5 + 5.
        var expected = new List<(int, int)> { (1, 1) };
        expected.AddRange(Enumerable.Range(2, 5).Select(y => (1, y)));
        expected.AddRange(Enumerable.Range(1, 5).Select(y => (0, y)));
        expected.AddRange(Enumerable.Range(1, 5).Select(y => (2, y)));
        seen.Keys.OrderBy(cell => cell).ShouldBe(expected.OrderBy(cell => cell));
    }

    [Fact]
    public void Seen_GivenAWallAhead_ShouldStopAtTheWall()
    {
        // Arrange.
        var run = OpenRun();
        run.Grid[1, 4] = DungeonCell.Wall;

        // Act.
        var seen = Seen(run);

        // Assert.
        seen.Keys.ShouldContain((1, 4));
        seen[(1, 4)].ShouldBe(DungeonMapFeature.Wall);
        seen.Keys.ShouldNotContain((1, 5));
        seen.Keys.ShouldNotContain((0, 4));
        seen.Count.ShouldBe(10);
    }

    [Fact]
    public void Seen_GivenAChestCoffinAndMonster_ShouldNeverStoreThemAsFeatures()
    {
        // Arrange.
        var run = OpenRun();
        run.Grid.SetItem((1, 2), DungeonLevel.Chest);
        run.Grid.SetItem((1, 3), DungeonLevel.Coffin);
        run.Grid.SetMonster((1, 4), 4);
        run.Grid.SetHits((1, 4), 9);

        // Act.
        var seen = Seen(run);

        // Assert. The cells with contents are floor; nothing about the contents is kept.
        seen[(1, 2)].ShouldBe(DungeonMapFeature.Open);
        seen[(1, 3)].ShouldBe(DungeonMapFeature.Open);
        seen[(1, 4)].ShouldBe(DungeonMapFeature.Open);
        seen.Keys.ShouldNotContain((1, 5)); // A visible monster stops the view like a wall.
        Enum.GetValues<DungeonMapFeature>().Select(feature => feature.ToString()).ShouldBe(["Unseen", "Open", "Wall", "Door", "LadderUp", "LadderDown", "SecretDoor", "FoundSecretDoor", "ForceField"]);
    }

    [Fact]
    public void Seen_GivenAForceField_ShouldRememberItAsTheViewDrawsIt()
    {
        // Arrange.
        var run = OpenRun();
        run.Grid[1, 3] = DungeonCell.Field;

        // Act.
        var seen = Seen(run);

        // Assert.
        seen[(1, 3)].ShouldBe(DungeonMapFeature.ForceField);
        seen.Keys.ShouldContain((1, 4)); // A field does not stop sight.
    }

    [Fact]
    public void Seen_GivenLadders_ShouldRememberThem()
    {
        // Arrange.
        var run = OpenRun();
        run.Grid[1, 1] = DungeonCell.LadderUp;
        run.Grid[1, 3] = DungeonCell.LadderDown;

        // Act.
        var seen = Seen(run);

        // Assert.
        seen[(1, 1)].ShouldBe(DungeonMapFeature.LadderUp);
        seen[(1, 3)].ShouldBe(DungeonMapFeature.LadderDown);
    }

    [Fact]
    public void Seen_GivenADoorWithASolidCellAhead_ShouldShowOnlyTheStandingCellAndTheCellAhead()
    {
        // Arrange. Standing in a doorway with a wall ahead: the near-wall view, with no side walls.
        var run = OpenRun();
        run.Grid[1, 1] = DungeonCell.Door;
        run.Grid[1, 2] = DungeonCell.Wall;

        // Act.
        var seen = Seen(run);

        // Assert.
        seen.Keys.OrderBy(cell => cell).ShouldBe([(1, 1), (1, 2)]);
        seen[(1, 1)].ShouldBe(DungeonMapFeature.Door);
    }

    [Fact]
    public void Seen_GivenADoorwayCorridor_ShouldLeaveOutTheStandingCellsSides()
    {
        // Arrange.
        var run = OpenRun();
        run.Grid[1, 1] = DungeonCell.Door;

        // Act.
        var seen = Seen(run);

        // Assert.
        seen.Keys.ShouldNotContain((0, 1));
        seen.Keys.ShouldNotContain((2, 1));
        seen.Keys.ShouldContain((0, 2));
        seen.Keys.ShouldContain((2, 2));
    }

    [Fact]
    public void Seen_GivenAMonsterAheadOnOpenFloor_ShouldAlsoMarkTheCellsBesideIt()
    {
        // Arrange. OUT 4420 flanks a visible monster one segment deeper.
        var run = OpenRun();
        run.Grid.SetMonster((1, 3), 4);

        // Act.
        var seen = Seen(run);

        // Assert.
        seen.Keys.ShouldContain((0, 3));
        seen.Keys.ShouldContain((2, 3));
        seen.Keys.ShouldNotContain((1, 4));
    }

    [Fact]
    public void Seen_GivenEveryCellAndFacingOfAWalkedLevel_ShouldStayInsideTheGrid()
    {
        // Arrange. A snake through all 81 floor cells, with ladders scattered about.
        var run = OpenRun();
        for (int x = 1; x <= 9; x++)
        {
            for (int y = 1; y <= 9; y++)
            {
                run.Grid[x, y] = (x * y) % 5 == 0 ? DungeonCell.LadderDown : DungeonCell.Open;
            }
        }

        var directions = new (int X, int Y)[] { (-1, 0), (1, 0), (0, -1), (0, 1) };
        var cells = new List<(int X, int Y, DungeonMapFeature Feature)>();
        int visited = 0;

        // Act.
        for (int y = 1; y <= 9; y++)
        {
            var along = y % 2 == 1 ? (1, 0) : (-1, 0);
            for (int step = 0; step < 9; step++)
            {
                foreach (var direction in directions)
                {
                    run.Turn(direction);
                    cells.AddRange(DungeonSight.Seen(run));
                }

                visited++;
                run.Turn(along);
                _ = step < 8 && run.Forward();
            }

            run.Turn((0, 1));
            _ = run.Forward();
        }

        // Assert.
        visited.ShouldBe(81);
        cells.ShouldNotBeEmpty();
        cells.ShouldAllBe(cell => DungeonMap.InGrid(cell.X, cell.Y));
    }
}
