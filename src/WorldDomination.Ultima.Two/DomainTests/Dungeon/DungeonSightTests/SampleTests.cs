namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonSightTests;

public sealed class SampleTests
{
    [Fact]
    public void Sample_GivenFacingNorth_ShouldHaveWestOnTheLeftAndEastOnTheRight()
    {
        // Arrange: the player at (5, 5) faces y - 1.
        var map = DungeonMap.Empty;
        map.SetCell(2, 4, 5, 0x80);
        map.SetCell(2, 6, 4, 0x40);
        map.SetCell(2, 5, 3, 0xd3);
        var view = new DungeonViewpoint(2, 5, 5, 0, -1);

        // Act.
        var sight = DungeonSight.Sample(map, view);

        // Assert.
        sight.Left[0].ShouldBe((byte)0x80);
        sight.Right[1].ShouldBe((byte)0x40);
        sight.Center[2].ShouldBe((byte)0xd0);
        sight.Monster[2].ShouldBe((byte)3);
    }

    [Fact]
    public void Sample_GivenFacingEast_ShouldHaveNorthOnTheLeft()
    {
        // Arrange.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0x10);
        var view = new DungeonViewpoint(0, 5, 5, 1, 0);

        // Act.
        var sight = DungeonSight.Sample(map, view);

        // Assert.
        sight.Left[0].ShouldBe((byte)0x10);
        sight.Right[0].ShouldBe((byte)0);
    }

    [Fact]
    public void Sample_GivenAMonsterNumber_ShouldKeepOnlyTheLowThreeBits()
    {
        // Arrange.
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 4, 0x0d);
        var view = new DungeonViewpoint(0, 5, 5, 0, -1);

        // Act.
        var sight = DungeonSight.Sample(map, view);

        // Assert.
        sight.Monster[1].ShouldBe((byte)5);
        sight.Center[1].ShouldBe((byte)0);
    }

    [Fact]
    public void Sample_GivenAStartingEdge_ShouldMaskTheCoordinatesWithThe6BitMaskBeforeTheStep()
    {
        // Arrange: at x = 0 facing north the left sample starts at x - 1 = 0xff, masked to 0x3f = 63, which addresses 16 * y + 63.
        var map = DungeonMap.Empty;
        map.SetCell(0, 63, 5, 0x80);
        var view = new DungeonViewpoint(0, 0, 5, 0, -1);

        // Act.
        var sight = DungeonSight.Sample(map, view);

        // Assert.
        sight.Left[0].ShouldBe((byte)0x80);
    }
}
