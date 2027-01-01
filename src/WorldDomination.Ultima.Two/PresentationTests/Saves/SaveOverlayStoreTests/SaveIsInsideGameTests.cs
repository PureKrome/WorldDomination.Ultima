namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SaveOverlayStoreTests;

public sealed class SaveIsInsideGameTests : SaveFilesTestsBase
{
    [Fact]
    public void SaveIsInsideGame_GivenTheSameInsideAndOutside_ShouldTellThemApart()
    {
        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, _game).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, Path.Combine(_game, "saves")).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, _game + "-saves").ShouldBeFalse();
        SaveOverlayStore.SaveIsInsideGame(_game, _save).ShouldBeFalse();
    }

    [Fact]
    public void SaveIsInsideGame_GivenTheSaveFolderThroughALinkIntoTheGameFolder_ShouldBeInside()
    {
        // Arrange.
        string link = MakeFolderLink("link", _game);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, link).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, Path.Combine(link, "not", "there", "yet")).ShouldBeTrue();
    }

    [Fact]
    public void SaveIsInsideGame_GivenTheGameFolderGivenThroughALink_ShouldStillRecognizeIt()
    {
        // Arrange.
        string link = MakeFolderLink("link", _game);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(link, Path.Combine(_game, "saves")).ShouldBeTrue();
    }

    [Fact]
    public void SaveIsInsideGame_GivenALinkThatLeadsOutside_ShouldBeOutside()
    {
        // Arrange: the link sits inside the game folder but what is written through it does not land there.
        Directory.CreateDirectory(_save);
        string link = MakeFolderLink(Path.Combine("game", "elsewhere"), _save);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, link).ShouldBeFalse();
    }

    [Fact]
    public void SaveIsInsideGame_GivenTheSaveFolderAsANetworkPathToThisPc_ShouldBeInside()
    {
        // Arrange.
        string network = NetworkPath(_game);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, network).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, Path.Combine(network, "not", "there", "yet")).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, NetworkPath(_root)).ShouldBeFalse();
    }

    [Fact]
    public void SaveIsInsideGame_GivenTheGameFolderAsANetworkPathToThisPc_ShouldStillRecognizeIt()
    {
        // Arrange.
        string network = NetworkPath(_game);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(network, Path.Combine(_game, "saves")).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(network, _save).ShouldBeFalse();
    }

    [Fact]
    public void SaveIsInsideGame_GivenANetworkPathThroughALinkIntoAGameSubfolder_ShouldBeInside()
    {
        // Arrange.
        Directory.CreateDirectory(Path.Combine(_game, "sub"));
        MakeFolderLink("link", Path.Combine(_game, "sub"));
        string network = Path.Combine(NetworkPath(_root), "link");

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, network).ShouldBeTrue();
    }
}
