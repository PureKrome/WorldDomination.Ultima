namespace WorldDomination.Ultima.Two.DomainTests.Overworld.WorldMapTests;

public sealed class SetTileTests
{
    [Fact]
    public void SetTile_GivenATileIsStamped_ShouldReadBackTheStampedValue()
    {
        // Arrange.
        var map = WorldMap.Empty;

        // Act.
        map.SetTile(63, 63, 0xc0);

        // Assert.
        map.TileAt(63, 63).ShouldBe((byte)0xc0);
        map.TileAt(62, 63).ShouldBe((byte)0);
    }
}
