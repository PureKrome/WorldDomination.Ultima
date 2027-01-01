namespace WorldDomination.Ultima.Two.DomainTests.Commands.ZtatusCommandTests;

internal static class ZtatusFixture
{
    internal static PlayerRecord Character(Action<byte[]> edit)
    {
        var record = new byte[PlayerRecord.RecordSize];
        "ABC"u8.CopyTo(record);
        edit(record);
        PlayerRecord.TryRead(record, out var character);
        return character!;
    }
}
