namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

public sealed class TryStartTests
{
    [Fact]
    public void TryStart_GivenASavedRecord_ShouldPlaceThePlayerAndPickTheAvatarFromTheClass()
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
    public void TryStart_GivenTheMapFileIsMissing_ShouldReportTheFile()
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
    public void TryStart_GivenTheMonsterFileIsMissing_ShouldReportTheMonsterFile()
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
    public void TryStart_GivenAParkedRocket_ShouldStampItOnTheMap()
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
    public void TryStart_GivenARocketOutsideTheMap_ShouldReportItNotInventIt()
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
}
