using static WorldDomination.Ultima.Launcher.DomainTests.Detection.SteamLocatorTests.DetectionFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.SteamLocatorTests;

public sealed class ParseLibraryPathsTests
{
    [Fact]
    public void ParseLibraryPaths_GivenARealisticVdf_ShouldReturnUnescapedNonEmptyPaths()
    {
        // Arrange and act.
        var paths = SteamLocator.ParseLibraryPaths(Vdf);

        // Assert.
        paths.ShouldBe([@"C:\Program Files (x86)\Steam", @"D:\SteamLibrary"]);
    }

    [Fact]
    public void ParseLibraryPaths_GivenGarbageText_ShouldReturnNothing()
    {
        // Arrange and act.
        var paths = SteamLocator.ParseLibraryPaths("not a vdf {{{");

        // Assert.
        paths.ShouldBeEmpty();
    }
}
