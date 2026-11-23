using System.Buffers.Binary;
using System.Text;

namespace WorldDomination.Ultima.One.Domain.Out;

internal sealed class OutExecutable(byte[] data)
{
    internal const string FileName = "OUT.EXE";
    // OUT 0000 loads relocated DS: the listing maps CS to 1000 and DS to 1d48.
    private const int HeaderSize = 0x200, DataOffset = HeaderSize + (0x1d48 - 0x1000) * 16, DataSize = 0x3a62;
    internal const int ReadLimit = DataOffset + DataSize;
    // The last fixed table is the 25 dungeon monster name pointers at DS:3930.
    internal const int MinimumLength = DataOffset + 0x3930 + 25 * sizeof(short);
    private const int LocationX = 0x18c8, LocationY = 0x191c, LocationNames = 0x307c, ContinentNames = 0x3174;
    private const int MonsterNames = 0x2ab8, SkullBitmap = 0x1a14;
    internal const int SkullRows = 95, SkullWords = 4;
    internal const int FirstCastle = 33, FirstLandmark = 41, FirstDungeon = 49, LastLocation = 84;

    internal static OutExecutable? Read(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= MinimumLength && bytes.StartsWith("MZ"u8)
        && BinaryPrimitives.ReadUInt16LittleEndian(bytes[8..]) * 16 == HeaderSize
            ? new(bytes[DataOffset..Math.Min(bytes.Length, ReadLimit)].ToArray())
            : null;

    internal int LocationAt((int X, int Y) point)
    {
        for (int i = 0; i < LastLocation; i++)
        {
            if (data[LocationX + i] == point.X && data[LocationY + i] == point.Y)
            {
                return i + 1;
            }
        }

        return 0;
    }

    internal string? LocationName(int location) => Text(LocationNames, location);

    /// <summary>The continent suffix table at DS:3174 ("of Lord British"), indexed by continent_of.</summary>
    internal string? ContinentName(int continent) => Text(ContinentNames, continent);

    /// <summary>The death bitmap drawn by OUT 1000:ab9d; inside the minimum length.</summary>
    internal ReadOnlySpan<byte> Skull => data.AsSpan(SkullBitmap, SkullRows * SkullWords * sizeof(ushort));

    /// <summary>Overworld monster name for tiles 19–48, as looked up by OUT 1000:0742.</summary>
    internal string? MonsterName(int tile) => tile is >= 19 and <= 48 ? Text(MonsterNames, (tile - 19) / 2) : null;

    /// <summary>The NUL-terminated string at a data segment offset, as passed to a043; empty when out of range.</summary>
    internal string TextAt(int offset)
    {
        if ((uint)offset >= (uint)data.Length)
        {
            return "";
        }

        var bytes = data.AsSpan(offset);
        int end = bytes.IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? bytes : bytes[..end]);
    }

    /// <summary>The string a pointer table entry refers to, as passed to a043; empty when out of range.</summary>
    internal string TableText(int table, int index) => TextAt(Word(table, index));

    private string? Text(int table, int index)
    {
        var bytes = FromPointer(table, index);
        int end = bytes[..Math.Min(bytes.Length, 41)].IndexOf((byte)0);
        return end > 0 ? Encoding.ASCII.GetString(bytes[..end]) : null;
    }

    /// <summary>The byte at a data segment offset; zero when out of range.</summary>
    internal int ByteAt(int offset) => (uint)offset < (uint)data.Length ? data[offset] : 0;

    internal short SignedWord(int offset) => BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(offset));

    internal int Word(int table, int index) =>
        BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(table + 2 * index));

    internal ReadOnlySpan<byte> FromPointer(int table, int index)
    {
        int offset = Word(table, index);
        return offset < data.Length ? data.AsSpan(offset) : [];
    }
}
