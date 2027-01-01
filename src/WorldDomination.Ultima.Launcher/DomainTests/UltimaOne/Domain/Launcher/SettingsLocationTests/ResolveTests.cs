using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaOne.Domain.Launcher.SettingsLocationTests;

public sealed class ResolveTests
{
    [Theory]
    [InlineData(SettingsPlatform.Windows, "docs", null, null)]
    [InlineData(SettingsPlatform.Linux, null, "home", null)]
    [InlineData(SettingsPlatform.MacOs, null, "home", null)]
    public void Resolve_GivenPlatformsWithARelativeBase_ShouldReturnNull(SettingsPlatform platform, string? documents, string? home, string? xdg)
    {
        // Arrange.
        var environment = new SettingsEnvironment(platform, documents, home, xdg);

        // Act.
        string? path = SettingsLocation.Resolve(environment);

        // Assert.
        path.ShouldBeNull();
    }

    [Fact]
    public void Resolve_GivenAbsoluteFolders_ShouldPutSettingsUnderTheUltima1Folder()
    {
        // Arrange.
        string root = Path.GetFullPath(Path.GetTempPath());
        var windows = new SettingsEnvironment(SettingsPlatform.Windows, root, null, null);
        var mac = new SettingsEnvironment(SettingsPlatform.MacOs, null, root, null);
        var xdg = new SettingsEnvironment(SettingsPlatform.Linux, null, null, root);
        var linuxHome = new SettingsEnvironment(SettingsPlatform.Linux, null, root, "relative");

        // Act.
        string?[] paths =
        [
            SettingsLocation.Resolve(windows),
            SettingsLocation.Resolve(mac),
            SettingsLocation.Resolve(xdg),
            SettingsLocation.Resolve(linuxHome)
        ];

        // Assert.
        paths[0].ShouldBe(Path.Combine(root, "Games", "world-domination.ultima", "ultima1", "settings.json"));
        paths[1].ShouldBe(Path.Combine(root, "Library", "Application Support", "world-domination.ultima", "ultima1", "settings.json"));
        paths[2].ShouldBe(Path.Combine(root, "world-domination.ultima", "ultima1", "settings.json"));
        paths[3].ShouldBe(Path.Combine(root, ".config", "world-domination.ultima", "ultima1", "settings.json"));
    }
}
