using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Domain.Out;

internal sealed class OutTileSet
{
    // docs/ultima1/formats.md; OUT 1000:0441 and a5cf.
    internal const int Size = 16;
    internal const int Count = 52;
    private const int PlaneCount = 4;
    private readonly byte[] _pixels = new byte[Count * Size * Size];
    private readonly byte[] _packed;
    private readonly int _rowBytes;

    internal static string FileName(VideoAdapter adapter) => adapter switch
    {
        VideoAdapter.Cga => "CGATILES.BIN",
        VideoAdapter.Ega => "EGATILES.BIN",
        VideoAdapter.Tandy => "T1KTILES.BIN",
        _ => throw new ArgumentOutOfRangeException(nameof(adapter))
    };

    internal static int FileSize(VideoAdapter adapter) => Count * Size * RowBytes(adapter);

    private static int RowBytes(VideoAdapter adapter) => adapter == VideoAdapter.Cga ? Size / 4 : Size / 2;

    internal OutTileSet(VideoAdapter adapter, ReadOnlySpan<byte> bytes)
    {
        int rowBytes = RowBytes(adapter);
        int expected = FileSize(adapter);
        if (bytes.Length < expected)
        {
            throw new InvalidDataException($"{FileName(adapter)}: expected at least {expected} bytes.");
        }

        _packed = bytes[..expected].ToArray();
        _rowBytes = rowBytes;
        for (int row = 0; row < Count * Size; row++)
        {
            var source = bytes.Slice(row * rowBytes, rowBytes);
            for (int x = 0; x < Size; x++)
            {
                _pixels[row * Size + x] = DecodePixel(
                    adapter,
                    source,
                    x);
            }
        }
    }

    internal byte PackedByte(int offset, int waterPhase)
    {
        if (offset < Size * _rowBytes)
        {
            int row = (offset / _rowBytes + Size - waterPhase) % Size;
            offset = row * _rowBytes + offset % _rowBytes;
        }

        return _packed[offset];
    }

    internal static byte DecodePixel(
        VideoAdapter adapter,
        ReadOnlySpan<byte> row,
        int x) => adapter switch
    {
        VideoAdapter.Cga => (byte)((row[x / 4] >> (6 - 2 * (x % 4))) & 3),
        VideoAdapter.Tandy => (byte)((row[x / 2] >> (4 - 4 * (x % 2))) & 15),
        _ => EgaPixel(row, x)
    };

    private static byte EgaPixel(ReadOnlySpan<byte> row, int x)
    {
        int color = 0;
        for (int plane = 0; plane < PlaneCount; plane++)
        {
            color |= ((row[plane * (row.Length / PlaneCount) + x / 8] >> (7 - x % 8)) & 1) << plane;
        }

        return (byte)color;
    }

    internal ReadOnlySpan<byte> Row(byte tile, int row, int waterPhase)
    {
        // Each a554 call rotates the last water row to the top.
        if (tile == OutMap.Water)
        {
            row = (row + Size - waterPhase) % Size;
        }

        return _pixels.AsSpan((tile * Size + row) * Size, Size);
    }
}
