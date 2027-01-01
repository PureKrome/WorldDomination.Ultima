using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Saves.PlayerRecordTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class TryReadTests
{
    [Fact]
    public void TryRead_GivenAFileShorterThanTheRecord_ShouldReturnFalse()
    {
        PlayerRecord.TryRead(new byte[PlayerRecord.RecordSize - 1], out var record).ShouldBeFalse();

        record.ShouldBeNull();
    }
}
