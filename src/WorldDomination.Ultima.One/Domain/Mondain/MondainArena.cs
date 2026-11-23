using System.Buffers.Binary;
using System.Text;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>Initial encounter data read from a caller-supplied MONDAIN executable.</summary>
public sealed partial class MondainArena
{
    public const int Width = 19, Height = 9;
    public const int EndingWidth = 320, EndingHeight = 168;
    internal const byte Floor = 0, Wall = 1, Block = 5, Gem = 6, PlayerTile = 20;
    internal static MondainPosition GemPosition => new(14, 4);
    private const int DataParagraphsFromCode = 0x1597 - 0x1000, WeaponRanges = 0xcd2, EndingMasks = 0x8bb;
    private const int ArmourNames = 0xf5c, WeaponShortNames = 0xdf8, SpellNames = 0xf04, DirectionNames = 0x1dc8;
    // The read must also cover the direction-name table and its strings (0x1db0-0x1dc7) and the Ztats strings (to 0x1fc9), the cursor shapes (0x1fee-0x200d) and the flash palette (0x0c5e).
    private const int TextEnd = 0x2010;
    private const int HeaderSize = 0x200, DataStart = HeaderSize + DataParagraphsFromCode * 16;
    internal const int ReadLength = DataStart + TextEnd;
    internal const int EndingSize = EndingWidth * EndingHeight / 8;
    private readonly byte[] _data;

    private MondainArena(ReadOnlySpan<byte> data) => _data = data.ToArray();

    internal MondainPosition Player => new(Word(_data, 0x126), Word(_data, 0x128));
    internal MondainPosition Boss => new(Word(_data, 0x12a), Word(_data, 0x12c));
    internal short BossHealth => Word(_data, 0x12e);
    internal MondainForm Form => (MondainForm)Word(_data, 0x244);
    internal bool Active => Word(_data, 0x246) != 0;
    internal byte[] CopyTiles() => _data.AsSpan(0x194, Width * Height).ToArray();
    internal int WeaponRange(int weapon) => Word(_data, WeaponRanges + weapon * sizeof(short));

    // Entry 0000 establishes DS, and 13a3 reads the column-major grid directly from it.
    /// <summary>Returns null for an unsupported layout; no arena is substituted.</summary>
    public static MondainArena? Read(ReadOnlySpan<byte> executable)
    {
        if (executable.Length < ReadLength || !executable.StartsWith("MZ"u8)
            || Word(executable, 8) * 16 != HeaderSize
            || Word(executable, 0x14) != 0 || Word(executable, 0x16) != 0)
        {
            return null;
        }

        var arena = new MondainArena(executable[DataStart..ReadLength]);
        // The session indexes the arena at both positions; the smallest tile buffer has 21 tiles.
        return arena.Player.IsInside && arena.Boss.IsInside && arena.CopyTiles().All(tile => tile <= PlayerTile)
            ? arena : null;
    }

    /// <summary>Reads a NUL-terminated executable string at a data-segment offset, or null if absent.</summary>
    internal string? Message(int offset)
    {
        if (offset <= 0 || offset >= _data.Length)
        {
            return null;
        }

        var text = _data.AsSpan(offset, Math.Min(_data.Length - offset, 80));
        int length = text.IndexOf((byte)0);
        return length > 0 ? Encoding.ASCII.GetString(text[..length]) : null;
    }

    internal string? ItemName(MondainEquipment equipment, int index) => Indirect(
        equipment switch
        {
            MondainEquipment.Weapon => 0xd72,
            MondainEquipment.Armour => ArmourNames,
            MondainEquipment.Spell => SpellNames,
            _ => throw new ArgumentOutOfRangeException(nameof(equipment))
        },
        index);

    /// <summary>The lower-case weapon name printed by the Attack echo (0a0d reads the table at DS:0df8).</summary>
    internal string? WeaponShortName(int weapon) => Indirect(WeaponShortNames, weapon);

    /// <summary>A string reached through a table of word pointers (race, class, stat, vessel and gem names).</summary>
    internal string? Name(int table, int index) => Indirect(table, index);

    /// <summary>The spell name printed by the Cast echo (0ed3 reads the table at DS:0f04).</summary>
    internal string? SpellName(int spell) => Indirect(SpellNames, spell);

    /// <summary>The direction word printed after a direction prompt (DS:1dc8 indexed by the key code 1-4).</summary>
    internal string? DirectionName(int code) => Indirect(DirectionNames, code);

    private string? Indirect(int table, int index)
    {
        if (table + index * sizeof(short) + sizeof(short) > _data.Length || index < 0)
        {
            return null;
        }

        int offset = Word(_data, table + index * sizeof(short));
        if (offset <= 0 || offset >= _data.Length)
        {
            return null;
        }

        var text = _data.AsSpan(offset, Math.Min(_data.Length - offset, 31));
        int length = text.IndexOf((byte)0);
        return length > 0 ? Encoding.ASCII.GetString(text[..length]) : null;
    }

    /// <summary>Expands the 320×168 NIF image into row-major 0/1 pixels using this executable's mask table.</summary>
    public byte[]? DecodeEnding(ReadOnlySpan<byte> packed)
    {
        var masks = _data.AsSpan(EndingMasks, 8);
        // 1e03 uses DS:08bb in sequence, not an assumed within-byte bit order.
        if (packed.Length < EndingSize)
        {
            return null;
        }

        byte[] pixels = new byte[EndingSize * 8];
        for (int i = 0; i < EndingSize; i++)
        {
            for (int bit = 0; bit < masks.Length; bit++)
            {
                pixels[i * 8 + bit] = (byte)((packed[i] & masks[bit]) == 0 ? 0 : 1);
            }
        }

        return pixels;
    }

    private static short Word(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(data[offset..]);
}
