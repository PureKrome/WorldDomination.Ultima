namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

public sealed class SaveWorldTests
{
    [Fact]
    public void SaveWorld_GivenADestinationIsSet_ShouldWriteNothing()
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
    public void SaveWorld_GivenEarth_ShouldWriteMapMonstersAndPlayerKeepingTheTails()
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
    public void SaveWorld_GivenAFileIsMissing_ShouldReportThatFile(string missing)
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
