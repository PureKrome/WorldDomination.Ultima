namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonMapTests;

public sealed class CellAtTests
{
    [Fact]
    public void CellAt_GivenACellInsideTheLevel_ShouldBeLevelTimes256PlusYTimes16PlusX()
    {
        // Arrange.
        var bytes = new byte[DungeonMap.Size];
        bytes[(3 * 256) + (7 * 16) + 5] = 0xa5;
        DungeonMap.TryCreate(bytes, out var map).ShouldBeTrue();

        // Act.
        byte cell = map!.CellAt(3, 5, 7);

        // Assert.
        cell.ShouldBe((byte)0xa5);
    }

    [Fact]
    public void CellAt_GivenXOf16_ShouldBeTheFirstCellOfTheNextRow()
    {
        // Arrange.
        var map = DungeonMap.Empty;
        map.SetCell(0, 0, 3, 0x42);

        // Act.
        byte cell = map.CellAt(0, 16, 2);

        // Assert.
        cell.ShouldBe((byte)0x42);
    }

    [Fact]
    public void CellAt_GivenYOf16_ShouldAddTheCarryOfTheShiftToX()
    {
        // Arrange: y * 16 wraps to 0 and the carry out of the fourth doubling adds 1 (68d1-68d9).
        var map = DungeonMap.Empty;
        map.SetCell(0, 6, 0, 0x77);

        // Act.
        byte cell = map.CellAt(0, 5, 16);

        // Assert.
        cell.ShouldBe((byte)0x77);
    }

    [Fact]
    public void CellAt_GivenALevelOf16_ShouldBeRefused()
    {
        // Arrange.
        var map = DungeonMap.Empty;

        // Act.
        var exception = Record.Exception(() => map.CellAt(16, 0, 0));

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }
}
