using static WorldDomination.Ultima.One.DomainTests.Launcher.SteamDefaultsTests.SteamDefaultsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Launcher.SteamDefaultsTests;

public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenAnExistingFolderOrOnlyDefaults_ShouldPreferTheExistingFolderElseTheFirstDefault()
    {
        // Arrange.
        var environment = new GameFolderEnvironment(SettingsPlatform.Linux, null, "/home/u");
        string first = Game("/home/u", ".steam", "steam");
        string second = Game("/home/u", ".local", "share", "Steam");

        // Act and assert.
        SteamDefaults.Resolve(environment, folder => folder == second).ShouldBe(second);
        SteamDefaults.Resolve(environment, _ => false).ShouldBe(first);
    }
}
