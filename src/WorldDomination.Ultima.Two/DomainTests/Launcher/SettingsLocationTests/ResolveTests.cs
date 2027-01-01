using static WorldDomination.Ultima.Two.DomainTests.Launcher.SettingsLocationTests.SettingsAndSteamFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.SettingsLocationTests;

public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenEachPlatform_ShouldPutSettingsUnderTheUltima2Folder()
    {
        // Arrange.
        var windows = new SettingsEnvironment(SettingsPlatform.Windows, Root, null, null);
        var mac = new SettingsEnvironment(SettingsPlatform.MacOs, null, Root, null);
        var xdg = new SettingsEnvironment(SettingsPlatform.Linux, null, Root, Root);
        var home = new SettingsEnvironment(SettingsPlatform.Linux, null, Root, "relative");

        // Act and assert.
        SettingsLocation.Resolve(windows).ShouldBe(Path.Combine(Root, "Games", "world-domination.ultima", "ultima2", "settings.json"));
        SettingsLocation.Resolve(mac).ShouldBe(Path.Combine(Root, "Library", "Application Support", "world-domination.ultima", "ultima2", "settings.json"));
        SettingsLocation.Resolve(xdg).ShouldBe(Path.Combine(Root, "world-domination.ultima", "ultima2", "settings.json"));
        SettingsLocation.Resolve(home).ShouldBe(Path.Combine(Root, ".config", "world-domination.ultima", "ultima2", "settings.json"));
    }

    [Fact]
    public void Resolve_GivenNoUsableFolder_ShouldReturnNull()
    {
        // Arrange.
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, "", null, null);

        // Act and assert.
        SettingsLocation.Resolve(environment).ShouldBeNull();
    }
}
