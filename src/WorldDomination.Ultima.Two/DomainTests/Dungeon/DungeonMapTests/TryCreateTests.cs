namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonMapTests;

public sealed class TryCreateTests
{
    [Fact]
    public void TryCreate_GivenAShortBuffer_ShouldReturnFalse()
    {
        // Arrange.
        var bytes = new byte[DungeonMap.Size - 1];

        // Act.
        bool created = DungeonMap.TryCreate(bytes, out var map);

        // Assert.
        created.ShouldBeFalse();
        map.ShouldBeNull();
    }
}
