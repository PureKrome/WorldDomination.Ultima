using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>Invented sessions in the DOS file shapes; no original asset is read.</summary>
internal static class SyntheticScenes
{
    internal const int RecordSize = 820;
    private const int MapBytes = 13104;

    /// <summary>A glyph source whose every character fills its whole 8 x 8 cell.</summary>
    internal sealed class SolidGlyphs : IGlyphSource
    {
        private static readonly byte[] Mask = [.. Enumerable.Repeat((byte)0xff, 8)];

        public ReadOnlySpan<byte> GetMask(char character, out int top)
        {
            top = 0;
            return Mask;
        }
    }

    /// <summary>A glyph source with no ink, so only the furniture shows.</summary>
    internal sealed class BlankGlyphs : IGlyphSource
    {
        public ReadOnlySpan<byte> GetMask(char character, out int top)
        {
            top = 0;
            return [];
        }
    }

    /// <summary>A GEN session on a fresh save directory under a temporary folder.</summary>
    internal static GenSession Gen(VideoAdapter adapter, DirectoryInfo scratch)
    {
        string saves = Path.Combine(scratch.FullName, "saves");
        string install = Path.Combine(scratch.FullName, "install");
        Directory.CreateDirectory(saves);
        Directory.CreateDirectory(install);
        return new GenSession(new GenHandoff(adapter, null), new PlayerSlotStorage(saves, install));
    }

    internal static void Word(byte[] bytes, int offset, int value) =>
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);

    /// <summary>A record for a walker at a map point with one object (the player) in the table.</summary>
    internal static byte[] Record(int x, int y, int hits = 150, int food = 200)
    {
        var record = new byte[RecordSize];
        "QA Walker"u8.CopyTo(record);
        Word(record, 0x16, hits);
        Word(record, 0x28, food);
        Word(record, 0x32, 0x1234);
        Word(record, 0x54, ushort.MaxValue);
        Word(record, 0x60, ushort.MaxValue);
        Word(record, 0x80, ushort.MaxValue);
        Word(record, 0x96, ushort.MaxValue);
        Word(record, 0xaa, 1);
        Word(record, 0xb4, 10);
        Word(record, 0xb6, 1);
        foreach (int offset in new[] { 0x34, 0xb8 })
        {
            Word(record, offset, x);
            Word(record, offset + 2, y);
        }

        return record;
    }

    /// <summary>An OUT session on an all-grass overworld with synthetic EGA tiles.</summary>
    internal static OutSession Out(byte[] record, PlayerSlotStorage? storage = null)
    {
        var map = new byte[MapBytes];
        Array.Fill(map, (byte)0x11);
        var handoff = new OutHandoff(VideoAdapter.Ega, 2);
        byte[] Read(string file, int size) => file switch
        {
            "PLAYER2.U1" => record,
            "MAP.BIN" => map,
            _ => new byte[size]
        };
        return storage is null
            ? OutSession.Start(handoff, Read, new FixedClock())
            : OutSession.Start(handoff, storage, Read, new FixedClock());
    }

    private sealed class FixedClock : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
    }
}
