using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SteamDefaultsTests
{
    private static string Game(params string[] parts) => Path.Combine([.. parts, "steamapps", "common", "Ultima I"]);

    [Fact]
    public void GameFolders_Windows_UsesProgramFilesX86()
    {
        // Arrange.
        var environment = new GameFolderEnvironment(SettingsPlatform.Windows, "/pf86", "/home/u");

        // Act and assert.
        SteamDefaults.SteamRoots(environment).ShouldBe([Path.Combine("/pf86", "Steam")]);
        SteamDefaults.GameFolders(environment).ShouldBe([Game("/pf86", "Steam")]);
    }

    [Fact]
    public void GameFolders_Linux_ListsBothSteamRoots()
    {
        // Arrange.
        var environment = new GameFolderEnvironment(SettingsPlatform.Linux, "/pf86", "/home/u");

        // Act and assert.
        SteamDefaults.GameFolders(environment).ShouldBe(
            [Game("/home/u", ".steam", "steam"), Game("/home/u", ".local", "share", "Steam")]);
    }

    [Fact]
    public void GameFolders_MacOs_UsesApplicationSupport()
    {
        // Arrange.
        var environment = new GameFolderEnvironment(SettingsPlatform.MacOs, "/pf86", "/Users/u");

        // Act and assert.
        SteamDefaults.GameFolders(environment).ShouldBe([Game("/Users/u", "Library", "Application Support", "Steam")]);
    }

    [Theory]
    [InlineData(SettingsPlatform.Windows)]
    [InlineData(SettingsPlatform.Linux)]
    [InlineData(SettingsPlatform.MacOs)]
    public void GameFolders_NoUsableBaseFolder_IsEmpty(SettingsPlatform platform)
    {
        // Arrange.
        var environment = new GameFolderEnvironment(platform, "", "relative/home");

        // Act and assert.
        SteamDefaults.GameFolders(environment).ShouldBeEmpty();
        SteamDefaults.Resolve(environment, _ => true).ShouldBeNull();
    }

    [Fact]
    public void Resolve_PrefersAnExistingFolderElseTheFirstDefault()
    {
        // Arrange.
        var environment = new GameFolderEnvironment(SettingsPlatform.Linux, null, "/home/u");
        string first = Game("/home/u", ".steam", "steam");
        string second = Game("/home/u", ".local", "share", "Steam");

        // Act and assert.
        SteamDefaults.Resolve(environment, folder => folder == second).ShouldBe(second);
        SteamDefaults.Resolve(environment, _ => false).ShouldBe(first);
    }

    [Fact]
    public void Current_ReportsTheRunningOs()
    {
        // Act.
        var environment = GameFolderEnvironment.Current();

        // Assert.
        environment.Platform.ShouldBe(
            OperatingSystem.IsWindows() ? SettingsPlatform.Windows : OperatingSystem.IsMacOS() ? SettingsPlatform.MacOs : SettingsPlatform.Linux);
    }
}
