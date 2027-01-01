using WorldDomination.Ultima.Two.Domain.Launcher;
using static WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Launcher.SettingsLocationTests.UltimaTwoSharedDomainFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Launcher.SettingsLocationTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenWindowsWithoutDocuments_ShouldBeNull()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, null, Root, null);

        SettingsLocation.Resolve(environment).ShouldBeNull();
    }

    [Fact]
    public void Resolve_GivenWindowsWithDocuments_ShouldEndWithTheGameSettingsFile()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, Root, null, null);

        SettingsLocation.Resolve(environment).ShouldBe(Path.Combine(Root, "Games", "world-domination.ultima", "ultima2", "settings.json"));
    }
}
