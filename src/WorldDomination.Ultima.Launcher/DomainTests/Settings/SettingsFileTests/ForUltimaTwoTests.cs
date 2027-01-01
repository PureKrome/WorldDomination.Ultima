namespace WorldDomination.Ultima.Launcher.DomainTests.Settings.SettingsFileTests;

public sealed class ForUltimaTwoTests
{
    [Fact]
    public void ForUltimaTwo_GivenThePortsOwnSettingsFolder_ShouldUseIt()
    {
        // Arrange and act.
        string? path = SettingsFile.ForUltimaTwo().FilePath;

        // Assert.
        path.ShouldNotBeNull().ShouldEndWith(Path.Combine("world-domination.ultima", "ultima2", "settings.json"));
    }
}
