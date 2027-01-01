using static WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests.OutOverworldFixture;

namespace WorldDomination.Ultima.One.DomainTests.Out.OutMapTests;

public sealed class TileAtTests
{
    [Fact]
    public void TileAt_GivenAPackedNibbleAboveSeven_ShouldUseTheDosRemap()
    {
        // Arrange.
        var map = Grass();
        map[0] = 0x78;

        // Act.
        var decoded = new OutMap(map);

        // Assert.
        decoded.TileAt((0, 0)).ShouldBe((byte)9);
        decoded.TileAt((1, 0)).ShouldBe((byte)9);
    }
}
