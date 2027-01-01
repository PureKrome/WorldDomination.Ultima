using static WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests.UltimaTwoGameFixture;

namespace WorldDomination.Ultima.Launcher.DomainTests.Games.UltimaTwoGameTests;

public sealed class ResolveFolderTests
{
    [Fact]
    public void ResolveFolder_GivenUltimaOneInSteamOnly_ShouldNotUseItForUltimaTwo()
    {
        // Arrange.
        using var temp = new TempDirectory();
        Directory.CreateDirectory(Path.Combine(temp.Path, "steamapps", "common", "Ultima I"));
        File.WriteAllText(Path.Combine(temp.Path, "steamapps", "appmanifest_3067480.acf"), "\"installdir\"\t\"Ultima I\"");
        using var rig = new Rig(sources: new FakeSources(temp.Path, new GogGame("Ultima I", temp.Path)));

        // Act.
        var folder = rig.Game.ResolveFolder();

        // Assert.
        folder.ShouldBeNull();
    }

    [Fact]
    public void ResolveFolder_GivenChosenSteamThenGog_ShouldFollowThePrecedence()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string game = SteamWithUltimaTwo(temp);
        string gog = temp.Combine("gog");
        Directory.CreateDirectory(gog);
        var sources = new FakeSources(Path.Combine(temp.Path, "steam"), new GogGame("Ultima™ II: The Revenge of the Enchantress", gog));
        using var rig = new Rig(sources: sources);

        // Act and assert: Steam beats GOG.
        rig.Game.ResolveFolder().ShouldBe(new GameFolder(game, FolderSource.Steam));

        // Act and assert: the chosen folder beats Steam.
        string chosen = rig.Temp("chosen");
        rig.Game.Save(chosen, null);
        rig.Game.ResolveFolder().ShouldBe(new GameFolder(chosen, FolderSource.Chosen));
    }

    [Fact]
    public void ResolveFolder_GivenOnlyGog_ShouldMatchUltimaTwoByName()
    {
        // Arrange.
        using var temp = new TempDirectory();
        string two = temp.Combine("two");
        string three = temp.Combine("three");
        Directory.CreateDirectory(two);
        Directory.CreateDirectory(three);
        using var rig = new Rig(sources: new FakeSources(null, new GogGame("Ultima III: Exodus", three), new GogGame("Ultima 2", two)));

        // Act.
        var folder = rig.Game.ResolveFolder();

        // Assert.
        folder.ShouldBe(new GameFolder(two, FolderSource.Gog));
    }
}
