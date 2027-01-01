using static WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests.PlayerRecordFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests;

public sealed class WriteIntoTests
{
    [Fact]
    public void WriteInto_GivenAnExistingFile_ShouldReplaceTheRecordAndKeepTheTail()
    {
        // Arrange.
        var file = File384("OLD");
        file[0x180 - 1] = 0x7e;
        file[0xff] = 0x55;
        PlayerRecord.TryRead(File384("NEW"), out var record);

        // Act.
        var written = record!.WriteInto(file);

        // Assert.
        written.Length.ShouldBe(PlayerRecord.FileSize);
        written[..PlayerRecord.RecordSize].ShouldBe(record.ToBytes());
        written[PlayerRecord.RecordSize..].ShouldBe(file[PlayerRecord.RecordSize..]);
        file[0xff].ShouldBe((byte)0x55);
    }

    [Fact]
    public void WriteInto_GivenAShortOrEmptyFile_ShouldExtendToTheRecord()
    {
        // Arrange.
        PlayerRecord.TryRead(File384("NEW"), out var record);

        // Act.
        var written = record!.WriteInto([]);

        // Assert.
        written.ShouldBe(record.ToBytes());
    }

    [Fact]
    public void WriteInto_GivenAWholeRecordReadFromAFile_ShouldBeUnchangedIncludingUnreferencedBytes()
    {
        // Arrange.
        var file = File384("HERO");
        for (int i = 0xb0; i < PlayerRecord.RecordSize; i++)
        {
            file[i] = (byte)i;
        }

        // Act.
        PlayerRecord.TryRead(file, out var record);
        var written = record!.WriteInto(file);

        // Assert.
        written.ShouldBe(file);
    }
}
