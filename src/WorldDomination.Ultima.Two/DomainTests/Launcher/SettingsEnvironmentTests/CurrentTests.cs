namespace WorldDomination.Ultima.Two.DomainTests.Launcher.SettingsEnvironmentTests;

public sealed class CurrentTests
{
    [Fact]
    public void Current_GivenTheRunningProcess_ShouldReportAPlatform()
    {
        // Arrange and act.
        var settings = SettingsEnvironment.Current();
        var folders = GameFolderEnvironment.Current();

        // Assert.
        Enum.IsDefined(settings.Platform).ShouldBeTrue();
        folders.Platform.ShouldBe(settings.Platform);
    }
}
