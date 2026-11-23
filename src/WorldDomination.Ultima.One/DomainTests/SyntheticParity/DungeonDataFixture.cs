using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

/// <summary>Invented data in the OUT table format. No bytes are taken from a game installation.</summary>
internal static class DungeonDataFixture
{
    private const int Data = 0xd680;
    private const int FakeName = 0x3200, FakeSprite = 0x2600, ShortMonster = 0x2b00, LongMonster = 0x2b10;

    internal static byte[] Create(
        int location = 49,
        byte x = 0,
        byte y = 1)
    {
        var file = new byte[69858];
        "MZ"u8.CopyTo(file);
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(8), 32);
        // Synthetic tables: routine tests suppress spawns and chases, not food cadence.
        Word(file, 0x17a4, 0, 1);
        Word(file, 0x26de, 0, 1);
        WriteTable(file, 0x36f8, [2, 3, 3, 4, 5, 6, 11, 0]);
        for (int type = 0; type < 17; type++)
        {
            Word(file, 0x368c, type, 1);
        }
        OutMessageFixture.Write(file);
        file.AsSpan(Data + 0x18c8, 168).Fill(0xff);
        file[Data + 0x18c8 + location - 1] = x;
        file[Data + 0x191c + location - 1] = y;

        for (int index = 49; index <= 84; index++)
        {
            Word(file, 0x307c, index, FakeName);
        }

        "QA Cellar\0"u8.CopyTo(file.AsSpan(Data + FakeName));
        // Overworld monster names (DS:2ab8): tile 19 is short and tile 25 long, so both 81fc layouts are reachable.
        for (int index = 0; index < 15; index++)
        {
            Word(file, 0x2ab8, index, index == 3 ? LongMonster : ShortMonster);
        }

        "QA imp\0"u8.CopyTo(file.AsSpan(Data + ShortMonster));
        "QA long archer\0"u8.CopyTo(file.AsSpan(Data + LongMonster));
        WriteTable(file, 0x3808, [0, 60, 92, 112, 126, 140]);
        WriteTable(file, 0x3814, [0, 24, 44, 54, 62, 69]);
        WriteTable(file, 0x24bc, [90, 92, 94, 96, 98]);
        for (int i = 0; i < 16; i++)
        {
            Word(file, 0x3820, i, 2 + 2 * (i % 4));
            Word(file, 0x3840, i, 2 + 2 * (i / 4));
        }

        byte[] up = [0x7e, 0xfc, 0x00, 0x04, 0x00, 0x7f];
        byte[] down = [0x7e, 0xfc, 0x02, 0x04, 0x02, 0x7f];
        byte[] vertical = [0x7e, 0x00, 0xfc, 0x00, 0x04, 0x7f];
        byte[] horizontal = [0x7e, 0xfc, 0x04, 0x04, 0x04, 0x7f];
        WriteSprite(file, 11, [0x7e, 0x00, 0x20, 0x7f]);
        WriteSprite(file, 25, [0x7e, 0x01, 0x20, 0x7f]);
        WriteSprite(file, 26, up);
        WriteSprite(file, 27, down);
        WriteSprite(file, 28, vertical);
        WriteSprite(file, 29, horizontal);
        return file;
    }

    internal static byte[] ReadAsset(string file) => file switch
    {
        "OUT.EXE" => Create(),
        "MAP.BIN" => OverworldDataFixture.CreateMap(),
        "EGATILES.BIN" => OverworldDataFixture.CreateMapTiles(VideoAdapter.Ega),
        _ => throw new FileNotFoundException(file)
    };

    internal static TimeProvider Clock => new FixtureClock();

    internal static TimeProvider ClockAt(int milliseconds) => new FixtureClock(milliseconds);

    private static void WriteSprite(byte[] file, int id, ReadOnlySpan<byte> sprite)
    {
        int offset = FakeSprite + id * 8;
        Word(file, 0x2480, id, offset);
        sprite.CopyTo(file.AsSpan(Data + offset));
    }

    private static void WriteTable(byte[] file, int offset, ReadOnlySpan<int> words)
    {
        for (int i = 0; i < words.Length; i++)
        {
            Word(file, offset, i, words[i]);
        }
    }

    private static void Word(
        byte[] file,
        int offset,
        int index,
        int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(Data + offset + index * 2), (ushort)value);

    private sealed class FixtureClock(int milliseconds = 0) : TimeProvider
    {
        /// <inheritdoc/>
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        /// <inheritdoc/>
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddMilliseconds(milliseconds);
    }
}
