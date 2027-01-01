namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class OutFurnitureFixture
{
    internal static OutSession Start()
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0xaa, 0);
        Word(record, 0x38, 1);
        var map = new byte[13104];
        map.AsSpan().Fill(0x11);
        return OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => map,
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);
    }

    internal static OutSession StartDungeon()
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0x32, 0);
        Word(record, 0x34, 48);
        Word(record, 0x36, 11);
        Word(record, 0xb8, 48);
        Word(record, 0xba, 11);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            _ => DungeonDataFixture.ReadAsset(file)
        }, DungeonDataFixture.Clock);
        session.EnterDungeon();
        return session;
    }

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);
}
