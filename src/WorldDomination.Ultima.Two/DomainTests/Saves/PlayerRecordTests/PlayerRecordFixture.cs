namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests;

internal static class PlayerRecordFixture
{
    internal static byte[] File384(string name)
    {
        var file = new byte[PlayerRecord.FileSize];
        Encoding.ASCII.GetBytes(name).CopyTo(file, 0);
        file[0x100] = 0x1a;
        return file;
    }
}
