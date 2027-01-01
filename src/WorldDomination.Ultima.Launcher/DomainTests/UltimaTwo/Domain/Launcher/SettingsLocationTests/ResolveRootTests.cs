using WorldDomination.Ultima.Two.Domain.Launcher;
using static WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Launcher.SettingsLocationTests.UltimaTwoSharedDomainFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Launcher.SettingsLocationTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class ResolveRootTests
{
    [Fact]
    public void ResolveRoot_GivenMacOs_ShouldBeUnderLibraryApplicationSupport()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.MacOs, null, Root, null);

        SettingsLocation.ResolveRoot(environment).ShouldBe(Path.Combine(Root, "Library", "Application Support"));
    }

    [Fact]
    public void ResolveRoot_GivenLinuxWithAnAbsoluteXdgConfigHome_ShouldUseIt()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.Linux, null, Root, Root);

        SettingsLocation.ResolveRoot(environment).ShouldBe(Root);
    }

    [Fact]
    public void ResolveRoot_GivenLinuxWithoutAUsableXdgConfigHome_ShouldFallBackToDotConfig()
    {
        var environment = new SettingsEnvironment(SettingsPlatform.Linux, null, Root, "relative");

        SettingsLocation.ResolveRoot(environment).ShouldBe(Path.Combine(Root, ".config"));
    }
}
