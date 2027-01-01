using static WorldDomination.Ultima.Two.DomainTests.Launcher.SettingsLocationTests.SettingsAndSteamFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Launcher.SettingsLocationTests;

public sealed class ResolveAudioLogTests
{
    [Fact]
    public void ResolveAudioLog_GivenASettingsFolder_ShouldBeBesideTheSettingsAndBeNullWithoutAFolder()
    {
        // Arrange.
        var windows = new SettingsEnvironment(SettingsPlatform.Windows, Root, null, null);
        var none = new SettingsEnvironment(SettingsPlatform.Windows, "", null, null);

        // Act and assert.
        SettingsLocation.ResolveAudioLog(windows).ShouldBe(Path.Combine(Root, "Games", "world-domination.ultima", "ultima2", "audio.log"));
        SettingsLocation.ResolveAudioLog(none).ShouldBeNull();
    }
}
