using WorldDomination.Ultima.Two.Domain.Saves;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

public sealed class SaveFilesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "u2-presentation-" + Guid.NewGuid().ToString("N"));
    private readonly string _game;
    private readonly string _save;

    public SaveFilesTests()
    {
        _game = Path.Combine(_root, "game");
        _save = Path.Combine(_root, "save");
        Directory.CreateDirectory(_game);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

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
        File.Exists(Path.Combine(_save, "PLAYER.tmp")).ShouldBeFalse();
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

    private static byte[] Character(string name)
    {
        var bytes = new byte[PlayerRecord.RecordSize];
        System.Text.Encoding.ASCII.GetBytes(name).CopyTo(bytes, 0);
        return bytes;
    }
}
