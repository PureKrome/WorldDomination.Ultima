using static WorldDomination.Ultima.Two.DomainTests.Launcher.SettingsLocationTests.SettingsAndSteamFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.SteamDefaultsTests;

public sealed class GameFoldersTests
{
    [Fact]
    public void GameFolders_GivenEachPlatform_ShouldEndInUltimaII()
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
}
