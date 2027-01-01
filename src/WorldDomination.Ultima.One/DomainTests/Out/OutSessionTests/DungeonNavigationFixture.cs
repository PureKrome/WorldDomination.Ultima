namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class DungeonNavigationFixture
{
    internal static byte Pixel(byte[] pixels, int x, int y) => pixels[(y - 8) * 304 + x - 8];

    internal static OutSession StartDosVector()
    {
        byte[] record = PlayerRecordFixture.Create();
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x32), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x34), 48);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0x36), 11);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0xb8), 48);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(0xba), 11);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0xac), 100);
        return Start(record);
    }

    // The player stands on dungeon 49 at (48,11) unless the record says otherwise.
    internal static OutSession Start(
        byte[]? record = null,
        TimeProvider? clock = null) => OutSession.Start(
        new OutHandoff(VideoAdapter.Ega, 2),
        (file, _) => file switch
        {
            "PLAYER2.U1" => record ?? InteriorDataFixture.Player(48, 11),
            _ => DungeonDataFixture.ReadAsset(file)
        },
        clock ?? DungeonDataFixture.Clock);
}
