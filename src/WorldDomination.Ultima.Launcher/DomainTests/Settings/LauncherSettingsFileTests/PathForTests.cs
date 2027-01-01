using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.LauncherSettingsFileTests;

public sealed class PathForTests
{
    [Fact]
    public void PathFor_GivenWindows_ShouldSitBesideTheGameFolderUnderTheSameRoot()
    {
        // Arrange.
        string documents = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "docs"));
        var environment = new SettingsEnvironment(SettingsPlatform.Windows, documents, null, null);

        // Act.
        string? launcher = LauncherSettingsFile.PathFor(environment);

        // Assert.
        launcher.ShouldBe(Path.Combine(documents, "Games", "world-domination.ultima", "settings.json"));
        Path.GetDirectoryName(Path.GetDirectoryName(SettingsLocation.Resolve(environment))).ShouldBe(Path.GetDirectoryName(launcher));
    }

    [Fact]
    public void PathFor_GivenNoPerUserFolder_ShouldBeNull() =>
        LauncherSettingsFile.PathFor(new SettingsEnvironment(SettingsPlatform.Windows, null, null, null)).ShouldBeNull();
}
