namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsTests;

public sealed class TryParseTests
{
    [Fact]
    public void TryParse_GivenCommentsCaseAndTrailingCommas_ShouldAcceptThem()
    {
        // Arrange.
        string json = "{ // mine\n \"GameDirectory\": \"x\", \"video\": \"cga\", }";

        // Act.
        var settings = GameSettings.TryParse(json);

        // Assert.
        settings.ShouldNotBeNull().GameDirectory.ShouldBe("x");
        settings.Video.ShouldBe("cga");
    }

    [Fact]
    public void TryParse_GivenNotJson_ShouldReturnNull()
    {
        // Arrange and act.
        var settings = GameSettings.TryParse("{ nope");

        // Assert.
        settings.ShouldBeNull();
    }
}
