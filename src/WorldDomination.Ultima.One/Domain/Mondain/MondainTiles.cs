using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>The mode-specific tile buffer assembled by MONDAIN's startup reads, not the OUT tile bank.</summary>
public sealed class MondainTiles
{
    public const int TileSize = 16;
    private const int PrefixEnd = 0xa80, MondainFirst = 10, MondainReadCount = 11;
    private const int MondainFileCount = 19, TilesFileCount = 52;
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

    /// <summary>Gets the two filenames for the selected mode, in read order.</summary>
    public static (string Mondain, string Tiles) FileNames(VideoAdapter adapter) => adapter switch
    {
        VideoAdapter.Cga => ("CGAMOND.BIN", "CGATILES.BIN"),
        VideoAdapter.Ega => ("EGAMOND.BIN", "EGATILES.BIN"),
        VideoAdapter.Tandy => ("T1KMOND.BIN", "T1KTILES.BIN"),
        _ => throw new ArgumentOutOfRangeException(nameof(adapter))
    };

    /// <summary>Gets expected supplied file lengths, distinct from the shorter DOS reads.</summary>
    public static (int Mondain, int Tiles) FileSizes(VideoAdapter adapter)
    {
        int stride = Stride(adapter);
        return (MondainFileCount * stride, TilesFileCount * stride);
    }

    private static int Stride(VideoAdapter adapter) => adapter switch
    {
        VideoAdapter.Cga => 64,
        VideoAdapter.Ega or VideoAdapter.Tandy => 128,
        _ => throw new ArgumentOutOfRangeException(nameof(adapter))
    };

    /// <summary>Reads the MOND bank then overlays only the OUT prefix (2019–2045).</summary>
    public static MondainTiles? Read(
        VideoAdapter adapter,
        ReadOnlySpan<byte> mondain,
        ReadOnlySpan<byte> tiles)
    {
        int stride = Stride(adapter);
        int prefixLength = PrefixEnd - stride;
        if (mondain.Length != MondainFileCount * stride || tiles.Length < prefixLength)
        {
            return null;
        }

        byte[] packed = new byte[PrefixEnd];
        // DS:018a gives 11 tiles; the following prefix read covers that entire destination.
        mondain[..(MondainReadCount * stride)].CopyTo(packed.AsSpan(MondainFirst * stride));
        tiles[..prefixLength].CopyTo(packed.AsSpan(stride));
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
