using System.Buffers.Binary;
using System.Text;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>Initial encounter data read from a caller-supplied MONDAIN executable.</summary>
public sealed class MondainArena
{
    public const int Width = 19, Height = 9;
    public const int EndingWidth = 320, EndingHeight = 168;
    internal const byte Floor = 0, Wall = 1, Block = 5, Gem = 6, PlayerTile = 20;
    internal static MondainPosition GemPosition => new(14, 4);
    private const int DataParagraphsFromCode = 0x1597 - 0x1000, WeaponRanges = 0xcd2, EndingMasks = 0x8bb;
    private const int ArmourNames = 0xf5c;
    private readonly byte[] _data;

    private MondainArena(ReadOnlySpan<byte> data) => _data = data.ToArray();

    internal MondainPosition Player => new(Word(_data, 0x126), Word(_data, 0x128));
    internal MondainPosition Boss => new(Word(_data, 0x12a), Word(_data, 0x12c));
    internal short BossHealth => Word(_data, 0x12e);
    internal MondainForm Form => (MondainForm)Word(_data, 0x244);
    internal bool Active => Word(_data, 0x246) != 0;
    internal int HazardPhase => Word(_data, 0x130);
    internal byte[] CopyTiles() => _data.AsSpan(0x194, Width * Height).ToArray();
    internal int WeaponRange(int weapon) => Word(_data, WeaponRanges + weapon * sizeof(short));

    // Entry 0000 establishes DS, and 13a3 reads the column-major grid directly from it.
    /// <summary>Returns null for an unsupported layout; no arena is substituted.</summary>
    public static MondainArena? Read(ReadOnlySpan<byte> executable)
    {
        if (executable.Length < 0x1c || !executable.StartsWith("MZ"u8)
            || Word(executable, 0x14) != 0 || Word(executable, 0x16) != 0)
        {
            return null;
        }

        int code = BinaryPrimitives.ReadUInt16LittleEndian(executable[8..]) * 16;
        int data = code + DataParagraphsFromCode * 16;
        int length = ArmourNames + 6 * sizeof(short);
        if (code < 0x1c || executable.Length < data + length
            || !executable.Slice(data + 0x132, 12).SequenceEqual("CgaMond.Bin\0"u8))
        {
            return null;
        }

            var arena = new MondainArena(executable.Slice(data, length));
            var tiles = arena.CopyTiles();
            return arena.Player.IsInside && arena.Boss.IsInside && arena.Player != arena.Boss
                && tiles[arena.Player.Index] == PlayerTile && tiles[GemPosition.Index] == Gem
                && tiles.All(tile => tile <= PlayerTile)
                && arena.HazardPhase == -1
                && arena.Form is MondainForm.Standing or MondainForm.Fleeing or MondainForm.Collapsed
                ? arena : null;
        }

        internal string? ItemName(MondainEquipment equipment, int index)
        {
            int table = equipment switch
            {
                MondainEquipment.Weapon => 0xd72,
                MondainEquipment.Armour => ArmourNames,
                MondainEquipment.Spell => 0xf04,
                _ => throw new ArgumentOutOfRangeException(nameof(equipment))
            };
            int offset = Word(_data, table + index * sizeof(short));
            if (offset <= 0 || offset >= _data.Length)
            {
                return null;
            }

            var text = _data.AsSpan(offset);
            int length = text.IndexOf((byte)0);
            return length is > 0 and <= 30 ? Encoding.ASCII.GetString(text[..length]) : null;
        }

    /// <summary>Expands the 320×168 NIF image into row-major 0/1 pixels using this executable's mask table.</summary>
    public byte[]? DecodeEnding(ReadOnlySpan<byte> packed)
    {
        var masks = _data.AsSpan(EndingMasks, 8);
        int used = 0;
        foreach (byte mask in masks)
        {
            if (!System.Numerics.BitOperations.IsPow2((uint)mask) || (used & mask) != 0)
            {
                return null;
            }

            used |= mask;
        }

        // 1e03 uses DS:08bb in sequence, not an assumed within-byte bit order.
        if (packed.Length != EndingWidth * EndingHeight / 8)
        {
            return null;
        }

        byte[] pixels = new byte[packed.Length * 8];
        for (int i = 0; i < packed.Length; i++)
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
