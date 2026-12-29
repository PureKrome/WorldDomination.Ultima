namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// One 64 x 64 map: the first 0x1000 bytes of a <c>MAPX##</c> or <c>MAPG##</c> file, loaded to <c>DS:1800</c>. The tile at (x, y) is byte
/// <c>y * 64 + x</c> (<c>map_tile_at</c>, <c>50b3-50ca</c>), with x and y taken as whole bytes, so (64, 0) is the cell (0, 1). The view value of a tile is
/// <c>(tile >> 1) and 0xfe</c> (<c>5b2c-5b31</c>), twice the bitmap number <c>tile >> 2</c>. Evidence: docs/ultima2/exe/ULTIMAII-data.md, "Data segment map".
/// </summary>
public sealed class WorldMap
{
    /// <summary>The width and height in tiles.</summary>
    public const int Side = 64;

    /// <summary>The bytes the game reads from the file (<c>CX = 0x1000</c> at <c>22ad</c>).</summary>
    public const int Size = Side * Side;

    private const int ViewMask = 0xfe;

    private readonly byte[] _tiles;

    private WorldMap(byte[] tiles) => _tiles = tiles;

    /// <summary>The live map bytes (<c>DS:1800</c>), shared with the tower and dungeon cell view, which writes monster numbers into them.</summary>
    internal byte[] Cells => _tiles;

    /// <summary>A map of zeros.</summary>
    public static WorldMap Empty => new(new byte[Size]);

    /// <summary>Creates a map from the first <see cref="Size"/> bytes; false when fewer are given.</summary>
    public static bool TryCreate(ReadOnlySpan<byte> bytes, out WorldMap? map)
    {
        map = bytes.Length < Size ? null : new WorldMap(bytes[..Size].ToArray());
        return map is not null;
    }

    /// <summary>
    /// True when the cell addresses a byte of the map. The original also accepts x or y above 63 and then reads whatever follows the buffer; the port
    /// reports those as outside instead of inventing their content.
    /// </summary>
    public static bool Contains(byte x, byte y) => Offset(x, y) < Size;

    /// <summary>The tile at the cell (<c>map_tile_at</c>); <see cref="Contains"/> must be true.</summary>
    public byte TileAt(byte x, byte y) => _tiles[CheckedOffset(x, y)];

    /// <summary>Overwrites the tile at the cell (the writes through <c>[6]</c> that stamp the gate, the rocket and monsters); <see cref="Contains"/> must be true.</summary>
    public void SetTile(byte x, byte y, byte tile) => _tiles[CheckedOffset(x, y)] = tile;

    /// <summary>The view value of a tile byte: <c>(tile >> 1) and 0xfe</c> (<c>5b2c-5b31</c>).</summary>
    public static byte ViewValue(byte tile) => (byte)((tile >> 1) & ViewMask);

    /// <summary>The map bytes (a copy).</summary>
    public byte[] ToBytes() => (byte[])_tiles.Clone();

    private static int Offset(byte x, byte y) => (y * Side) + x;

    private static int CheckedOffset(byte x, byte y)
    {
        int offset = Offset(x, y);
        if (offset >= Size)
        {
            throw new ArgumentOutOfRangeException(nameof(x), $"The cell ({x}, {y}) is past the end of the 64 x 64 map.");
        }

        return offset;
    }
}
