namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The map of a tower or dungeon: 16 levels of 256 cells (the <c>MAPX##</c> block at <c>DS:1800</c>, 0x1000 bytes). <see cref="CellAt"/> is <c>68c0</c>: the cell is
/// <c>level * 256 + low byte of (y * 16 + x + bit 4 of y)</c>, computed in bytes exactly as the original does, so coordinates outside 0 to 15 alias other cells of the same level
/// (the renderer masks the coordinates it samples with <c>0x3f</c> and nothing else). A level of 16 or more is refused: the original would read the buffers behind the map.
/// </summary>
public sealed class DungeonMap
{
    /// <summary>The number of levels.</summary>
    public const int LevelCount = 16;

    /// <summary>The cells of one level.</summary>
    public const int LevelSize = 0x100;

    /// <summary>The bytes of the whole map.</summary>
    public const int Size = LevelCount * LevelSize;

    private const int RowShift = 4;
    private const int RowCarryShift = 4;

    private readonly byte[] _cells;

    private DungeonMap(byte[] cells) => _cells = cells;

    /// <summary>A map of zeros (all open).</summary>
    public static DungeonMap Empty => new(new byte[Size]);

    /// <summary>Creates a map from the first <see cref="Size"/> bytes; false when fewer are given.</summary>
    public static bool TryCreate(ReadOnlySpan<byte> bytes, out DungeonMap? map)
    {
        map = bytes.Length < Size ? null : new DungeonMap(bytes[..Size].ToArray());
        return map is not null;
    }

    /// <summary>A view over an existing buffer of <see cref="Size"/> bytes, not a copy: the loaded map of the state, which the engine writes into.</summary>
    internal static DungeonMap Share(byte[] cells) => new(cells);

    /// <summary>The cell byte (<c>68c0</c>).</summary>
    /// <param name="level">The level, 0 to 15.</param>
    /// <param name="x">The x coordinate byte.</param>
    /// <param name="y">The y coordinate byte.</param>
    public byte CellAt(byte level, byte x, byte y)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(level, LevelCount);
        byte low = (byte)((y << RowShift) + x + ((y >> RowCarryShift) & 1));
        return _cells[(level * LevelSize) + low];
    }

    /// <summary>Sets the cell at the same address <see cref="CellAt"/> reads.</summary>
    public void SetCell(byte level, byte x, byte y, byte value)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(level, LevelCount);
        byte low = (byte)((y << RowShift) + x + ((y >> RowCarryShift) & 1));
        _cells[(level * LevelSize) + low] = value;
    }

    /// <summary>The map bytes (a copy).</summary>
    public byte[] ToBytes() => (byte[])_cells.Clone();
}
