using static WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsServiceTests.GameSettingsFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.GameSettingsTests;

public sealed class ToJsonTests
{
    [Fact]
    public void ToJson_GivenSettings_ShouldRoundTrip()
    {
        // Arrange.
        var settings = new GameSettings { GameDirectory = Full, Video = "cga" };

        // Act.
        var parsed = GameSettings.TryParse(settings.ToJson());

        // Assert.
        parsed.ShouldBe(settings);
    }
}
