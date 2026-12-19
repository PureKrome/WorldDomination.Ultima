using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

public sealed class OverworldStateTests
{
    [Fact]
    public void TryStart_SavedRecord_PlacesThePlayerAndPicksTheAvatarFromTheClass()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.Player[PlayerOffsets.Class] = 2;

        // Act.
        var state = fixture.Start(x: 7, y: 9);

        // Assert.
        state.X.ShouldBe((byte)7);
        state.Y.ShouldBe((byte)9);
        state.AvatarTile.ShouldBe((byte)(0x78 + 4));
        state.Era.ShouldBe((byte)2);
        state.MapNumber.ShouldBe((byte)0);
        state.ViewMode.ShouldBe(OverworldState.WrapViewMode);
        state.MovementBlockTimer.ShouldBe((byte)0);
    }

    [Fact]
    public void TryStart_MapFileMissing_ReportsTheFile()
    {
        // Arrange.
        var store = new InMemoryGameFileStore();
        PlayerRecord.TryRead(new byte[PlayerRecord.RecordSize], out var record);

        // Act.
        var fault = OverworldState.TryStart(record!, store, out var state);

        // Assert.
        state.ShouldBeNull();
        fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnreadable, "MAPX00"));
    }

    [Fact]
    public void TryStart_MonsterFileMissing_ReportsTheMonsterFile()
    {
        // Arrange.
        var store = new InMemoryGameFileStore();
        store.Add("MAPX00", new byte[WorldMap.Size]);
        PlayerRecord.TryRead(new byte[PlayerRecord.RecordSize], out var record);

        // Act.
        var fault = OverworldState.TryStart(record!, store, out _);

        // Assert.
        fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnreadable, "MONX00"));
    }

    [Fact]
    public void TryStart_ParkedRocket_IsStampedOnTheMap()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.Player[PlayerOffsets.RocketFlag] = 1;
        fixture.Player[PlayerOffsets.RocketX] = 30;
        fixture.Player[PlayerOffsets.RocketY] = 31;

        // Act.
        var state = fixture.Start();

        // Assert.
        state.Map.TileAt(30, 31).ShouldBe((byte)0x50);
    }

    [Fact]
    public void TryStart_RocketOutsideTheMap_IsReportedNotInvented()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.Player[PlayerOffsets.Era] = 2;
        fixture.Player[PlayerOffsets.RocketFlag] = 1;
        fixture.Player[PlayerOffsets.RocketY] = 200;
        fixture.Player[0] = (byte)'A';
        PlayerRecord.TryRead(fixture.Player, out var record);

        // Act.
        var fault = OverworldState.TryStart(record!, fixture.Store, out var state);

        // Assert.
        state.ShouldBeNull();
        fault.ShouldBe(new OverworldFault(OverworldFaultKind.PositionOutOfMap, string.Empty));
    }

    [Fact]
    public void RefreshView_WorldMap_ReadsTheFiveCellsAsViewValues()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var bytes = fixture.AddMapSet(2, 0);
        bytes[(19 * 64) + 20] = 0x28; // North: view 0x14.
        bytes[(21 * 64) + 20] = 0x2c; // South: view 0x16.
        bytes[(20 * 64) + 21] = 0x10; // East: view 8.
        bytes[(20 * 64) + 19] = 0x04; // West: view 2.
        bytes[(20 * 64) + 20] = 0x14; // Here: view 0x0a (a sign).
        var state = fixture.Start();

        // Act.
        state.RefreshView();

        // Assert.
        state.NorthView.ShouldBe((byte)0x14);
        state.SouthView.ShouldBe((byte)0x16);
        state.EastView.ShouldBe((byte)8);
        state.WestView.ShouldBe((byte)2);
        state.TerrainUnderPlayer.ShouldBe((byte)0x0a);
        state.ViewCell(9, 5).ShouldBe(state.AvatarTile);
        state.ViewCell(9, 4).ShouldBe((byte)0x14);
    }

    [Fact]
    public void RefreshView_WorldMapEdge_WrapsAroundTheMap()
    {
        // Arrange.
        var fixture = new WorldFixture();
        var bytes = fixture.AddMapSet(2, 0);
        bytes[(63 * 64) + 0] = 0x20; // The cell north of (0, 0) when wrapping: view 0x10.
        bytes[(0 * 64) + 63] = 0x18; // The cell west of (0, 0) when wrapping: view 0x0c.
        var state = fixture.Start(x: 0, y: 0);

        // Act.
        state.RefreshView();

        // Assert.
        state.NorthView.ShouldBe((byte)0x10);
        state.WestView.ShouldBe((byte)0x0c);
    }

    [Fact]
    public void RefreshView_SubMapEdge_ShowsTheViewModeOutsideTheMap()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(x: 0, y: 0);
        state.ViewMode = OverworldState.SubMapViewMode;

        // Act.
        state.RefreshView();

        // Assert.
        state.NorthView.ShouldBe(OverworldState.SubMapViewMode);
        state.WestView.ShouldBe(OverworldState.SubMapViewMode);
        state.EastView.ShouldBe((byte)4);
        state.ViewCell(0, 0).ShouldBe(OverworldState.SubMapViewMode);
    }

    [Fact]
    public void ViewCell_OutOfRange_Throws()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();

        // Act.
        var exception = Record.Exception(() => state.ViewCell(20, 0));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void ToPlayerRecord_AfterStart_RoundTripsTheRecordBytes()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(x: 11, y: 12);

        // Act.
        var record = state.ToPlayerRecord();

        // Assert.
        record.ToBytes()[PlayerOffsets.SavedX].ShouldBe((byte)11);
        record.Name.ShouldBe("A");
    }

    [Fact]
    public void EndTurn_WorldMap_CountsTimersDownAndKeepsTheWrapView()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.Player[PlayerOffsets.GateCountdown] = 200;
        var state = fixture.Start();
        state.MovementBlockTimer = 2;

        // Act.
        var fault = state.EndTurn();

        // Assert.
        fault.ShouldBeNull();
        state.ViewMode.ShouldBe(OverworldState.WrapViewMode);
        state.MovementBlockTimer.ShouldBe((byte)1);
        state.PlayerBytes[PlayerOffsets.GateCountdown].ShouldBe((byte)199);
    }

    [Fact]
    public void EndTurn_SubMap_UsesViewModeFourAndLeavesTheGateAlone()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        fixture.AddMapSet(2, 1);
        var state = fixture.Start();
        state.MapNumber = 1;
        state.PlayerBytes[PlayerOffsets.GateCountdown] = 50;

        // Act.
        state.EndTurn();

        // Assert.
        state.ViewMode.ShouldBe(OverworldState.SubMapViewMode);
        state.PlayerBytes[PlayerOffsets.GateCountdown].ShouldBe((byte)50);
    }

    [Fact]
    public void Die_Record_ClearsHitPointsFoodExperienceAndGold()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        Array.Fill(state.PlayerBytes, (byte)0x11, PlayerOffsets.HitPoints - 1, 11);

        // Act.
        state.Die();

        // Assert: bytes 0x1b-0x23 are cleared, the bytes either side are not.
        state.PlayerBytes[(PlayerOffsets.HitPoints - 1)].ShouldBe((byte)0x11);
        state.PlayerBytes[PlayerOffsets.HitPoints..(PlayerOffsets.HitPoints + 9)].ShouldAllBe(b => b == 0);
        state.PlayerBytes[PlayerOffsets.HitPoints + 9].ShouldBe((byte)0x11);
    }

    [Fact]
    public void SaveWorld_DestinationSet_WritesNothing()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        state.Destination = 3;
        byte[] before = [.. fixture.Store.Files["MAPX20"]];
        state.Map.SetTile(0, 0, 0x77);

        // Act.
        var fault = state.SaveWorld();

        // Assert.
        fault.ShouldBeNull();
        fixture.Store.Files["MAPX20"].ShouldBe(before);
    }

    [Fact]
    public void SaveWorld_OnEarth_WritesMapMonstersAndPlayerKeepingTheTails()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(x: 12, y: 13);
        state.Map.SetTile(0, 0, 0x77);

        // Act.
        var fault = state.SaveWorld();

        // Assert.
        fault.ShouldBeNull();
        fixture.Store.Files["MAPX20"][0].ShouldBe((byte)0x77);
        fixture.Store.Files["MAPX20"][WorldMap.Size].ShouldBe((byte)0x1a);
        fixture.Store.Files["MAPX20"].Length.ShouldBe(WorldMap.Size + 0x80);
        fixture.Store.Files["PLAYER"][PlayerOffsets.SavedX].ShouldBe((byte)12);
        fixture.Store.Files["PLAYER"][PlayerOffsets.SavedY].ShouldBe((byte)13);
    }

    [Theory]
    [InlineData("MAPX20")]
    [InlineData("MONX20")]
    [InlineData("PLAYER")]
    public void SaveWorld_FileMissing_ReportsThatFile(string missing)
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start();
        fixture.Store.Remove(missing);

        // Act.
        var fault = state.SaveWorld();

        // Assert.
        fault.ShouldBe(new OverworldFault(OverworldFaultKind.FileUnwritable, missing));
    }
}
