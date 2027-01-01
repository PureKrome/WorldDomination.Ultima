using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Launcher.DomainTests.UltimaTwo.Domain.Saves.PlayerRecordTests;

/// <summary>The Ultima II Domain pieces the launcher shares: settings location, game file lookup, map file names and the player record.</summary>
public sealed class NameTests
{
    [Fact]
    public void Name_GivenTwelveCharactersWithoutANul_ShouldReadAllTwelve()
    {
        var file = new byte[PlayerRecord.RecordSize];
        "ABCDEFGHIJKL"u8.CopyTo(file);
        file[12] = (byte)'Z';

        PlayerRecord.TryRead(file, out var record).ShouldBeTrue();

        record!.Name.ShouldBe("ABCDEFGHIJKL");
        record.HasCharacter.ShouldBeTrue();
    }
}
