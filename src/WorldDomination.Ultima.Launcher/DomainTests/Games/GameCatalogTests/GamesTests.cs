namespace WorldDomination.Ultima.Launcher.DomainTests.Games.GameCatalogTests;

public sealed class GamesTests
{
    [Fact]
    public void Games_GivenTheCatalog_ShouldListUltimaOneAndTwoAsPlayable()
    {
        // Arrange and act.
        var games = GameCatalog.Games;

        // Assert.
        games.Select(game => game.Title).ShouldBe(
        [
            "Ultima I: The First Age of Darkness",
            "Ultima I Multiplayer",
            "Ultima II: The Revenge of the Enchantress",
            "Ultima III: Exodus",
            "Ultima IV: Quest of the Avatar"
        ]);
        games.Where(game => game.IsPlayable).Select(game => game.Id).ShouldBe([GameCatalog.UltimaOneId, GameCatalog.UltimaTwoId]);
    }

    [Fact]
    public void Games_GivenTheCatalog_ShouldLinkOnlyUltimaOneMultiplayerToItsWebsite()
    {
        // Arrange and act.
        var games = GameCatalog.Games;

        // Assert.
        games.Where(game => game.Website is not null).Select(game => (game.Id, game.Website)).ShouldBe(
            [(GameCatalog.UltimaOneMultiplayerId, new Uri("https://ultima-1-mp.world-domination.com.au/"))]);
    }
}
