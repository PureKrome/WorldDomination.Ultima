namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonFlagsTests;

public sealed class ForwardBlockedTests
{
    [Theory]
    [InlineData(0x00, false)]
    [InlineData(0x80, true)]
    [InlineData(0xc0, false)]
    [InlineData(0x01, true)]
    [InlineData(0x10, false)]
    public void ForwardBlocked_GivenAhead_ShouldBeAMonsterNibbleOrExactlyTheWall(int ahead, bool blocked)
    {
        // Arrange.
        var flags = new DungeonFlags(0, (byte)ahead, 0);

        // Act.
        bool result = flags.ForwardBlocked;

        // Assert.
        result.ShouldBe(blocked);
    }
}
