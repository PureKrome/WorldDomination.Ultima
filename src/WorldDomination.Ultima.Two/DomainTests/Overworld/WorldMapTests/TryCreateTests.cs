namespace WorldDomination.Ultima.Two.DomainTests.Overworld.WorldMapTests;

public sealed class TryCreateTests
{
    [Fact]
    public void TryCreate_GivenTooFewBytes_ShouldReturnFalse()
    {
        // Arrange and act.
        bool created = WorldMap.TryCreate(new byte[WorldMap.Size - 1], out var map);

        // Assert.
        created.ShouldBeFalse();
        map.ShouldBeNull();
    }
}
