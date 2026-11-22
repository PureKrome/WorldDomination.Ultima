using System.Buffers.Binary;
using System.Text;

namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed class DungeonData(byte[] data)
{
    internal const string FileName = "OUT.EXE";
    // OUT 0000 loads relocated DS: the listing maps CS to 1000 and DS to 1d48.
    private const int HeaderSize = 0x200, DataOffset = HeaderSize + (0x1d48 - 0x1000) * 16, DataSize = 0x3a62;
    internal const int FileSize = DataOffset + DataSize;
    private const int LocationX = 0x18c8, LocationY = 0x191c, LocationNames = 0x307c;
    private const int SpritePointers = 0x2480, SpriteOrigins = 0x24bc;
    private const int ViewX = 0x3808, ViewY = 0x3814, BlockX = 0x3820, BlockY = 0x3840;
    internal const int FirstDungeon = 49, LastLocation = 84, BlockCount = 16;
    internal const int Chest = 11, Coffin = 25, Up = 26, Down = 27, Vertical = 28, Horizontal = 29;
    internal const byte PenUp = 0x7e, SpriteEnd = 0x7f;

    internal static DungeonData? Read(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != FileSize || !bytes.StartsWith("MZ"u8)
            || BinaryPrimitives.ReadUInt16LittleEndian(bytes[8..]) * 16 != HeaderSize)
        {
            return null;
        }

        var result = new DungeonData(bytes[DataOffset..].ToArray());
        return result.ValidTables() ? result : null;
    }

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

    internal string Name(int location)
    {
        var name = NameBytes(location);
        return Encoding.ASCII.GetString(name[..name.IndexOf((byte)0)]);
    }

    internal (int X, int Y) Block(int index) => (Word(BlockX, index), Word(BlockY, index));
    internal (int X, int Y) Inset(int depth) => (Word(ViewX, depth), Word(ViewY, depth));
    internal int SpriteOrigin(int index) => Word(SpriteOrigins, index);
    internal ReadOnlySpan<byte> Sprite(int id) => FromPointer(SpritePointers, id);

    private int Word(int table, int index) =>
        BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(table + 2 * index));

    private ReadOnlySpan<byte> NameBytes(int location) => FromPointer(LocationNames, location);

    private ReadOnlySpan<byte> FromPointer(int table, int index)
    {
        int offset = Word(table, index);
        return offset < data.Length ? data.AsSpan(offset) : [];
    }

    private bool ValidTables()
    {
        for (int i = FirstDungeon; i <= LastLocation; i++)
        {
            if (NameBytes(i).IndexOf((byte)0) is <= 0 or > 40)
            {
                return false;
            }
        }

        for (int i = 0; i < BlockCount; i++)
        {
            if (Block(i) is not (>= 1 and <= 9, >= 1 and <= 9))
            {
                return false;
            }
        }

        for (int i = 0; i <= DungeonView.MaxDepth; i++)
        {
            if (Inset(i) is not (<= 144, <= 72) || (i < DungeonView.MaxDepth && SpriteOrigin(i) > 151))
            {
                return false;
            }
        }

        return ValidSprite(Chest) && ValidSprite(Coffin) && ValidSprite(Up)
            && ValidSprite(Down) && ValidSprite(Vertical) && ValidSprite(Horizontal);
    }

    private bool ValidSprite(int id)
    {
        var bytes = Sprite(id);
        if (bytes.IsEmpty || bytes[0] != PenUp)
        {
            return false;
        }

        for (int i = 0; i < bytes.Length;)
        {
            if (bytes[i] == SpriteEnd)
            {
                return true;
            }

            i += bytes[i] == PenUp ? 3 : 2;
        }

        return false;
    }
}
