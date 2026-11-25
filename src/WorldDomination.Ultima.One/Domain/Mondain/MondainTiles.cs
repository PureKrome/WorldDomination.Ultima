using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>The mode-specific tile buffer assembled by MONDAIN's startup reads, not the OUT tile bank.</summary>
public sealed class MondainTiles
{
    public const int TileSize = 16;
    private const int BufferEnd = 0xa80, TilesFirst = 10, TilesReadCount = 11, MondainFileCount = 19;
    private readonly VideoAdapter _adapter;
    private readonly byte[] _packed;
    private readonly int _rowBytes;

    private MondainTiles(
        VideoAdapter adapter,
        byte[] packed,
        int stride)
    {
        _adapter = adapter;
        _packed = packed;
        _rowBytes = stride / TileSize;
    }

    /// <summary>Gets the two filenames for the selected mode; DOS reads Tiles (DS:0184) before Mondain (DS:0156).</summary>
    public static (string Mondain, string Tiles) FileNames(VideoAdapter adapter) => adapter switch
    {
        VideoAdapter.Cga => ("CGAMOND.BIN", "CGATILES.BIN"),
        VideoAdapter.Ega => ("EGAMOND.BIN", "EGATILES.BIN"),
        VideoAdapter.Tandy => ("T1KMOND.BIN", "T1KTILES.BIN"),
        _ => throw new ArgumentOutOfRangeException(nameof(adapter))
    };

    /// <summary>Gets the byte counts DOS passes to fread (2019–2045); the Mondain count runs past the end of the file.</summary>
    public static (int Mondain, int Tiles) FileSizes(VideoAdapter adapter)
    {
        int stride = Stride(adapter);
        return (BufferEnd - stride, TilesReadCount * stride);
    }

    /// <summary>Gets the shortest files that fill the slots DOS fills: all 19 Mondain tiles and the first 11 map tiles.</summary>
    public static (int Mondain, int Tiles) MinimumSizes(VideoAdapter adapter)
    {
        int stride = Stride(adapter);
        return (MondainFileCount * stride, TilesReadCount * stride);
    }

    private static int Stride(VideoAdapter adapter) => adapter switch
    {
        VideoAdapter.Cga => 64,
        VideoAdapter.Ega or VideoAdapter.Tandy => 128,
        _ => throw new ArgumentOutOfRangeException(nameof(adapter))
    };

    /// <summary>Places the first 11 map tiles at slot 10, then overlays the Mondain bank from slot 1 (2019–2045).</summary>
    public static MondainTiles? Read(
        VideoAdapter adapter,
        ReadOnlySpan<byte> mondain,
        ReadOnlySpan<byte> tiles)
    {
        var minimum = MinimumSizes(adapter);
        if (mondain.Length < minimum.Mondain || tiles.Length < minimum.Tiles)
        {
            return null;
        }

        int stride = Stride(adapter);
        byte[] packed = new byte[BufferEnd];
        // DS:0184/018a: *TILES.BIN, 11 tiles into slots 10–20.
        tiles[..minimum.Tiles].CopyTo(packed.AsSpan(TilesFirst * stride));
        // DS:0156: *MOND.BIN from slot 1. fread stops at the end of the 19-tile file, so map tile 10 stays in slot 20.
        mondain[..Math.Min(mondain.Length, BufferEnd - stride)].CopyTo(packed.AsSpan(stride));
        return new(adapter, packed, stride);
    }

    /// <summary>Returns a palette index, using the scanline organization at 3578.</summary>
    public byte Pixel(
        int tile,
        int x,
        int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tile);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(tile, _packed.Length / (_rowBytes * TileSize));
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, TileSize);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, TileSize);
        return OutTileSet.DecodePixel(
            _adapter,
            _packed.AsSpan((tile * TileSize + y) * _rowBytes, _rowBytes),
            x);
    }
}
