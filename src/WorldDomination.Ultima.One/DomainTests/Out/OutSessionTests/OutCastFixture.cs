namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class OutCastFixture
{
    internal const int Wisdom = 0x20, Intelligence = 0x22, Class = 0x12, HitPoints = 0x16, Food = 0x28;

    internal const int ReadiedSpell = 0x2c, SpellsOwned = 0x80, Seed = 0x32, Sound = 0x38;

    internal const int FirstObject = 0xc4, ObjectCount = 0xaa;

    internal const int Monster = 19, Wizard = 2, Cleric = 1;

    internal const int MissSeed = 0, PassSeed = 2896; // Seeds found by running the fixture: the first draw is above 25 and 50, or below 25.

    internal static byte[] Flash()
    {
        byte[] record = Player(0, owned: 0);
        AddObject(record, 1, 0x31, 58, 22, 5);
        return record;
    }

    internal static byte[] Cell(OutSession session, int column, int row)
    {
        byte[] pixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];
        session.DrawView(pixels);
        byte[] cell = new byte[16 * 16];
        for (int y = 0; y < 16; y++)
        {
            pixels.AsSpan((row * 16 + y) * OutSession.ViewWidth + column * 16, 16).CopyTo(cell.AsSpan(y * 16));
        }

        return cell;
    }

    // play_sound blocks for the routine's length: the pulse loops at 4 microseconds, in 18.2 Hz timer ticks.
    internal static int SoundTicks(int id) => (int)Math.Ceiling(
        OutSounds.Pulses(id).Sum(pulse => pulse.Loops) * OutSounds.LoopSeconds * 1_193_182.0 / 65_536);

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

    internal static byte[] Player(int spell, int owned)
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
        return record;
    }

    internal static void AddObject(byte[] record, int index, int tile, int x, int y, int hits)
    {
        int offset = FirstObject + (index - 1) * 16;
        Word(record, ObjectCount, index);
        Word(record, offset, tile);
        Word(record, offset + 4, x);
        Word(record, offset + 6, y);
        Word(record, offset + 8, hits);
    }

    internal static byte[] Grass()
    {
        var map = new byte[13104];
        map.AsSpan().Fill(0x11);
        return map;
    }

    internal static int Owned(OutSession session, int spell) =>
        (short)Read(session.CaptureTransfer().Record.Bytes, SpellsOwned + 2 * spell);

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    internal static int Read(ReadOnlySpan<byte> bytes, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(bytes[offset..]);
}
