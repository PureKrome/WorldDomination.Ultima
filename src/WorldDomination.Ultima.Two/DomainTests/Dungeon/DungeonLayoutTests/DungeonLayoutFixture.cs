namespace WorldDomination.Ultima.Two.DomainTests.Dungeon.DungeonLayoutTests;

internal static class DungeonLayoutFixture
{
    internal static byte[] File(Action<byte[]>? edit = null)
    {
        var bytes = new byte[DungeonMap.Size + 0x80];
        edit?.Invoke(bytes);
        return bytes;
    }
}
