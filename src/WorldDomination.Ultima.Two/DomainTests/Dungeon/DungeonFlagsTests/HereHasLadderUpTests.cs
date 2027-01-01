namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonFlagsTests;

public sealed class HereHasLadderUpTests
{
    [Fact]
    public void HereHasLadderUp_GivenBits4And5_ShouldBeTheLadders()
    {
        // Arrange.
        var flags = new DungeonFlags(0x30, 0, 0);

        // Act and assert.
        flags.HereHasLadderUp.ShouldBeTrue();
        flags.HereHasLadderDown.ShouldBeTrue();
        new DungeonFlags(0x40, 0, 0).HereHasLadderUp.ShouldBeFalse();
    }
}
