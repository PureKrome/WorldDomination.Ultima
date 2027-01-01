using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.SettingsFileTests;

public sealed class ForCurrentUserTests
{
    [Fact]
    public void ForCurrentUser_GivenThisMachine_ShouldUseTheGamesOwnLocation()
    {
        // Arrange and act.
        var file = SettingsFile.ForCurrentUser();

        // Assert.
        file.FilePath.ShouldBe(SettingsLocation.Resolve(SettingsEnvironment.Current()));
    }
}
