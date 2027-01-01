namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

public sealed class RefreshViewTests
{
    [Fact]
    public void RefreshView_GivenTheWorldMap_ShouldReadTheFiveCellsAsViewValues()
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
    public void RefreshView_GivenTheWorldMapEdge_ShouldWrapAroundTheMap()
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
    public void RefreshView_GivenTheSubMapEdge_ShouldShowTheViewModeOutsideTheMap()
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
}
