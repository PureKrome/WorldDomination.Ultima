using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

public sealed class EnterTests
{
    private static OverworldState StartOnTerrain(WorldFixture fixture, int viewValue, byte era = 2)
    {
        var bytes = fixture.AddMapSet(era, 0);
        bytes[(20 * 64) + 20] = (byte)(viewValue * 4);
        for (byte map = 1; map <= 5; map++)
        {
            fixture.AddMapSet(era, map);
        }

        return fixture.Start(era: era);
    }

    [Theory]
    [InlineData(5, SubMapKind.Village, 31, 62)]
    [InlineData(6, SubMapKind.Town, 31, 62)]
    [InlineData(8, SubMapKind.Castle, 31, 62)]
    [InlineData(7, SubMapKind.Tower, 5, 5)]
    [InlineData(9, SubMapKind.Dungeon, 5, 5)]
    public void Enter_EnterableTerrain_LoadsTheSubMapAtItsStart(int view, SubMapKind kind, int x, int y)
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
    public void Enter_VillageTownOrCastle_LoadsTalkAndUsesViewModeFour(SubMapKind kind, int view)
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
    public void Enter_TowerOrDungeon_SetsTheDungeonVariablesAndKeepsTheViewMode(int view)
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
    public void Enter_Town_SavesTheWorldUnderTheOldMapAndRecordsThePosition()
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
    public void Enter_WhileADestinationIsSet_DoesNotWriteButStillSwitchesMap()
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
    public void Enter_InsideASubMap_IsRefused()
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
    public void Enter_InAVehicle_IsRefused()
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
    public void Enter_OtherTerrain_HasNothingToEnter(int view)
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
    public void Enter_Sign_ReportsTheEraText(int era, int expected)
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
    public void Enter_Sign_PastEraFourStillShowsTheLastText()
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
    public void Enter_SubMapFileMissing_FaultsBeforeAnythingChanges()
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
    public void Enter_TalkFileMissing_Faults()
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
    public void Enter_TowerWithoutATalkFile_StillEnters()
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
    public void Enter_PlayerFileMissing_FaultsOnTheSave()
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
