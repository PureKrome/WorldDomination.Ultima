using static WorldDomination.Ultima.Two.DomainTests.Launcher.SettingsLocationTests.SettingsAndSteamFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.SteamDefaultsTests;

public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenSteam_ShouldPreferAnExistingFolderElseTheFirst()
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
