using WorldDomination.Ultima.Two.Domain.Launcher;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Launcher.GameFileResolverTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class FindTests
{
    [Fact]
    public void Find_GivenTwoNamesDifferingOnlyByCase_ShouldThrowAmbiguousWithBothCandidates()
    {
        var resolver = new GameFileResolver(_ => ["/game/player", "/game/PLAYER"]);

        var exception = Should.Throw<AmbiguousGameFileException>(() => resolver.Find("/game", "Player"));

        exception.Candidates.ShouldBe(["PLAYER", "player"]);
        exception.Message.ShouldContain("ambiguous");
    }

    [Fact]
    public void Find_GivenOneCaseInsensitiveMatch_ShouldReturnItsPath()
    {
        var resolver = new GameFileResolver(_ => ["/game/player"]);

        resolver.Find("/game", "PLAYER").ShouldBe(Path.Combine("/game", "player"));
    }

    [Fact]
    public void Find_GivenNoMatch_ShouldBeNull()
    {
        var resolver = new GameFileResolver(_ => ["/game/other"]);

        resolver.Find("/game", "PLAYER").ShouldBeNull();
    }
}
