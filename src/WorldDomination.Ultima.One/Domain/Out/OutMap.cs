namespace WorldDomination.Ultima.One.Domain.Out;

internal sealed class OutMap
{
    // OUT 1000:a37d, c2ec, c31c and b956; docs/formats.md.
    internal const string FileName = "MAP.BIN";
    internal const int Width = 168;
    internal const int Height = 156;
    internal const int FileSize = Width * Height / 2;
    internal const byte Water = 0, Grass = 1, Woods = 2, Mountains = 3;
    private readonly byte[] _tiles = new byte[Width * Height];

    internal OutMap(ReadOnlySpan<byte> packed)
    {
        if (packed.Length != FileSize)
        {
            throw new InvalidDataException($"{FileName}: expected exactly {FileSize} bytes.");
        }

        for (int i = 0; i < packed.Length; i++)
        {
            _tiles[2 * i] = Decode(packed[i] >> 4);
            _tiles[2 * i + 1] = Decode(packed[i] & 15);
        }
    }

    private static byte Decode(int nibble) => nibble switch
    {
        <= 4 => (byte)nibble,
        5 => 6,
        6 => 7,
        7 => 9,
        _ => throw new InvalidDataException($"{FileName}: invalid terrain nibble {nibble}.")
    };

    internal static bool Contains((int X, int Y) point) =>
        (uint)point.X < Width && (uint)point.Y < Height;

    internal static int Continent((int X, int Y) point) =>
        (point.X >= Width / 2 ? 1 : 0) + (point.Y >= Height / 2 ? 2 : 0);

    // Callers offset an already validated world position by at most the size of the view.
    internal static (int X, int Y) Wrap(int x, int y) => ((x + Width) % Width, (y + Height) % Height);

    internal byte TileAt((int X, int Y) point) => _tiles[point.Y * Width + point.X];

    // a37d does not wrap a projectile's map lookup. Its packed byte address can alias the
    // adjacent player or tile data; for an in-map address the parity of X still selects the nibble.
    internal byte ProjectileTerrain(
        (int X, int Y) point,
        OutRecord record,
        OutTileSet tiles,
        int waterPhase)
    {
        int offset = point.Y * (Width / 2) + (point.X >> 1);
        if (offset is >= 0 and < FileSize)
        {
            return _tiles[2 * offset + (point.X & 1)];
        }

        int packed = offset < 0 ? record.ByteBeforeMap(offset) : tiles.PackedByte(offset - FileSize, waterPhase);
        int nibble = (point.X & 1) == 0 ? packed >> 4 : packed & 15;
        return (byte)(nibble switch { <= 4 => nibble, 7 => 9, _ => nibble + 1 });
    }
}
