namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonFlagsTests;

public sealed class ReadTests
{
    [Fact]
    public void Read_GivenFacingSouth_ShouldReadTheOwnAheadAndBehindCells()
    {
        // Arrange.
        var map = DungeonMap.Empty;
        map.SetCell(1, 5, 5, 0x31);
        map.SetCell(1, 5, 6, 0x82);
        map.SetCell(1, 5, 4, 0x13);
        var view = new DungeonViewpoint(1, 5, 5, 0, 1);

        // Act.
        var flags = DungeonFlags.Read(map, view);

        // Assert.
        flags.Here.ShouldBe((byte)0x31);
        flags.Ahead.ShouldBe((byte)0x82);
        flags.Behind.ShouldBe((byte)0x13);
    }
}
