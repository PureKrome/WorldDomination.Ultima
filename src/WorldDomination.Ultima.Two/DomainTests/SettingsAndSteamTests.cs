using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class SettingsAndSteamTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "u2-root"));

    [Fact]
    public void Resolve_EachPlatform_PutsSettingsUnderTheUltima2Folder()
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
    public void ResolveAudioLog_IsBesideTheSettings_AndNullWithoutAFolder()
    {
        // Arrange.
        var windows = new SettingsEnvironment(SettingsPlatform.Windows, Root, null, null);
        var none = new SettingsEnvironment(SettingsPlatform.Windows, "", null, null);

        // Act and assert.
        SettingsLocation.ResolveAudioLog(windows).ShouldBe(Path.Combine(Root, "Games", "world-domination.ultima", "ultima2", "audio.log"));
        SettingsLocation.ResolveAudioLog(none).ShouldBeNull();
    }

    [Fact]
    public void Resolve_NoUsableFolder_ReturnsNull()
    {
        // Arrange.
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, "", null, null);

        // Act and assert.
        SettingsLocation.Resolve(environment).ShouldBeNull();
    }

    [Fact]
    public void Current_RunningProcess_ReportsAPlatform()
    {
        // Arrange and act.
        var settings = SettingsEnvironment.Current();
        var folders = GameFolderEnvironment.Current();

        // Assert.
        Enum.IsDefined(settings.Platform).ShouldBeTrue();
        folders.Platform.ShouldBe(settings.Platform);
    }

    [Fact]
    public void GameFolders_EachPlatform_EndInUltimaII()
    {
        // Arrange.
        var windows = new GameFolderEnvironment(SettingsPlatform.Windows, Root, null);
        var mac = new GameFolderEnvironment(SettingsPlatform.MacOs, null, Root);
        var linux = new GameFolderEnvironment(SettingsPlatform.Linux, null, Root);

        // Act and assert.
        SteamDefaults.GameFolders(windows).ShouldBe([Path.Combine(Root, "Steam", "steamapps", "common", "Ultima II")]);
        SteamDefaults.GameFolders(mac).ShouldBe([Path.Combine(Root, "Library", "Application Support", "Steam", "steamapps", "common", "Ultima II")]);
        SteamDefaults.GameFolders(linux).ShouldBe(
        [
            Path.Combine(Root, ".steam", "steam", "steamapps", "common", "Ultima II"),
            Path.Combine(Root, ".local", "share", "Steam", "steamapps", "common", "Ultima II")
        ]);
    }

    [Fact]
    public void Resolve_Steam_PrefersAnExistingFolderElseTheFirst()
    {
        // Arrange.
        var linux = new GameFolderEnvironment(SettingsPlatform.Linux, null, Root);
        string second = SteamDefaults.GameFolders(linux)[1];

        // Act and assert.
        SteamDefaults.Resolve(linux, folder => folder == second).ShouldBe(second);
        SteamDefaults.Resolve(linux, _ => false).ShouldBe(SteamDefaults.GameFolders(linux)[0]);
        SteamDefaults.Resolve(new GameFolderEnvironment(SettingsPlatform.Windows, null, null), _ => true).ShouldBeNull();
    }
}
