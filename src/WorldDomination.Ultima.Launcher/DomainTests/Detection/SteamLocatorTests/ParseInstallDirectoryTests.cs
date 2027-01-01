using static WorldDomination.Ultima.Launcher.DomainTests.Detection.SteamLocatorTests.DetectionFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.SteamLocatorTests;

public sealed class ParseInstallDirectoryTests
{
    [Fact]
    public void ParseInstallDirectory_GivenAManifest_ShouldReturnTheName()
    {
        // Arrange and act.
        string? name = SteamLocator.ParseInstallDirectory(Acf("Ultima I"));

        // Assert.
        name.ShouldBe("Ultima I");
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"AppState\" { \"installdir\" \"\" }")]
    public void ParseInstallDirectory_GivenNoName_ShouldReturnNull(string acf)
    {
        // Arrange and act.
        string? name = SteamLocator.ParseInstallDirectory(acf);

        // Assert.
        name.ShouldBeNull();
    }
}
