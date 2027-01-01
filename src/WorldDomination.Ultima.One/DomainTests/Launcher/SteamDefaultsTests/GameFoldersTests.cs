using static WorldDomination.Ultima.One.DomainTests.Launcher.SteamDefaultsTests.SteamDefaultsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.SteamDefaultsTests;

public sealed class GameFoldersTests
{
    [Fact]
    public void GameFolders_GivenWindows_ShouldUseProgramFilesX86()
    {
        // Arrange.
        var environment = new GameFolderEnvironment(SettingsPlatform.Windows, "/pf86", "/home/u");

        // Act and assert.
        SteamDefaults.SteamRoots(environment).ShouldBe([Path.Combine("/pf86", "Steam")]);
        SteamDefaults.GameFolders(environment).ShouldBe([Game("/pf86", "Steam")]);
    }

    [Fact]
    public void GameFolders_GivenLinux_ShouldListBothSteamRoots()
    {
        // Arrange.
        var environment = new GameFolderEnvironment(SettingsPlatform.Linux, "/pf86", "/home/u");

        // Act and assert.
        SteamDefaults.GameFolders(environment).ShouldBe(
            [Game("/home/u", ".steam", "steam"), Game("/home/u", ".local", "share", "Steam")]);
    }

    [Fact]
    public void GameFolders_GivenMacOs_ShouldUseApplicationSupport()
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
    public void GameFolders_GivenNoUsableBaseFolder_ShouldBeEmpty(SettingsPlatform platform)
    {
        // Arrange.
        var environment = new GameFolderEnvironment(platform, "", "relative/home");

        // Act and assert.
        SteamDefaults.GameFolders(environment).ShouldBeEmpty();
        SteamDefaults.Resolve(environment, _ => true).ShouldBeNull();
    }
}
