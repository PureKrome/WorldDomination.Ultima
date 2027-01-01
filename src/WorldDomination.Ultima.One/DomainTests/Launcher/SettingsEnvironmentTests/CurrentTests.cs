namespace WorldDomination.Ultima.One.DomainTests.Launcher.SettingsEnvironmentTests;

public sealed class CurrentTests
{
    [Fact]
    public void Current_GivenTheRunningPlatform_ShouldReportThatPlatform()
    {
        // Arrange and act.
        var environment = SettingsEnvironment.Current();

        // Assert.
        environment.Platform.ShouldBe(
            OperatingSystem.IsWindows() ? SettingsPlatform.Windows : OperatingSystem.IsMacOS() ? SettingsPlatform.MacOs : SettingsPlatform.Linux);
    }
}
