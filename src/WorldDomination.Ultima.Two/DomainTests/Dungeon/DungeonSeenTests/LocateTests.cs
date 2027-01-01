namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonSeenTests;

public sealed class LocateTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(15, 15)]
    [InlineData(40, 63)]
    [InlineData(63, 20)]
    public void Locate_GivenAnyDungeonCoordinate_ShouldBeACellOfTheSixteenBySixteenLevel(byte x, byte y)
    {
        // Act
        var (column, row) = DungeonSeen.Locate(x, y);

        // Assert: the map overlay draws the player where the seen cells are stored.
        column.ShouldBeInRange(0, 15);
        row.ShouldBeInRange(0, 15);
    }
}
