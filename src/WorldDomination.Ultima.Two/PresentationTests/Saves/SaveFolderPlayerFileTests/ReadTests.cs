using WorldDomination.Ultima.Two.PresentationTests.Saves.SaveOverlayStoreTests;

namespace WorldDomination.Ultima.Two.PresentationTests.Saves.SaveFolderPlayerFileTests;

public sealed class ReadTests : SaveFilesTestsBase
{
    [Fact]
    public void Read_GivenNoSaveFolder_ShouldAnswerABlankRecord()
    {
        // Act.
        var record = new SaveFolderPlayerFile(_save).Read();

        // Assert.
        record.ShouldNotBeNull();
        record.HasCharacter.ShouldBeFalse();
    }

    [Fact]
    public void Read_GivenNoPlayerFileButOneInTheGameFolder_ShouldStillAnswerBlank()
    {
        // Arrange: the shipped PLAYER must never be taken for the player's character.
        File.WriteAllBytes(Path.Combine(_game, "PLAYER"), Character("SHIPPED"));

        // Act.
        var record = new SaveFolderPlayerFile(_save).Read();

        // Assert.
        record!.HasCharacter.ShouldBeFalse();
    }

    [Fact]
    public void Read_GivenAShortFile_ShouldPadItWithZeros()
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
    public void Read_GivenAFileThatCannotBeOpened_ShouldAnswerNull()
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
}
