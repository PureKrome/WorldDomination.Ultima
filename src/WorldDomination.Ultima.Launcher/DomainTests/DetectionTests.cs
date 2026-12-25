using WorldDomination.Ultima.Launcher.Domain;

namespace WorldDomination.Ultima.Launcher.DomainTests;

public sealed class DetectionTests
{
    private const string Vdf = """
        "libraryfolders"
        {
        	"0"
        	{
        		"path"		"C:\\Program Files (x86)\\Steam"
        		"label"		""
        		"apps"
        		{
        			"3067480"		"7627076"
        		}
        	}
        	"1"
        	{
        		"path"		"D:\\SteamLibrary"
        	}
        	"2"
        	{
        		"path"		""
        	}
        }
        """;

    private static string Acf(string installDirectory) => $$"""
        "AppState"
        {
        	"appid"		"3067480"
        	"name"		"Ultima I: The First Age of Darkness"
        	"installdir"		"{{installDirectory}}"
        }
        """;

    [Fact]
    public void ParseLibraryPaths_RealisticVdf_ReturnsUnescapedNonEmptyPaths()
    {
        // Arrange and act.
        var paths = SteamLocator.ParseLibraryPaths(Vdf);

        // Assert.
        paths.ShouldBe([@"C:\Program Files (x86)\Steam", @"D:\SteamLibrary"]);
    }

    [Fact]
    public void ParseLibraryPaths_GarbageText_ReturnsNothing()
    {
        // Arrange and act.
        var paths = SteamLocator.ParseLibraryPaths("not a vdf {{{");

        // Assert.
        paths.ShouldBeEmpty();
    }

    [Fact]
    public void ParseInstallDirectory_Manifest_ReturnsName()
    {
        // Arrange and act.
        string? name = SteamLocator.ParseInstallDirectory(Acf("Ultima I"));

        // Assert.
        name.ShouldBe("Ultima I");
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"AppState\" { \"installdir\" \"\" }")]
    public void ParseInstallDirectory_NoName_ReturnsNull(string acf)
    {
        // Arrange and act.
        string? name = SteamLocator.ParseInstallDirectory(acf);

        // Assert.
        name.ShouldBeNull();
    }

    [Fact]
    public void Find_GameInSecondLibrary_ReturnsItsFolder()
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
    public void Find_GameInSteamFolderWithoutLibraryFile_ReturnsItsFolder()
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
    public void Find_ManifestButNoGameFolder_ReturnsNull()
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
    public void Find_InstallDirectoryThatClimbsOut_ReturnsNull(string installDirectory)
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
    public void Find_NoSteamPath_ReturnsNull(string? steamPath)
    {
        // Arrange and act.
        string? found = SteamLocator.Find(steamPath);

        // Assert.
        found.ShouldBeNull();
    }

    [Fact]
    public void Find_UnreadableManifest_ReturnsNull()
    {
        // Arrange: a directory where the manifest file should be makes File.Exists false, so use a folder named like the vdf.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(temp.Path, "steamapps", "libraryfolders.vdf"));

        // Act.
        string? found = SteamLocator.Find(temp.Path);

        // Assert.
        found.ShouldBeNull();
    }

    [Theory]
    [InlineData("Ultima 1", true)]
    [InlineData("Ultima I", true)]
    [InlineData("Ultima\u2122 I: The First Age of Darkness", true)]
    [InlineData("Ultima 1 - The First Age of Darkness", true)]
    [InlineData("ULTIMA I", true)]
    [InlineData("Ultima II", false)]
    [InlineData("Ultima III: Exodus", false)]
    [InlineData("Ultima IV: Quest of the Avatar", false)]
    [InlineData("Ultima 10", false)]
    [InlineData("Ultima Online", false)]
    [InlineData("Wing Commander", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsUltimaOne_Names_MatchOnlyUltimaOne(string? name, bool expected)
    {
        // Arrange and act.
        bool result = GogLocator.IsUltimaOne(name);

        // Assert.
        result.ShouldBe(expected);
    }

    [Fact]
    public void Find_GogGames_ReturnsFirstExistingUltimaOneFolder()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string ultima = temp.Combine("u1");
        string other = temp.Combine("u4");
        Directory.CreateDirectory(ultima);
        Directory.CreateDirectory(other);
        GogGame[] games =
        [
            new("Ultima IV", other),
            new("Ultima I", temp.Combine("gone")),
            new("Ultima I", null),
            new("Ultima 1", ultima)
        ];

        // Act.
        string? found = GogLocator.Find(games);

        // Assert.
        found.ShouldBe(ultima);
    }

    [Fact]
    public void Resolve_ChosenFolder_BeatsSteamAndGog()
    {
        // Arrange.
        var sources = new FakeSources("ignored");

        // Act.
        var folder = GameFolderResolver.Resolve("chosen", sources);

        // Assert.
        folder.ShouldBe(new GameFolder("chosen", FolderSource.Chosen));
    }

    [Fact]
    public void Resolve_SteamAndGogBothPresent_SteamWins()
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
    public void Resolve_OnlyGog_ReturnsGog()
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
    public void Resolve_NothingFound_ReturnsNull()
    {
        // Arrange and act.
        var folder = GameFolderResolver.Resolve(null, new FakeSources());

        // Assert.
        folder.ShouldBeNull();
    }

    [Theory]
    [InlineData("Ultima II", true)]
    [InlineData("Ultima 2", true)]
    [InlineData("Ultima™ II: The Revenge of the Enchantress", true)]
    [InlineData("ULTIMA II", true)]
    [InlineData("Ultima I", false)]
    [InlineData("Ultima III: Exodus", false)]
    [InlineData("Ultima 20", false)]
    [InlineData("Ultima Online", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsUltimaTwo_Names_MatchOnlyUltimaTwo(string? name, bool expected)
    {
        // Arrange and act.
        bool result = GogLocator.IsUltimaTwo(name);

        // Assert.
        result.ShouldBe(expected);
    }

    [Fact]
    public void Find_SteamAppIdGiven_ReadsThatAppsManifestOnly()
    {
        // Arrange.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(temp.Path, "steamapps", "common", "Ultima II"));
        File.WriteAllText(Path.Combine(temp.Path, "steamapps", "appmanifest_3067490.acf"), Acf("Ultima II"));

        // Act and assert.
        SteamLocator.Find(temp.Path, SteamLocator.UltimaTwoAppId).ShouldBe(Path.Combine(temp.Path, "steamapps", "common", "Ultima II"));
        SteamLocator.Find(temp.Path).ShouldBeNull();
    }

    [Fact]
    public void Resolve_UltimaTwoInstall_UsesItsOwnSteamIdAndGogName()
    {
        // Arrange.
        using var temp = new TempDirectory();
        var sources = new FakeSources(null, new GogGame("Ultima I", temp.Path));

        // Act and assert.
        GameFolderResolver.Resolve(null, sources, GameInstall.UltimaTwo).ShouldBeNull();
        GameFolderResolver.Resolve(null, sources, GameInstall.UltimaOne).ShouldBe(new GameFolder(temp.Path, FolderSource.Gog));
    }
}
