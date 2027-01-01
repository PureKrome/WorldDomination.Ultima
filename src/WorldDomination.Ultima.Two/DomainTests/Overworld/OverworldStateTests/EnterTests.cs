using static WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests.EnterFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

/// <summary>No PLAYER file ever says "inside a tower or dungeon" (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Saving").</summary>
public sealed class EnterTests
{
    [Theory]
    [InlineData(7, 4, 0x20)]
    [InlineData(9, 5, 0x10)]
    public void Enter_GivenATowerOrDungeonThenLeaving_ShouldSaveARecordOfTheWorldMapBothTimes(byte view, byte map, byte ladder)
    {
        // Arrange: E looks at [14] >> 1 (7 tower, 9 dungeon); the view value of a tile is half of it, so the tile is view * 4.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.AddMapSet(2, map, fill: 0);
        var state = fixture.Start();
        state.Map.SetTile(20, 20, (byte)(view * 4));
        state.RefreshView();

        // Act: enter, then take the ladder at (5, 5) out of level 0 (down in a tower, up in a dungeon).
        state.Enter();
        byte inside = state.MapNumber;
        byte savedOnEntry = fixture.Store.Files["PLAYER"][PlayerOffsets.Map];
        DungeonState.Cells(state).SetCell(0, 5, 5, ladder);
        var left = map == 4 ? DungeonLevels.Descend(state) : DungeonLevels.Klimb(state);

        // Assert.
        inside.ShouldBe(map);
        savedOnEntry.ShouldBe((byte)0);
        left.Outcome.ShouldBe(LevelChangeOutcome.Left);
        fixture.Store.Files["PLAYER"][PlayerOffsets.Map].ShouldBe((byte)0);
        fixture.Store.Files["PLAYER"][PlayerOffsets.SavedX].ShouldBe((byte)20);
    }

    [Theory]
    [InlineData(5, SubMapKind.Village, 31, 62)]
    [InlineData(6, SubMapKind.Town, 31, 62)]
    [InlineData(8, SubMapKind.Castle, 31, 62)]
    [InlineData(7, SubMapKind.Tower, 5, 5)]
    [InlineData(9, SubMapKind.Dungeon, 5, 5)]
    public void Enter_GivenEnterableTerrain_ShouldLoadTheSubMapAtItsStart(int view, SubMapKind kind, int x, int y)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, view);

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.Entered);
        result.Entered.ShouldBe(kind);
        state.MapNumber.ShouldBe((byte)kind);
        state.X.ShouldBe((byte)x);
        state.Y.ShouldBe((byte)y);
    }

    [Theory]
    [InlineData(SubMapKind.Village, 5)]
    [InlineData(SubMapKind.Town, 6)]
    [InlineData(SubMapKind.Castle, 8)]
    public void Enter_GivenAVillageTownOrCastle_ShouldLoadTalkAndUseViewModeFour(SubMapKind kind, int view)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, view);
        var names = MapFileNames.ForLoad(MapFileFamily.Era, 2, (byte)kind);
        fixture.AddTalk(names.Talk, 0x77);

        // Act.
        state.Enter();

        // Assert.
        state.Talk[0].ShouldBe((byte)0x77);
        state.ViewMode.ShouldBe(OverworldState.SubMapViewMode);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(9)]
    public void Enter_GivenATowerOrDungeon_ShouldSetTheDungeonVariablesAndKeepTheViewMode(int view)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, view);
        state.DungeonLevel = 9;
        state.StepToggle = 1;

        // Act.
        state.Enter();

        // Assert. 09f7 clears [26], the torch light, so the player arrives in the dark.
        state.StepToggle.ShouldBe((byte)0);
        state.DungeonLevel.ShouldBe((byte)0);
        state.FacingX.ShouldBe((byte)1);
        state.FacingY.ShouldBe((byte)0);
        state.ViewMode.ShouldBe(OverworldState.WrapViewMode);
    }

    [Fact]
    public void Enter_GivenATown_ShouldSaveTheWorldUnderTheOldMapAndRecordThePosition()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 6);
        state.Map.SetTile(0, 0, 0x66);

        // Act.
        state.Enter();

        // Assert.
        fixture.Store.Files["MAPX20"][0].ShouldBe((byte)0x66);
        fixture.Store.Files["PLAYER"][PlayerOffsets.SavedX].ShouldBe((byte)20);
        fixture.Store.Files["PLAYER"][PlayerOffsets.SavedY].ShouldBe((byte)20);
        fixture.Store.Files["PLAYER"][PlayerOffsets.Map].ShouldBe((byte)0);
    }

    [Fact]
    public void Enter_GivenADestinationIsSet_ShouldNotWriteButStillSwitchMap()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 6);
        state.Destination = 4;
        state.Map.SetTile(0, 0, 0x66);

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.Entered);
        fixture.Store.Files["MAPX20"][0].ShouldNotBe((byte)0x66);
    }

    [Fact]
    public void Enter_GivenInsideASubMap_ShouldBeRefused()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 6);
        state.MapNumber = 2;

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.AlreadyInside);
    }

    [Fact]
    public void Enter_GivenAVehicle_ShouldBeRefused()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 6);
        state.AvatarTile = 0x24;

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.NotOnFoot);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(11)]
    public void Enter_GivenOtherTerrain_ShouldHaveNothingToEnter(int view)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, view);

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.NothingToEnter);
        state.MapNumber.ShouldBe((byte)0);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(4, 4)]
    public void Enter_GivenASign_ShouldReportTheEraText(int era, int expected)
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 10, (byte)era);

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.ReadSign);
        result.SignEra.ShouldBe((byte)expected);
        state.MapNumber.ShouldBe((byte)0);
    }

    [Fact]
    public void Enter_GivenASignPastEraFour_ShouldStillShowTheLastText()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 10);
        state.Era = 9;

        // Act.
        var result = state.Enter();

        // Assert.
        result.SignEra.ShouldBe((byte)4);
    }

    [Fact]
    public void Enter_GivenTheSubMapFileIsMissing_ShouldFaultBeforeAnythingChanges()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 5);
        fixture.Store.Remove("MAPX21");
        byte[] mapBefore = [.. fixture.Store.Files["MAPX20"]];

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.Faulted);
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnreadable, "MAPX21"));
        state.MapNumber.ShouldBe((byte)0);
        fixture.Store.Files["MAPX20"].ShouldBe(mapBefore);
    }

    [Fact]
    public void Enter_GivenTheTalkFileIsMissing_ShouldFault()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 5);
        fixture.Store.Remove("TLKX21");

        // Act.
        var result = state.Enter();

        // Assert.
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnreadable, "TLKX21"));
    }

    [Fact]
    public void Enter_GivenATowerWithoutATalkFile_ShouldStillEnter()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 7);
        fixture.Store.Remove("TLKX24");

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.Entered);
    }

    [Fact]
    public void Enter_GivenThePlayerFileIsMissing_ShouldFaultOnTheSave()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var state = StartOnTerrain(fixture, 5);
        fixture.Store.Remove("PLAYER");

        // Act.
        var result = state.Enter();

        // Assert.
        result.Outcome.ShouldBe(EnterOutcome.Faulted);
        result.Fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnwritable, "PLAYER"));
        state.MapNumber.ShouldBe((byte)0);
    }
}
