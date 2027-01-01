using WorldDomination.Ultima.One.DomainTests.Launcher.GameSettingsServiceTests;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.SettingsLocationTests;

public sealed class ResolveRootTests : GameSettingsTestsBase
{
    [Fact]
    public void ResolveRoot_GivenWindows_ShouldBeDocumentsGamesAndTheGamePathShouldLiveUnderIt()
    {
        // Arrange.
        string documents = Folder("Documents");
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, documents, null, null);

        // Act.
        string? root = SettingsLocation.ResolveRoot(environment);

        // Assert.
        root.ShouldBe(Path.Combine(documents, "Games"));
        SettingsLocation.Resolve(environment).ShouldStartWith(root!);
    }
}
