namespace WorldDomination.Ultima.Two.DomainTests.Overworld.WorldMapTests;

public sealed class TileAtTests
{
    [Fact]
    public void TileAt_GivenARowMajorLayout_ShouldBeYTimesSixtyFourPlusX()
    {
        // Arrange.
        var bytes = new byte[WorldMap.Size + 0x80];
        bytes[(5 * 64) + 3] = 0x42;
        bytes[WorldMap.Size] = 0x1a;
        WorldMap.TryCreate(bytes, out var map);

        // Act.
        byte tile = map!.TileAt(3, 5);

        // Assert.
        tile.ShouldBe((byte)0x42);
        map.ToBytes().Length.ShouldBe(WorldMap.Size);
    }

    [Fact]
    public void TileAt_GivenAPositionPastTheEnd_ShouldThrow()
    {
        // Arrange.
        var map = WorldMap.Empty;

        // Act.
        var exception = Record.Exception(() => map.TileAt(0, 64));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }
}
