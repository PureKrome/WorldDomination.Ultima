namespace WorldDomination.Ultima.One.DomainTests.Launcher.GameFolderEnvironmentTests;

public sealed class CurrentTests
{
    [Fact]
    public void Current_GivenTheRunningOs_ShouldReportIt()
    {
        // Act.
        var environment = GameFolderEnvironment.Current();

        // Assert.
        environment.Platform.ShouldBe(
            OperatingSystem.IsWindows() ? SettingsPlatform.Windows : OperatingSystem.IsMacOS() ? SettingsPlatform.MacOs : SettingsPlatform.Linux);
    }
}
