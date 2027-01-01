namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class OutVerbatimFixture
{
    internal const int Class = 0x12, Wisdom = 0x20, Intelligence = 0x22, Seed = 0x32, Sound = 0x38;

    internal const int FirstObject = 0xc4, ObjectCount = 0xaa, ReadiedSpell = 0x2c, SpellsOwned = 0x80;

    internal const int Cleric = 1, ShortMonster = 27, LongMonster = 25;

    internal static List<string> Printed(string prefix, int gain, int nameLength)
    {
        var lines = new List<string>();
        var writer = new OutLineWriter(lines);
        writer.Print(prefix);
        writer.Coins(gain, nameLength);
        return lines;
    }

    internal static OutSession Start(byte[] record) =>
        OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => Grass(),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);

    // A cleric at (57,22) with a monster of the given tile on the square to the east (and one tile under the player
    // when a vehicle tile is asked for).
    internal static byte[] Player(int spell, int owned, int tile, int hits, int objects = 1)
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, ObjectCount, 0);
        Word(record, 0x18, 20);
        Word(record, 0x1a, 50);
        Word(record, Seed, unchecked((ushort)-(0x1eb % 999)));
        Word(record, 0x34, 57);
        Word(record, 0x36, 22);
        Word(record, 0xb4, 10);
        Word(record, 0xb8, 57);
        Word(record, 0xba, 22);
        Word(record, Sound, 1);
        Word(record, ReadiedSpell, spell);
        Word(record, SpellsOwned + 2 * spell, owned);
        Word(record, Class, Cleric);
        Word(record, Wisdom, 0);
        Word(record, Intelligence, 30);
        if (objects == 0)
        {
            return record;
        }

        int x = tile is >= 11 and <= 18 ? 57 : 58;
        Word(record, ObjectCount, 1);
        Word(record, FirstObject, tile);
        Word(record, FirstObject + 4, x);
        Word(record, FirstObject + 6, 22);
        Word(record, FirstObject + 8, hits);
        return record;
    }

    internal static OutSession StartDungeon(Action<byte[]>? patch = null)
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, Seed, 0);
        Word(record, 0x34, 48);
        Word(record, 0x36, 11);
        Word(record, Sound, 1);
        Word(record, 0xb8, 48);
        Word(record, 0xba, 11);
        patch?.Invoke(record);
        var session = OutSession.Start(new(VideoAdapter.Ega, 2), (file, _) => file switch
        {
            "PLAYER2.U1" => record,
            _ => DungeonDataFixture.ReadAsset(file)
        }, DungeonDataFixture.Clock);
        session.EnterDungeon();
        return session;
    }

    internal static byte[] Grass()
    {
        var map = new byte[13104];
        map.AsSpan().Fill(0x11);
        return map;
    }

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);
}
