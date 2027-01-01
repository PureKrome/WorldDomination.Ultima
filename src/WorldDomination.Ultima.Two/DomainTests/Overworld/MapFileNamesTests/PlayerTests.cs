namespace WorldDomination.Ultima.Two.DomainTests.Overworld.MapFileNamesTests;

public sealed class PlayerTests
{
    [Fact]
    public void Player_GivenTheName_ShouldBeThePlayerFile()
    {
        // Arrange, act and assert.
        MapFileNames.Player.ShouldBe("PLAYER");
    }
}
