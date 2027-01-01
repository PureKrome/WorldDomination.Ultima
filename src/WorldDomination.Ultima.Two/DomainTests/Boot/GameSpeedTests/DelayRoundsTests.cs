namespace WorldDomination.Ultima.Two.DomainTests.Boot.GameSpeedTests;

public sealed class DelayRoundsTests
{
    [Theory]
    [InlineData(-2)]
    [InlineData(1)]
    [InlineData(0x28)]
    public void DelayRounds_GivenABadIndex_ShouldThrow(int index)
    {
        // Arrange.
        var speed = new GameSpeed();

        // Act.
        var error = Record.Exception(() => speed.DelayRounds(index));

        // Assert.
        error.ShouldBeOfType<ArgumentOutOfRangeException>();
    }
}
