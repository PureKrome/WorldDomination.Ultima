using static WorldDomination.Ultima.Launcher.DomainTests.Detection.SteamLocatorTests.DetectionFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.SteamLocatorTests;

public sealed class FindTests
{
    [Fact]
    public void Find_GivenTheGameIsInTheSecondLibrary_ShouldReturnItsFolder()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string steam = temp.Combine("steam");
        string library = temp.Combine("lib2");
        Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), "\"libraryfolders\" { \"1\" { \"path\" \"" + library.Replace("\\", "\\\\", StringComparison.Ordinal) + "\" } }");
        string game = Path.Combine(library, "steamapps", "common", "Ultima I");
        Directory.CreateDirectory(game);
        File.WriteAllText(Path.Combine(library, "steamapps", "appmanifest_3067480.acf"), Acf("Ultima I"));

        // Act.
        string? found = SteamLocator.Find(steam);

        // Assert.
        found.ShouldBe(game);
    }

    [Fact]
    public void Find_GivenTheGameIsInTheSteamFolderWithoutALibraryFile_ShouldReturnItsFolder()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string game = Path.Combine(temp.Path, "steamapps", "common", "Ultima I");
        Directory.CreateDirectory(game);
        File.WriteAllText(Path.Combine(temp.Path, "steamapps", "appmanifest_3067480.acf"), Acf("Ultima I"));

        // Act.
        string? found = SteamLocator.Find(temp.Path);

        // Assert.
        found.ShouldBe(game);
    }

    [Fact]
    public void Find_GivenAManifestButNoGameFolder_ShouldReturnNull()
    {
        // Arrange.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(temp.Path, "steamapps"));
        File.WriteAllText(Path.Combine(temp.Path, "steamapps", "appmanifest_3067480.acf"), Acf("Ultima I"));

        // Act.
        string? found = SteamLocator.Find(temp.Path);

        // Assert.
        found.ShouldBeNull();
    }

    [Theory]
    [InlineData("..")]
    [InlineData(".")]
    [InlineData("a/b")]
    public void Find_GivenAnInstallDirectoryThatClimbsOut_ShouldReturnNull(string installDirectory)
    {
        // Arrange.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(temp.Path, "steamapps", "common"));
        File.WriteAllText(Path.Combine(temp.Path, "steamapps", "appmanifest_3067480.acf"), Acf(installDirectory));

        // Act.
        string? found = SteamLocator.Find(temp.Path);

        // Assert.
        found.ShouldBeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Find_GivenNoSteamPath_ShouldReturnNull(string? steamPath)
    {
        // Arrange and act.
        string? found = SteamLocator.Find(steamPath);

        // Assert.
        found.ShouldBeNull();
    }

    [Fact]
    public void Find_GivenAnUnreadableManifest_ShouldReturnNull()
    {
        // Arrange: a directory where the manifest file should be makes File.Exists false, so use a folder named like the vdf.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(temp.Path, "steamapps", "libraryfolders.vdf"));

        // Act.
        string? found = SteamLocator.Find(temp.Path);

        // Assert.
        found.ShouldBeNull();
    }

    [Fact]
    public void Find_GivenASteamAppId_ShouldReadThatAppsManifestOnly()
    {
        // Arrange.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(temp.Path, "steamapps", "common", "Ultima II"));
        File.WriteAllText(Path.Combine(temp.Path, "steamapps", "appmanifest_3067490.acf"), Acf("Ultima II"));

        // Act and assert.
        SteamLocator.Find(temp.Path, SteamLocator.UltimaTwoAppId).ShouldBe(Path.Combine(temp.Path, "steamapps", "common", "Ultima II"));
        SteamLocator.Find(temp.Path).ShouldBeNull();
    }
}
