using System.Text.Json.Nodes;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.DomainTests.SyntheticParity;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>The dungeon map recorder (#164, enhancements 6): what a drawn view marks, what it never stores, and how the map persists.</summary>
public sealed class DungeonMapTests : IDisposable
{
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-dungeon-map-");

    public void Dispose() => _scratch.Delete(recursive: true);

    // A synthetic level: the whole 9 x 9 floor open and empty inside the outer wall, the player at (1,1) facing south.
    private static DungeonRun OpenRun()
    {
        var run = new DungeonRun((48, 11), 0, DungeonDataFixture.Clock);
        for (int x = 1; x <= 9; x++)
        {
            for (int y = 1; y <= 9; y++)
            {
                run.Grid[x, y] = DungeonCell.Open;
                run.Grid.SetMonster((x, y), DungeonLevel.Empty);
                run.Grid.SetItem((x, y), 0);
            }
        }

        return run;
    }

    private static Dictionary<(int X, int Y), DungeonMapFeature> Seen(DungeonRun run) =>
        DungeonSight.Seen(run).ToDictionary(cell => (cell.X, cell.Y), cell => cell.Feature);

    [Fact]
    public void Seen_OpenCorridor_ListsOnlyTheCellsTheViewReaches()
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
    public void Seen_WallAhead_StopsAtTheWall()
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
    public void Seen_ChestCoffinAndMonster_AreNeverStoredAsFeatures()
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
    public void Seen_ForceField_IsRememberedAsTheViewDrawsIt()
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
    public void Seen_Ladders_AreRemembered()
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
    public void Seen_DoorSolidAhead_ShowsOnlyTheStandingCellAndTheCellAhead()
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
    public void Seen_DoorwayCorridor_LeavesOutTheStandingCellsSides()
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
    public void Seen_MonsterAheadOnOpenFloor_AlsoMarksTheCellsBesideIt()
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
    public void Seen_EveryCellAndFacingOfAWalkedLevel_StaysInsideTheGrid()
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


    [Fact]
    public void Mark_SecretDoor_IsHiddenUntilFoundAndHiddenAgainWhenTheLevelHidesIt()
    {
        // Arrange. The level is generated again on every visit, so the secret door is hidden again the second time.
        var book = new DungeonMapBook();
        var run = OpenRun();
        run.Grid[2, 1] = DungeonCell.SecretDoor;
        run.Turn((1, 0));
        _ = book.Record(48, 11, 1, DungeonSight.Seen(run));
        var before = book.Maps[0].At(2, 1);

        // Act.
        bool found = run.Search();
        _ = book.Record(48, 11, 1, DungeonSight.Seen(run));
        var after = book.Maps[0].At(2, 1);
        var second = OpenRun();
        second.Grid[2, 1] = DungeonCell.SecretDoor;
        second.Turn((1, 0));
        _ = book.Record(48, 11, 1, DungeonSight.Seen(second));

        // Assert.
        found.ShouldBeTrue();
        before.ShouldBe(DungeonMapFeature.SecretDoor);
        after.ShouldBe(DungeonMapFeature.FoundSecretDoor);
        book.Maps[0].At(2, 1).ShouldBe(DungeonMapFeature.SecretDoor); // The next visit hides it again (#183).
    }

    [Fact]
    public void Mark_MapsFromBeforeSecretDoorsWereStored_UpgradeOnTheNextSighting()
    {
        // Arrange. An older map held a found secret door as a door and an unfound one as a wall.
        var map = new DungeonMapBook();
        _ = map.Record(48, 11, 1, [(2, 1, DungeonMapFeature.Door), (3, 1, DungeonMapFeature.Wall)]);

        // Act. The level is generated again, so both are hidden secret doors when seen now.
        _ = map.Record(48, 11, 1, [(2, 1, DungeonMapFeature.SecretDoor), (3, 1, DungeonMapFeature.SecretDoor)]);

        // Assert. Both are hidden: the old door was found on an earlier visit, and the game hid it again (#183).
        map.Maps[0].At(2, 1).ShouldBe(DungeonMapFeature.SecretDoor);
        map.Maps[0].At(3, 1).ShouldBe(DungeonMapFeature.SecretDoor);
    }

    [Fact]
    public void ToUtf8_Parse_SecretDoorsRoundTripAsLowerAndUpperS()
    {
        // Arrange.
        var identity = new SlotIdentity("QA Walker", 7);
        var sidecar = SlotSidecar.Create(identity);
        _ = sidecar.RecordDungeonCells(48, 11, 2, [(2, 1, DungeonMapFeature.SecretDoor), (3, 1, DungeonMapFeature.SecretDoor), (3, 1, DungeonMapFeature.Door)]);

        // Act.
        byte[] bytes = sidecar.ToUtf8();
        _ = SlotSidecar.Parse(bytes, identity, out var reloaded);

        // Assert.
        string text = System.Text.Encoding.UTF8.GetString(bytes);
        text.ShouldContain("??sS");
        var map = reloaded!.DungeonMaps.ShouldHaveSingleItem();
        map.At(2, 1).ShouldBe(DungeonMapFeature.SecretDoor);
        map.At(3, 1).ShouldBe(DungeonMapFeature.FoundSecretDoor);
    }

    [Theory]
    [InlineData(1, "Skeleton")]
    [InlineData(11, "Mimic")]
    [InlineData(24, "Balron")]
    public void DungeonMonsterName_IsTheNameTheGamePrints(int type, string name) =>
        OutSession.DungeonMonsterName(type).ShouldBe(name);

    [Fact]
    public void DungeonMonsters_InADungeon_ListsEachMonsterWithItsCellAndType()
    {
        // Arrange.
        var (session, _, _) = StartInDungeon();

        // Act.
        var monsters = session.DungeonMonsters;

        // Assert. Every listed monster is inside the grid with a type from the name table.
        monsters.ShouldAllBe(monster => monster.X >= 0 && monster.X < DungeonMap.Size && monster.Y >= 0 && monster.Y < DungeonMap.Size);
        monsters.ShouldAllBe(monster => monster.Type >= 0 && monster.Type < 25);
    }

    [Fact]
    public void Record_ASecondLevel_IsKeptApartAndTheLatestMovesToTheEnd()
    {
        // Arrange.
        var book = new DungeonMapBook();
        var run = OpenRun();

        // Act.
        bool first = book.Record(48, 11, 1, DungeonSight.Seen(run));
        bool second = book.Record(48, 11, 2, DungeonSight.Seen(run));
        bool other = book.Record(10, 20, 1, DungeonSight.Seen(run));
        bool revisit = book.Record(48, 11, 1, DungeonSight.Seen(run));
        bool repeat = book.Record(48, 11, 1, DungeonSight.Seen(run));

        // Assert.
        (first, second, other, revisit, repeat).ShouldBe((true, true, true, true, false));
        book.Maps.Select(map => (map.EntranceX, map.EntranceY, map.Level)).ShouldBe([(48, 11, 2), (10, 20, 1), (48, 11, 1)]);
    }

    [Fact]
    public void ToUtf8_Parse_RoundTripsTheMapsAndKeepsOtherSections()
    {
        // Arrange.
        var identity = new SlotIdentity("QA Walker", 7);
        var sidecar = SlotSidecar.Create(identity);
        var run = OpenRun();
        run.Grid[2, 1] = DungeonCell.Door;
        run.Grid[1, 1] = DungeonCell.LadderUp;
        _ = sidecar.RecordDungeonCells(48, 11, 3, DungeonSight.Seen(run));
        sidecar.AddQuestHistory(new(1, QuestReward.Strength, 3, 5));

        // Act.
        byte[] bytes = sidecar.ToUtf8();
        var status = SlotSidecar.Parse(bytes, identity, out var reloaded);

        // Assert.
        status.ShouldBe(SidecarStatus.Usable);
        var map = reloaded!.DungeonMaps.ShouldHaveSingleItem();
        (map.EntranceX, map.EntranceY, map.Level).ShouldBe((48, 11, 3));
        map.At(1, 1).ShouldBe(DungeonMapFeature.LadderUp);
        map.At(2, 1).ShouldBe(DungeonMapFeature.Door);
        map.At(5, 5).ShouldBe(DungeonMapFeature.Unseen);
        map.SeenCount.ShouldBe(sidecar.DungeonMaps[0].SeenCount);
        reloaded.QuestHistory.Count.ShouldBe(1);
        reloaded.ToUtf8().ShouldBe(bytes);
    }

    [Fact]
    public void Parse_MapEntriesThisBuildCannotRead_AreKeptOnRewrite()
    {
        // Arrange.
        var identity = new SlotIdentity("QA Walker", 7);
        string json = """
            {
              "schemaVersion": 1,
              "identity": { "name": "QA Walker", "seed": 7 },
              "dungeonMaps": [ { "x": 1, "y": 2, "level": 99, "rows": [] }, "text" ]
            }
            """;

        // Act.
        var status = SlotSidecar.Parse(System.Text.Encoding.UTF8.GetBytes(json), identity, out var sidecar);
        var written = JsonNode.Parse(sidecar!.ToUtf8())!["dungeonMaps"]!.AsArray();

        // Assert.
        status.ShouldBe(SidecarStatus.Usable);
        sidecar.DungeonMaps.ShouldBeEmpty();
        written.Count.ShouldBe(2);
    }

    [Fact]
    public void Parse_MapSectionThatIsNotAList_IsUnreadable()
    {
        // Arrange.
        string json = """{ "schemaVersion": 1, "identity": { "name": "QA Walker", "seed": 7 }, "dungeonMaps": 5 }""";

        // Act.
        var status = SlotSidecar.Parse(System.Text.Encoding.UTF8.GetBytes(json), new SlotIdentity("QA Walker", 7), out var sidecar);

        // Assert.
        status.ShouldBe(SidecarStatus.Unreadable);
        sidecar.ShouldBeNull();
    }

    [Theory]
    [InlineData("""{ "x": 1, "y": 2, "level": 1, "rows": [ "?", "?", "?", "?", "?", "?", "?", "?", "?", "?", "?" ] }""")]
    [InlineData("""{ "x": 1, "y": 2, "level": 1, "rows": [ "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "???????????", "??????????Z" ] }""")]
    [InlineData("""{ "x": 1, "y": 2, "level": 1 }""")]
    [InlineData("""{ "x": "one", "y": 2, "level": 1, "rows": [] }""")]
    [InlineData("""{ "x": 1, "y": 2, "level": 1, "rows": [ 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 ] }""")]
    public void Parse_MalformedMap_IsSkippedNotInvented(string entry)
    {
        // Arrange.
        string json = $$"""{ "schemaVersion": 1, "identity": { "name": "QA Walker", "seed": 7 }, "dungeonMaps": [ {{entry}} ] }""";

        // Act.
        var status = SlotSidecar.Parse(System.Text.Encoding.UTF8.GetBytes(json), new SlotIdentity("QA Walker", 7), out var sidecar);

        // Assert.
        status.ShouldBe(SidecarStatus.Usable);
        sidecar!.DungeonMaps.ShouldBeEmpty();
    }

    [Fact]
    public void Parse_TheSameLevelTwice_KeepsTheFirstAndTheDuplicateAsIs()
    {
        // Arrange.
        string rows = string.Join(", ", Enumerable.Repeat("\"???????????\"", 11));
        string entry = $$"""{ "x": 1, "y": 2, "level": 4, "rows": [ {{rows}} ] }""";
        string json = $$"""{ "schemaVersion": 1, "identity": { "name": "QA Walker", "seed": 7 }, "dungeonMaps": [ {{entry}}, {{entry}} ] }""";

        // Act.
        _ = SlotSidecar.Parse(System.Text.Encoding.UTF8.GetBytes(json), new SlotIdentity("QA Walker", 7), out var sidecar);

        // Assert.
        sidecar!.DungeonMaps.Count.ShouldBe(1);
        JsonNode.Parse(sidecar.ToUtf8())!["dungeonMaps"]!.AsArray().Count.ShouldBe(2);
    }

    [Fact]
    public void EnterDungeon_RecordsTheDrawnViewWhateverTheSetting()
    {
        // Arrange.
        var (session, _, _) = StartInDungeon();

        // Act.
        var map = session.DungeonMaps.ShouldHaveSingleItem();

        // Assert.
        (map.EntranceX, map.EntranceY, map.Level).ShouldBe((48, 11, 1));
        map.At(1, 1).ShouldBe(DungeonMapFeature.LadderUp);
        map.SeenCount.ShouldBeGreaterThan(5);
        map.At(9, 9).ShouldBe(DungeonMapFeature.Unseen);
    }

    [Fact]
    public void DrawView_AfterRecording_IsUnchangedByReadingTheMaps()
    {
        // Arrange.
        var (session, _, _) = StartInDungeon();
        byte[] first = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        byte[] second = new byte[first.Length];

        // Act.
        session.DrawView(first);
        _ = session.DungeonMaps;
        session.DrawView(second);

        // Assert.
        second.ShouldBe(first);
        session.Turns.ShouldBe(PlayerRecordFixture.Turns + 1);
    }

    [Fact]
    public void Turning_AddsCellsAndSurvivesLeavingAndEnteringAgain()
    {
        // Arrange.
        var (session, _, _) = StartInDungeon();
        int atEntry = session.DungeonMaps[0].SeenCount;

        // Act.
        _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        int turned = session.DungeonMaps[0].SeenCount;
        ReturnToTheLadder(session);
        var exit = session.NavigateDungeon(DungeonCommand.Climb);
        _ = session.EnterDungeon();
        var again = session.DungeonMaps.ShouldHaveSingleItem();

        // Assert.
        turned.ShouldBeGreaterThan(atEntry);
        exit.ShouldBe(DungeonCommandResult.Exited);
        again.SeenCount.ShouldBeGreaterThanOrEqualTo(turned);
    }

    [Fact]
    public void FoundSecretDoor_LeavingTheDungeonAndComingBack_IsHiddenAgainUntilSearchedFor()
    {
        // Arrange. A secret door right ahead of the player on the entry level.
        var (session, _, _) = StartInDungeon();
        var run = session.ActiveDungeon.ShouldNotBeNull();
        var (dx, dy) = DungeonRun.Delta(run.Facing);
        var door = (X: run.Position.X + dx, Y: run.Position.Y + dy);
        run.Grid[door.X, door.Y] = DungeonCell.SecretDoor;
        _ = session.NavigateDungeon(DungeonCommand.Pass);
        var seen = session.DungeonMaps[0].At(door.X, door.Y);

        // Act.
        _ = session.NavigateDungeon(DungeonCommand.Search);
        var found = session.DungeonMaps[0].At(door.X, door.Y);
        ReturnToTheLadder(session);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        var afterLeaving = session.DungeonMaps[0].At(door.X, door.Y);

        // Assert. Seen hidden, found with I, hidden again as soon as the level is left.
        seen.ShouldBe(DungeonMapFeature.SecretDoor);
        found.ShouldBe(DungeonMapFeature.FoundSecretDoor);
        afterLeaving.ShouldBe(DungeonMapFeature.SecretDoor);
    }

    [Fact]
    public void FoundSecretDoor_ALevelGeneratedAgain_HidesTheFoundOnes()
    {
        // Arrange. A found secret door on the map, then a fresh visit (a new grid).
        var (session, _, _) = StartInDungeon();
        var run = session.ActiveDungeon.ShouldNotBeNull();
        var (dx, dy) = DungeonRun.Delta(run.Facing);
        var door = (X: run.Position.X + dx, Y: run.Position.Y + dy);
        run.Grid[door.X, door.Y] = DungeonCell.SecretDoor;
        _ = session.NavigateDungeon(DungeonCommand.Pass);
        _ = session.NavigateDungeon(DungeonCommand.Search);
        var found = session.DungeonMaps[0].At(door.X, door.Y);

        // Act. Out and back in: the level is generated again, here without the door in view.
        ReturnToTheLadder(session);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        _ = session.EnterDungeon();
        var again = session.DungeonMaps[0].At(door.X, door.Y);

        // Assert.
        found.ShouldBe(DungeonMapFeature.FoundSecretDoor);
        again.ShouldNotBe(DungeonMapFeature.FoundSecretDoor); // The planted door is not in the generated level, so the cell shows what is there now; leaving pins the hidden value.
    }

    [Fact]
    public void Save_ThenStartAgain_ReloadsTheSameMap()
    {
        // Arrange.
        var (session, storage, handoff) = StartInDungeon();
        _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        _ = session.NavigateDungeon(DungeonCommand.TurnAround);
        ReturnToTheLadder(session);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        var inMemory = session.DungeonMaps.ShouldHaveSingleItem();

        // Act.
        string? problem = session.Save();
        var reloaded = OutSession.Start(handoff, storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);
        var map = reloaded.DungeonMaps.ShouldHaveSingleItem();

        // Assert.
        problem.ShouldBeNull();
        (map.EntranceX, map.EntranceY, map.Level).ShouldBe((inMemory.EntranceX, inMemory.EntranceY, inMemory.Level));
        for (int y = 0; y < DungeonMap.Size; y++)
        {
            for (int x = 0; x < DungeonMap.Size; x++)
            {
                map.At(x, y).ShouldBe(inMemory.At(x, y));
            }
        }
    }

    [Fact]
    public void Start_WithNoSidecar_HasNoMapsUntilAViewIsDrawn()
    {
        // Arrange.
        var storage = Storage();
        File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(1)), DungeonDataFixture.Player());

        // Act.
        var session = OutSession.Start(new OutHandoff(VideoAdapter.Ega, 1), storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);

        // Assert.
        session.DungeonMaps.ShouldBeEmpty();
    }

    [Fact]
    public void ForceField_CreatedThenTheDungeonLeftAndEntered_IsGoneFromTheMap()
    {
        // Arrange. A field right ahead of the entry (the cell south of it is always open in the layout), as Create makes one.
        var (session, _, _) = StartInDungeon();
        var run = session.ActiveDungeon.ShouldNotBeNull();
        run.Grid[1, 2] = DungeonCell.Field;
        _ = session.NavigateDungeon(DungeonCommand.Pass);
        var created = session.DungeonMaps[0].At(1, 2);

        // Act. Out and back in: level 1 is generated again, without the field.
        ReturnToTheLadder(session);
        _ = session.NavigateDungeon(DungeonCommand.Climb);
        _ = session.EnterDungeon();

        // Assert (#187).
        created.ShouldBe(DungeonMapFeature.ForceField);
        session.DungeonMaps[0].At(1, 2).ShouldBe(DungeonMapFeature.Open);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeepLevelChanges_FoundSecretDoorAcrossALadder_FollowsTheOption(bool keep)
    {
        var expected = keep ? DungeonCell.Door : DungeonCell.SecretDoor;

        // Arrange. A secret door of the layout counted as found, then down a ladder and back up.
        var (session, _, _) = StartInDungeon();
        session.KeepLevelChanges = keep;
        var run = session.ActiveDungeon.ShouldNotBeNull();
        var secret = Enumerable.Range(1, 9).SelectMany(x => Enumerable.Range(1, 9).Select(y => (X: x, Y: y)))
            .First(cell => run.Grid[cell.X, cell.Y] == DungeonCell.SecretDoor);
        run.Grid[secret.X, secret.Y] = DungeonCell.Door;
        run.Grid[1, 1] = DungeonCell.LadderDown;

        // Act.
        var down = session.NavigateDungeon(DungeonCommand.Climb);
        run.Grid[run.Position.X, run.Position.Y] = DungeonCell.LadderUp;
        var up = session.NavigateDungeon(DungeonCommand.Climb);

        // Assert.
        down.ShouldBe(DungeonCommandResult.Descended);
        up.ShouldBe(DungeonCommandResult.Ascended);
        run.Grid[secret.X, secret.Y].ShouldBe(expected);
    }

    // K works only facing north or south.
    private static void ReturnToTheLadder(OutSession session)
    {
        if (session.DungeonFacing is OutDirection.East or OutDirection.West)
        {
            _ = session.NavigateDungeon(DungeonCommand.TurnLeft);
        }
    }

    private PlayerSlotStorage Storage()
    {
        string saves = Directory.CreateDirectory(Path.Combine(_scratch.FullName, "Saves")).FullName;
        string install = Directory.CreateDirectory(Path.Combine(_scratch.FullName, "Install")).FullName;
        return new(saves, install);
    }

    private (OutSession Session, PlayerSlotStorage Storage, OutHandoff Handoff) StartInDungeon()
    {
        var storage = Storage();
        File.WriteAllBytes(Path.Combine(storage.ActiveDirectory, SaveSlot.FileName(1)), DungeonDataFixture.Player());
        var handoff = new OutHandoff(VideoAdapter.Ega, 1);
        var session = OutSession.Start(handoff, storage, (file, _) => DungeonDataFixture.ReadAsset(file), DungeonDataFixture.Clock);
        _ = session.EnterDungeon();
        return (session, storage, handoff);
    }
}
