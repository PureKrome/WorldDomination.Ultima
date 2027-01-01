namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SaveOverlayStoreTests;

public sealed class WriteHeadTests : SaveFilesTestsBase
{
    [Fact]
    public void WriteHead_GivenThePlayerFile_ShouldKeepTheOneBeforeItAsTheBackup()
    {
        // Arrange.
        new SaveFolderPlayerFile(_save).Write(Parsed("OLD"));
        byte[] old = File.ReadAllBytes(Path.Combine(_save, "PLAYER"));
        var store = new SaveOverlayStore(_game, _save);

        // Act.
        bool written = store.WriteHead("PLAYER", "NEW"u8);

        // Assert.
        written.ShouldBeTrue();
        File.ReadAllBytes(Path.Combine(_save, "PLAYER.bak")).ShouldBe(old);
        File.ReadAllBytes(Path.Combine(_save, "PLAYER"))[..3].ShouldBe("NEW"u8.ToArray());
    }

    [Fact]
    public void WriteHead_GivenASavedCopy_ShouldReplaceItAndNotWriteInPlace()
    {
        // Arrange: a second name for the saved copy sees any write made in place.
        Directory.CreateDirectory(_save);
        string saved = Path.Combine(_save, "MAPX00");
        File.WriteAllBytes(saved, [1, 2, 3]);
        string other = Path.Combine(_root, "other");
        MakeSecondName(other, saved);
        var store = new SaveOverlayStore(_game, _save);

        // Act.
        bool written = store.WriteHead("MAPX00", [9]);

        // Assert.
        written.ShouldBeTrue();
        File.ReadAllBytes(saved).ShouldBe(new byte[] { 9, 2, 3 });
        if (OperatingSystem.IsWindows())
        {
            File.ReadAllBytes(other).ShouldBe(new byte[] { 1, 2, 3 }); // A symbolic link would follow the name to the new file.
        }

        Directory.GetFiles(_save).ShouldHaveSingleItem();
    }

    [Fact]
    public void WriteHead_GivenASavedCopyThatIsTheGameFile_ShouldLeaveTheGameFileAlone()
    {
        // Arrange: the save folder holds a link to the installed file.
        string original = Path.Combine(_game, "MAPX00");
        File.WriteAllBytes(original, [1, 2, 3]);
        Directory.CreateDirectory(_save);
        MakeSecondName(Path.Combine(_save, "MAPX00"), original);
        var store = new SaveOverlayStore(_game, _save);

        // Act.
        bool written = store.WriteHead("MAPX00", [9]);

        // Assert.
        written.ShouldBeTrue();
        File.ReadAllBytes(original).ShouldBe(new byte[] { 1, 2, 3 });
    }

    [Fact]
    public void WriteHead_GivenAGameFile_ShouldCopyItToTheSaveFolderAndLeaveTheOriginalAlone()
    {
        // Arrange.
        byte[] original = [1, 2, 3, 4, 5];
        File.WriteAllBytes(Path.Combine(_game, "MAPX00"), original);
        var store = new SaveOverlayStore(_game, _save);

        // Act.
        bool written = store.WriteHead("MAPX00", [9, 9]);

        // Assert.
        written.ShouldBeTrue();
        File.ReadAllBytes(Path.Combine(_game, "MAPX00")).ShouldBe(original);
        File.ReadAllBytes(Path.Combine(_save, "MAPX00")).ShouldBe(new byte[] { 9, 9, 3, 4, 5 });
        store.ReadHead("MAPX00", 5).ShouldBe(new byte[] { 9, 9, 3, 4, 5 });
    }

    [Fact]
    public void WriteHead_GivenASecondWrite_ShouldChangeTheSameSavedCopy()
    {
        // Arrange.
        File.WriteAllBytes(Path.Combine(_game, "MAPX00"), [1, 2, 3]);
        var store = new SaveOverlayStore(_game, _save);
        store.WriteHead("MAPX00", [7]);

        // Act.
        store.WriteHead("MAPX00", [8, 8]);

        // Assert.
        File.ReadAllBytes(Path.Combine(_save, "MAPX00")).ShouldBe(new byte[] { 8, 8, 3 });
    }

    [Fact]
    public void WriteHead_GivenAMissingFile_ShouldAnswerFalseAndCreateNothing()
    {
        // Arrange.
        var store = new SaveOverlayStore(_game, _save);

        // Act.
        bool written = store.WriteHead("MAPX77", [1]);

        // Assert.
        written.ShouldBeFalse();
        Directory.Exists(_save).ShouldBeFalse();
    }

    [Fact]
    public void WriteHead_GivenThePlayerWithNoSavedFile_ShouldAnswerFalse()
    {
        // Arrange: PLAYER is created by the character form, never copied from the game folder.
        File.WriteAllBytes(Path.Combine(_game, "PLAYER"), Character("SHIPPED"));
        var store = new SaveOverlayStore(_game, _save);

        // Act and assert.
        store.WriteHead("PLAYER", [1]).ShouldBeFalse();
    }

    [Fact]
    public void WriteHead_GivenAReadOnlyGameFile_ShouldStillWriteTheCopy()
    {
        // Arrange.
        string original = Path.Combine(_game, "MAPX00");
        File.WriteAllBytes(original, [1, 2, 3]);
        File.SetAttributes(original, FileAttributes.ReadOnly);
        var store = new SaveOverlayStore(_game, _save);

        // Act.
        bool written = store.WriteHead("MAPX00", [9]);
        File.SetAttributes(original, FileAttributes.Normal);

        // Assert.
        written.ShouldBeTrue();
    }
}
