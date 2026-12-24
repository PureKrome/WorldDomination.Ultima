using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class SaveFilesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "u2-presentation-" + Guid.NewGuid().ToString("N"));
    private readonly string _game;
    private readonly string _save;
    private readonly List<string> _links = [];

    public SaveFilesTests()
    {
        _game = Path.Combine(_root, "game");
        _save = Path.Combine(_root, "save");
        Directory.CreateDirectory(_game);
    }

    public void Dispose()
    {
        // Links first, so deleting the temporary folder cannot follow one.
        foreach (string link in _links)
        {
            Directory.Delete(link);
        }

        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Read_NoSaveFolder_AnswersABlankRecord()
    {
        // Act.
        var record = new SaveFolderPlayerFile(_save).Read();

        // Assert.
        record.ShouldNotBeNull();
        record.HasCharacter.ShouldBeFalse();
    }

    [Fact]
    public void Read_NoPlayerFileButOneInTheGameFolder_StillAnswersBlank()
    {
        // Arrange: the shipped PLAYER must never be taken for the player's character.
        File.WriteAllBytes(Path.Combine(_game, "PLAYER"), Character("SHIPPED"));

        // Act.
        var record = new SaveFolderPlayerFile(_save).Read();

        // Assert.
        record!.HasCharacter.ShouldBeFalse();
    }

    [Fact]
    public void Read_ShortFile_IsPaddedWithZeros()
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        File.WriteAllBytes(Path.Combine(_save, "player"), "HERO"u8.ToArray());

        // Act.
        var record = new SaveFolderPlayerFile(_save).Read();

        // Assert.
        record!.Name.ShouldBe("HERO");
        record.ToBytes().Length.ShouldBe(PlayerRecord.RecordSize);
    }

    [Fact]
    public void Read_FileThatCannotBeOpened_AnswersNull()
    {
        // Arrange: another program holds the file open exclusively.
        Directory.CreateDirectory(_save);
        string path = Path.Combine(_save, "PLAYER");
        File.WriteAllBytes(path, Character("HELD"));
        using var held = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        // Act.
        var record = new SaveFolderPlayerFile(_save).Read();

        // Assert.
        record.ShouldBeNull();
    }

    [Fact]
    public void Write_NoFileYet_CreatesTheFolderAndAFileOfTheShippedShape()
    {
        // Arrange.
        PlayerRecord.TryRead(Character("NEW"), out var record);

        // Act.
        new SaveFolderPlayerFile(_save).Write(record!);

        // Assert.
        byte[] file = File.ReadAllBytes(Path.Combine(_save, "PLAYER"));
        file.Length.ShouldBe(PlayerRecord.FileSize);
        file[PlayerRecord.RecordSize].ShouldBe((byte)0x1a);
        file[0].ShouldBe((byte)'N');
        Directory.GetFiles(_save).ShouldHaveSingleItem();
    }

    [Fact]
    public void Write_ExistingFile_KeepsItsTail()
    {
        // Arrange.
        Directory.CreateDirectory(_save);
        var existing = new byte[PlayerRecord.FileSize];
        existing[PlayerRecord.FileSize - 1] = 0x77;
        File.WriteAllBytes(Path.Combine(_save, "PLAYER"), existing);
        PlayerRecord.TryRead(Character("NEW"), out var record);

        // Act.
        new SaveFolderPlayerFile(_save).Write(record!);

        // Assert.
        File.ReadAllBytes(Path.Combine(_save, "PLAYER"))[^1].ShouldBe((byte)0x77);
    }

    [Fact]
    public void Write_ExistingFile_KeepsOnlyTheOneBeforeItAsTheBackup()
    {
        // Arrange.
        var file = new SaveFolderPlayerFile(_save);
        file.Write(Parsed("FIRST"));
        file.Write(Parsed("SECOND"));
        byte[] second = File.ReadAllBytes(Path.Combine(_save, "PLAYER"));

        // Act.
        file.Write(Parsed("THIRD"));

        // Assert.
        File.ReadAllBytes(Path.Combine(_save, "PLAYER.bak")).ShouldBe(second);
        Directory.GetFiles(_save).Length.ShouldBe(2);
    }

    [Fact]
    public void Write_BackupThatCannotBeWritten_ThrowsAndLeavesTheFile()
    {
        // Arrange: a folder stands where the backup belongs.
        var file = new SaveFolderPlayerFile(_save);
        file.Write(Parsed("KEPT"));
        Directory.CreateDirectory(Path.Combine(_save, "PLAYER.bak"));
        byte[] before = File.ReadAllBytes(Path.Combine(_save, "PLAYER"));

        // Act.
        var error = Record.Exception(() => file.Write(Parsed("LOST")));

        // Assert.
        (error is IOException or UnauthorizedAccessException).ShouldBeTrue();
        File.ReadAllBytes(Path.Combine(_save, "PLAYER")).ShouldBe(before);
        Directory.GetFiles(_save).ShouldHaveSingleItem();
    }

    [Fact]
    public void WriteHead_Player_KeepsTheOneBeforeItAsTheBackup()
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
    public void WriteHead_SavedCopy_IsReplacedAndNotWrittenInPlace()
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
    public void WriteHead_SavedCopyThatIsTheGameFile_LeavesTheGameFileAlone()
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
    public void ReadHead_FileOnlyInTheGameFolder_ReadsItIgnoringLetterCase()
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
    public void ReadHead_FileShorterThanAsked_OrMissing_AnswersNull()
    {
        // Arrange.
        File.WriteAllBytes(Path.Combine(_game, "MAPX00"), [1, 2]);
        var store = new SaveOverlayStore(_game, _save);

        // Act and assert.
        store.ReadHead("MAPX00", 3).ShouldBeNull();
        store.ReadHead("MAPX99", 1).ShouldBeNull();
    }

    [Fact]
    public void ReadHead_Player_NeverComesFromTheGameFolder()
    {
        // Arrange.
        File.WriteAllBytes(Path.Combine(_game, "PLAYER"), Character("SHIPPED"));
        var store = new SaveOverlayStore(_game, _save);

        // Act and assert.
        store.ReadHead("PLAYER", 0x100).ShouldBeNull();
    }

    [Fact]
    public void WriteHead_GameFile_IsCopiedToTheSaveFolderAndTheOriginalIsLeftAlone()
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
    public void WriteHead_SecondWrite_ChangesTheSameSavedCopy()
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
    public void WriteHead_MissingFile_AnswersFalseAndCreatesNothing()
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
    public void WriteHead_PlayerWithNoSavedFile_AnswersFalse()
    {
        // Arrange: PLAYER is created by the character form, never copied from the game folder.
        File.WriteAllBytes(Path.Combine(_game, "PLAYER"), Character("SHIPPED"));
        var store = new SaveOverlayStore(_game, _save);

        // Act and assert.
        store.WriteHead("PLAYER", [1]).ShouldBeFalse();
    }

    [Fact]
    public void WriteHead_ReadOnlyGameFile_StillWritesTheCopy()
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

    [Fact]
    public void SaveIsInsideGame_SameInsideAndOutside_AreTold()
    {
        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, _game).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, Path.Combine(_game, "saves")).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, _game + "-saves").ShouldBeFalse();
        SaveOverlayStore.SaveIsInsideGame(_game, _save).ShouldBeFalse();
    }

    [Fact]
    public void SaveIsInsideGame_SaveFolderThroughALinkIntoTheGameFolder_IsInside()
    {
        // Arrange.
        string link = MakeFolderLink("link", _game);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, link).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, Path.Combine(link, "not", "there", "yet")).ShouldBeTrue();
    }

    [Fact]
    public void SaveIsInsideGame_GameFolderGivenThroughALink_IsStillRecognised()
    {
        // Arrange.
        string link = MakeFolderLink("link", _game);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(link, Path.Combine(_game, "saves")).ShouldBeTrue();
    }

    [Fact]
    public void SaveIsInsideGame_LinkThatLeadsOutside_IsOutside()
    {
        // Arrange: the link sits inside the game folder but what is written through it does not land there.
        Directory.CreateDirectory(_save);
        string link = MakeFolderLink(Path.Combine("game", "elsewhere"), _save);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, link).ShouldBeFalse();
    }

    [Fact]
    public void SaveIsInsideGame_SaveFolderGivenAsANetworkPathToThisPc_IsInside()
    {
        // Arrange.
        string network = NetworkPath(_game);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, network).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, Path.Combine(network, "not", "there", "yet")).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(_game, NetworkPath(_root)).ShouldBeFalse();
    }

    [Fact]
    public void SaveIsInsideGame_GameFolderGivenAsANetworkPathToThisPc_IsStillRecognised()
    {
        // Arrange.
        string network = NetworkPath(_game);

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(network, Path.Combine(_game, "saves")).ShouldBeTrue();
        SaveOverlayStore.SaveIsInsideGame(network, _save).ShouldBeFalse();
    }

    [Fact]
    public void SaveIsInsideGame_NetworkPathThroughALinkIntoAGameSubfolder_IsInside()
    {
        // Arrange.
        Directory.CreateDirectory(Path.Combine(_game, "sub"));
        MakeFolderLink("link", Path.Combine(_game, "sub"));
        string network = Path.Combine(NetworkPath(_root), "link");

        // Act and assert.
        SaveOverlayStore.SaveIsInsideGame(_game, network).ShouldBeTrue();
    }

    // The same folder reached through this PC's administrative share. Skips where there is no such thing.
    private static string NetworkPath(string folder)
    {
        string root = Path.GetPathRoot(folder)!;
        string network = OperatingSystem.IsWindows() ? $@"\\localhost\{root[0]}$\{folder[root.Length..]}" : string.Empty;
        Assert.SkipUnless(Directory.Exists(network), "This system gives no network path to its own drive.");
        return network;
    }

    private static PlayerRecord Parsed(string name)
    {
        PlayerRecord.TryRead(Character(name), out var record);
        return record!;
    }

    // A junction on Windows needs no special right; a symbolic link does.
    private string MakeFolderLink(string name, string target)
    {
        string link = Path.Combine(_root, name);
        if (OperatingSystem.IsWindows())
        {
            MakeLink("/J", link, target);
        }
        else
        {
            Directory.CreateSymbolicLink(link, target);
        }

        _links.Add(link);
        return link;
    }

    // A hard link on Windows, a symbolic link elsewhere: neither needs a special right, and a write in place through either changes the target.
    private static void MakeSecondName(string name, string target)
    {
        if (OperatingSystem.IsWindows())
        {
            MakeLink("/H", name, target);
        }
        else
        {
            File.CreateSymbolicLink(name, target);
        }
    }

    private static void MakeLink(string kind, string link, string target)
    {
        using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", ["/c", "mklink", kind, link, target]) { RedirectStandardOutput = true })!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        process.ExitCode.ShouldBe(0);
    }

    private static byte[] Character(string name)
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        System.Text.Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        return bytes;
    }
}
