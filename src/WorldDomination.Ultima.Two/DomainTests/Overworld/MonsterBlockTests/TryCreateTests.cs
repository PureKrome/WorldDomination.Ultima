namespace WorldDomination.Ultima.Two.DomainTests.Overworld.MonsterBlockTests;

public sealed class TryCreateTests
{
    [Fact]
    public void TryCreate_GivenTooFewBytes_ShouldReturnFalse()
    {
        // Arrange and act.
        bool created = MonsterBlock.TryCreate(new byte[MonsterBlock.Size - 1], out var block);

        // Assert.
        created.ShouldBeFalse();
        block.ShouldBeNull();
    }
}
