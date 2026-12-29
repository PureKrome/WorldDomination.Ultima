using System.Buffers.Binary;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

/// <summary>Provides a synthetic player record for read-side parity checks.</summary>
internal static class PlayerRecordFixture
{
    // docs/ultima1/formats.md: player record, including object table entry zero.
    private const int RecordSize = 820;
    private const int HitPointsOffset = 0x16;
    private const int FoodOffset = 0x28;
    private const int SeedOffset = 0x32;
    private const int XOffset = 0x34;
    private const int YOffset = 0x36;
    private const int SkinOwnedOffset = 0x54;
    private const int HandsOwnedOffset = 0x60;
    private const int PrayerOwnedOffset = 0x80;
    private const int WalkingOwnedOffset = 0x96;
    private const int ObjectCountOffset = 0xaa;
    private const int TurnCounterOffset = 0xac;
    private const int PlayerObjectTileOffset = 0xb4;
    private const int PlayerObjectTerrainOffset = 0xb6;
    private const int PlayerObjectXOffset = 0xb8;
    private const int PlayerObjectYOffset = 0xba;
    private const ushort FootTile = 10;
    private const ushort GrassTile = 1;

    internal const ushort StartX = 0;
    internal const ushort StartY = 1;
    internal const ushort HitPoints = 150;
    internal const ushort Food = 200;
    internal const ushort Seed = 0x1234;
    internal const uint Turns = 0x00010203;

    /// <summary>Creates a fresh record for a character on foot, without initializing or writing a save.</summary>
    internal static byte[] Create()
    {
        var record = new byte[RecordSize];
        "QA Walker"u8.CopyTo(record);
        WriteWord(record, HitPointsOffset, HitPoints);
        WriteWord(record, FoodOffset, Food);
        WriteWord(record, SeedOffset, Seed);
        WriteWord(record, XOffset, StartX);
        WriteWord(record, YOffset, StartY);
        WriteWord(record, SkinOwnedOffset, ushort.MaxValue);
        WriteWord(record, HandsOwnedOffset, ushort.MaxValue);
        WriteWord(record, PrayerOwnedOffset, ushort.MaxValue);
        WriteWord(record, WalkingOwnedOffset, ushort.MaxValue);
        WriteWord(record, ObjectCountOffset, 1);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(TurnCounterOffset), Turns);
        WriteWord(record, PlayerObjectTileOffset, FootTile);
        WriteWord(record, PlayerObjectTerrainOffset, GrassTile);
        WriteWord(record, PlayerObjectXOffset, StartX);
        WriteWord(record, PlayerObjectYOffset, StartY);
        return record;
    }

    /// <summary>Writes a 16-bit little-endian field at the specified record offset.</summary>
    private static void WriteWord(byte[] record, int offset, ushort value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(offset), value);
}
