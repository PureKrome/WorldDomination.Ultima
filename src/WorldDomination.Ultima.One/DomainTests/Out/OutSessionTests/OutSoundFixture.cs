namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class OutSoundFixture
{
    internal static OutSession StartDungeon(Action<byte[]> patch)
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0x32, 0);
        Word(record, 0x34, 48);
        Word(record, 0x36, 11);
        Word(record, 0x38, 1);
        Word(record, 0xb8, 48);
        Word(record, 0xba, 11);
        patch(record);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            _ => DungeonDataFixture.ReadAsset(file)
        }, DungeonDataFixture.Clock);
        session.EnterDungeon();
        return session;
    }

    internal static OutSession Start(bool soundOn, byte[]? map = null, int vehicle = 0, int food = 80) =>
        OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => Player(soundOn, vehicle, food),
            "MAP.BIN" => map ?? Grass(),
            _ => new byte[6656]
        }, DungeonDataFixture.Clock); // A fixed clock keeps the overworld spawn rolls repeatable.

    internal static byte[] Player(bool soundOn, int vehicle, int food = 80)
    {
        var record = new byte[820];
        "Scout"u8.CopyTo(record);
        Word(record, 0x16, 500);
        Word(record, 0x28, food);
        Word(record, 0x30, vehicle);
        Word(record, 0x34, 20);
        Word(record, 0x36, 30);
        Word(record, 0x38, soundOn ? 1 : 0);
        Word(record, 0xaa, 0);
        Word(record, 0xb4, 10 + vehicle);
        Word(record, 0xb4 + 4, 20);
        Word(record, 0xb4 + 6, 30);
        return record;
    }

    internal static void Word(byte[] record, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(offset), (ushort)value);

    internal static byte[] Grass()
    {
        var map = new byte[13104];
        Array.Fill(map, (byte)0x11);
        return map;
    }
}
