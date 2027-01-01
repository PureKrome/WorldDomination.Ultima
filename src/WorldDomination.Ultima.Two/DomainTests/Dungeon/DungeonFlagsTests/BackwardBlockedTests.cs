namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonFlagsTests;

public sealed class BackwardBlockedTests
{
    [Theory]
    [InlineData(0x00, false)]
    [InlineData(0x80, true)]
    [InlineData(0xc0, true)]
    [InlineData(0x08, true)]
    [InlineData(0x70, false)]
    public void BackwardBlocked_GivenBehind_ShouldBeBit7OrAMonsterNibble(int behind, bool blocked)
    {
        // Arrange.
        var flags = new DungeonFlags(0, 0, (byte)behind);

        // Act.
        bool result = flags.BackwardBlocked;

        // Assert.
        result.ShouldBe(blocked);
    }
}
