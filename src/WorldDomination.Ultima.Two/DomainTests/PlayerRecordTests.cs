using System.Text;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests;

public sealed class PlayerRecordTests
{
    private static byte[] File384(string name)
    {
        var file = new byte[PlayerRecord.FileSize];
        Encoding.ASCII.GetBytes(name).CopyTo(file, 0);
        file[0x100] = 0x1a;
        return file;
    }

    [Fact]
    public void Sizes_Record_AreTheFaithfulOnes()
    {
        // Arrange and act and assert.
        PlayerRecord.RecordSize.ShouldBe(0x100);
        PlayerRecord.FileSize.ShouldBe(0x180);
        PlayerRecord.NameLength.ShouldBe(12);
    }

    [Fact]
    public void Empty_Record_HasNoCharacter()
    {
        // Arrange and act.
        var record = PlayerRecord.Empty;

        // Assert.
        record.HasCharacter.ShouldBeFalse();
        record.Name.ShouldBeEmpty();
        record.ToBytes().Length.ShouldBe(PlayerRecord.RecordSize);
    }

    [Fact]
    public void TryRead_FullFile_ReadsNameAndOnlyTheFirst0x100Bytes()
    {
        // Arrange.
        var file = File384("HERO");

        // Act.
        bool read = PlayerRecord.TryRead(file, out var record);

        // Assert.
        read.ShouldBeTrue();
        record.ShouldNotBeNull().HasCharacter.ShouldBeTrue();
        record.Name.ShouldBe("HERO");
        record.ToBytes().ShouldBe(file[..PlayerRecord.RecordSize]);
    }

    [Fact]
    public void Name_TwelveCharactersWithoutNul_IsNotCutShort()
    {
        // Arrange.
        var bytes = new byte[PlayerRecord.RecordSize];
        Encoding.ASCII.GetBytes("ABCDEFGHIJKL").CopyTo(bytes, 0);
        bytes[PlayerRecord.NameLength] = (byte)'X';

        // Act.
        PlayerRecord.TryRead(bytes, out var record);

        // Assert.
        record.ShouldNotBeNull().Name.ShouldBe("ABCDEFGHIJKL");
    }

    [Fact]
    public void TryRead_ShortFile_Fails()
    {
        // Arrange and act.
        bool read = PlayerRecord.TryRead(new byte[PlayerRecord.RecordSize - 1], out var record);

        // Assert.
        read.ShouldBeFalse();
        record.ShouldBeNull();
    }

    [Fact]
    public void ToBytes_ReturnsACopy()
    {
        // Arrange.
        PlayerRecord.TryRead(File384("A"), out var record);

        // Act.
        record!.ToBytes()[0] = 0;

        // Assert.
        record.HasCharacter.ShouldBeTrue();
    }

    [Fact]
    public void WriteInto_ExistingFile_ReplacesTheRecordAndKeepsTheTail()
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
    public void WriteInto_ShortOrEmptyFile_ExtendsToTheRecord()
    {
        // Arrange.
        PlayerRecord.TryRead(File384("NEW"), out var record);

        // Act.
        var written = record!.WriteInto([]);

        // Assert.
        written.ShouldBe(record.ToBytes());
    }

    [Fact]
    public void RoundTrip_WholeRecord_IsUnchangedIncludingUnreferencedBytes()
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
