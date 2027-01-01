namespace WorldDomination.Ultima.One.DomainTests.Out.OutSessionTests;

internal static class OverworldSurvivalFixture
{
    // The DS:1a14 skull bitmap has 3938 set bits.
    internal const int SkullPixels = 3938;

    internal const int FirstObject = 0xc4, ObjectStride = 16;

    internal const int SeedAtFixtureMidnight = unchecked((ushort)-(0x1eb % 999));

    internal const uint StartingTurns = PlayerRecordFixture.Turns;

    internal static byte[] ObjectView(int tile, int x, int vehicle = 0)
    {
        byte[] record = Player(vehicle);
        AddObject(record, 1, tile, x, 22, 10);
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

    // Ticks the animation to its end, counting them.
    internal static int RunAnimation(OutSession session)
    {
        int ticks = 0;
        while (session.IsAnimating)
        {
            session.AdvanceDosTimerTick();
            ticks++;
        }

        return ticks;
    }

    // play_sound blocks for the routine's length: the pulse loops at 4 microseconds, in 18.2 Hz timer ticks.
    internal static int SoundTicks(int id) => (int)Math.Ceiling(
        OutSounds.Pulses(id).Sum(pulse => pulse.Loops) * OutSounds.LoopSeconds * 1_193_182.0 / 65_536);

    internal static void Advance(OutSession session, int ticks)
    {
        for (int i = 0; i < ticks; i++)
        {
            session.AdvanceDosTimerTick();
        }
    }

    internal static OutSession Start(byte[] record, byte[]? map = null) =>
        OutSession.Start(
            new(VideoAdapter.Ega, 2),
            (file, _) => file switch
            {
                "PLAYER2.U1" => record,
                "MAP.BIN" => map ?? Grass(),
                _ => DungeonDataFixture.ReadAsset(file)
            },
            DungeonDataFixture.Clock);

    internal static byte[] Player(int vehicle = 0)
    {
        byte[] record = PlayerRecordFixture.Create();
        Word(record, 0xaa, 0);
        Word(record, 0x18, 20);
        Word(record, 0x1a, 50);
        Word(record, 0x30, vehicle);
        Word(record, 0x32, SeedAtFixtureMidnight);
        Word(record, 0x34, 57);
        Word(record, 0x36, 22);
        Word(record, 0xb4, 10 + vehicle);
        Word(record, 0xb8, 57);
        Word(record, 0xba, 22);
        return record;
    }

    internal static void AddObject(
        byte[] record,
        int index,
        int tile,
        int x,
        int y,
        int hits)
    {
        int offset = FirstObject + (index - 1) * ObjectStride;
        Word(record, 0xaa, index);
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

    internal static void Word(byte[] record, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(offset), (ushort)value);

    internal static int Read(ReadOnlySpan<byte> record, int offset) =>
        BinaryPrimitives.ReadUInt16LittleEndian(record[offset..]);
}
