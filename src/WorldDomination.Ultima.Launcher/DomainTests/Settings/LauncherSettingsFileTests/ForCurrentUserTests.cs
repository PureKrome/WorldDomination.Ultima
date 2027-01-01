using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.LauncherSettingsFileTests;

public sealed class ForCurrentUserTests
{
    [Fact]
    public void ForCurrentUser_GivenThisMachine_ShouldReturnTheCurrentMachinesPath() =>
        new LauncherSettingsFile(LauncherSettingsFile.PathFor(SettingsEnvironment.Current())).FilePath
            .ShouldBe(LauncherSettingsFile.ForCurrentUser().FilePath);
}
