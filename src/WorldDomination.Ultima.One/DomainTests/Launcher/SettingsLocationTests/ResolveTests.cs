using WorldDomination.Ultima.One.DomainTests.Launcher.GameSettingsServiceTests;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.SettingsLocationTests;

public sealed class ResolveTests : GameSettingsTestsBase
{
    [Fact]
    public void Resolve_GivenWindows_ShouldUseDocumentsGames()
    {
        // Arrange.
        string documents = Folder("Documents");

        // Act.
        string? path = SettingsLocation.Resolve(new(SettingsPlatform.Windows, documents, Folder("home"), null));

        // Assert.
        path.ShouldBe(Path.Combine(documents, "Games", "world-domination.ultima", "ultima1", "settings.json"));
    }

    [Fact]
    public void Resolve_GivenLinuxWithXdgConfigHome_ShouldUseIt()
    {
        // Arrange.
        string xdg = Folder("xdg");

        // Act.
        string? path = SettingsLocation.Resolve(new(SettingsPlatform.Linux, null, Folder("home"), xdg));

        // Assert.
        path.ShouldBe(Path.Combine(xdg, "world-domination.ultima", "ultima1", "settings.json"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("relative/config")]
    public void Resolve_GivenLinuxWithoutAUsableXdgConfigHome_ShouldUseHomeDotConfig(string? xdg)
    {
        // Arrange.
        string home = Folder("home");

        // Act.
        string? path = SettingsLocation.Resolve(new(SettingsPlatform.Linux, null, home, xdg));

        // Assert.
        path.ShouldBe(Path.Combine(home, ".config", "world-domination.ultima", "ultima1", "settings.json"));
    }

    [Fact]
    public void Resolve_GivenMacOs_ShouldUseApplicationSupport()
    {
        // Arrange.
        string home = Folder("home");

        // Act.
        string? path = SettingsLocation.Resolve(new(SettingsPlatform.MacOs, null, home, null));

        // Assert.
        path.ShouldBe(Path.Combine(home, "Library", "Application Support", "world-domination.ultima", "ultima1", "settings.json"));
    }

    [Theory]
    [InlineData(SettingsPlatform.Windows)]
    [InlineData(SettingsPlatform.Linux)]
    [InlineData(SettingsPlatform.MacOs)]
    public void Resolve_GivenNoUsableFolders_ShouldReturnNull(SettingsPlatform platform) =>
        SettingsLocation.Resolve(new(platform, "", null, null)).ShouldBeNull();
}
