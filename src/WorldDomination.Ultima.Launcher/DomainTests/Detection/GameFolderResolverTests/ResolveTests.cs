using static WorldDomination.Ultima.Launcher.DomainTests.Detection.SteamLocatorTests.DetectionFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Detection.GameFolderResolverTests;

public sealed class ResolveTests
{
    [Fact]
    public void Resolve_GivenAChosenFolder_ShouldBeatSteamAndGog()
    {
        // Arrange.
        var sources = new FakeSources("ignored");

        // Act.
        var folder = GameFolderResolver.Resolve("chosen", sources);

        // Assert.
        folder.ShouldBe(new GameFolder("chosen", FolderSource.Chosen));
    }

    [Fact]
    public void Resolve_GivenSteamAndGogBothPresent_ShouldPreferSteam()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string game = Path.Combine(temp.Path, "steamapps", "common", "Ultima I");
        Directory.CreateDirectory(game);
        File.WriteAllText(Path.Combine(temp.Path, "steamapps", "appmanifest_3067480.acf"), Acf("Ultima I"));
        var sources = new FakeSources(temp.Path, new GogGame("Ultima I", temp.Path));

        // Act.
        var folder = GameFolderResolver.Resolve(null, sources);

        // Assert.
        folder.ShouldBe(new GameFolder(game, FolderSource.Steam));
    }

    [Fact]
    public void Resolve_GivenOnlyGog_ShouldReturnGog()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var sources = new FakeSources(null, new GogGame("Ultima I", temp.Path));

        // Act.
        var folder = GameFolderResolver.Resolve(" ", sources);

        // Assert.
        folder.ShouldBe(new GameFolder(temp.Path, FolderSource.Gog));
    }

    [Fact]
    public void Resolve_GivenNothingFound_ShouldReturnNull()
    {
        // Arrange and act.
        var folder = GameFolderResolver.Resolve(null, new FakeSources());

        // Assert.
        folder.ShouldBeNull();
    }

    [Fact]
    public void Resolve_GivenAnUltimaTwoInstall_ShouldUseItsOwnSteamIdAndGogName()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var sources = new FakeSources(null, new GogGame("Ultima I", temp.Path));

        // Act and assert.
        GameFolderResolver.Resolve(null, sources, GameInstall.UltimaTwo).ShouldBeNull();
        GameFolderResolver.Resolve(null, sources, GameInstall.UltimaOne).ShouldBe(new GameFolder(temp.Path, FolderSource.Gog));
    }
}
