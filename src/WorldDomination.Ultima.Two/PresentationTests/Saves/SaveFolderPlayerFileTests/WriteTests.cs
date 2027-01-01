using WorldDomination.Ultima.Two.PresentationTests.Saves.SaveOverlayStoreTests;

namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SaveFolderPlayerFileTests;

public sealed class WriteTests : SaveFilesTestsBase
{
    [Fact]
    public void Write_GivenNoFileYet_ShouldCreateTheFolderAndAFileOfTheShippedShape()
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
    public void Write_GivenAnExistingFile_ShouldKeepItsTail()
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
    public void Write_GivenAnExistingFile_ShouldKeepOnlyTheOneBeforeItAsTheBackup()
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
    public void Write_GivenABackupThatCannotBeWritten_ShouldThrowAndLeaveTheFile()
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
}
