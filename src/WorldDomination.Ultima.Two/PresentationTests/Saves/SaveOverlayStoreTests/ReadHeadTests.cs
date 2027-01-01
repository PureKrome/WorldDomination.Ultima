namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SaveOverlayStoreTests;

public sealed class ReadHeadTests : SaveFilesTestsBase
{
    [Fact]
    public void ReadHead_GivenAFileOnlyInTheGameFolder_ShouldReadItIgnoringLetterCase()
    {
        // Arrange.
        File.WriteAllBytes(Path.Combine(_game, "mapg44"), [1, 2, 3, 4]);
        var store = new SaveOverlayStore(_game, _save);

        // Act.
        byte[]? head = store.ReadHead("MAPG44", 3);

        // Assert.
        head.ShouldBe(new byte[] { 1, 2, 3 });
    }

    [Fact]
    public void ReadHead_GivenAFileShorterThanAskedOrMissing_ShouldAnswerNull()
    {
        // Arrange.
        File.WriteAllBytes(Path.Combine(_game, "MAPX00"), [1, 2]);
        var store = new SaveOverlayStore(_game, _save);

        // Act and assert.
        store.ReadHead("MAPX00", 3).ShouldBeNull();
        store.ReadHead("MAPX99", 1).ShouldBeNull();
    }

    [Fact]
    public void ReadHead_GivenThePlayerFile_ShouldNeverComeFromTheGameFolder()
    {
        // Arrange.
        File.WriteAllBytes(Path.Combine(_game, "PLAYER"), Character("SHIPPED"));
        var store = new SaveOverlayStore(_game, _save);

        // Act and assert.
        store.ReadHead("PLAYER", 0x100).ShouldBeNull();
    }
}
