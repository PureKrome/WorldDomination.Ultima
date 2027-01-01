using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Saves.PlayerRecordTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class WriteIntoTests
{
    [Fact]
    public void WriteInto_GivenAShortFile_ShouldExtendItToTheRecordAndKeepALongTail()
    {
        PlayerRecord.TryRead("HERO"u8.ToArray().Concat(new byte[PlayerRecord.RecordSize - 4]).ToArray(), out var record).ShouldBeTrue();
        var existing = new byte[PlayerRecord.FileSize];
        existing[PlayerRecord.RecordSize] = 0x1a;

        record!.WriteInto(new byte[10]).Length.ShouldBe(PlayerRecord.RecordSize);
        var written = record.WriteInto(existing);

        written.Length.ShouldBe(PlayerRecord.FileSize);
        written[PlayerRecord.RecordSize].ShouldBe((byte)0x1a);
        written[0].ShouldBe((byte)'H');
        record.ToBytes().Length.ShouldBe(PlayerRecord.RecordSize);
    }
}
