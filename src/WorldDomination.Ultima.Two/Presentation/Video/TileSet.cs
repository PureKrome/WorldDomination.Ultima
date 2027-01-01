namespace WorldDomination.Ultima.Two.Presentation.Video;

/// <summary>
/// The 64 tile bitmaps of <c>ULTIMAII.EXE</c> (<c>DS:0630-16af</c>, docs/ultima2/exe/ULTIMAII-data.md): each is <c>04 10</c> (width in bytes, height in rows) then 16 rows of 4 bytes, 2 bits per pixel.
/// They are read from the player's own installed EXE at start and never copied into the repository. The bitmap for a view value <c>v</c> is <c>v shr 1</c>: <c>4ac7</c> adds the
/// buffer byte to the base of the word table at <c>DS:05b0</c> (entry <c>n</c> = <c>0x630 + 0x42 * n</c>).
/// </summary>
public sealed class TileSet
{
    /// <summary>The bitmaps.</summary>
    public const int Count = 64;

    /// <summary>Pixels per side.</summary>
    public const int Side = 16;

    /// <summary>The bytes of one pixel row.</summary>
    public const int RowBytes = 4;

    /// <summary>The picture bytes of one bitmap.</summary>
    public const int PixelBytes = Side * RowBytes;

    private const int BitmapSize = PixelBytes + 2;
    private const int PointerTable = 0x5b0;
    private const int FirstBitmap = 0x630;
    private const int DataSegmentOffset = 0x7410;
    private const int ParagraphBytes = 16;
    private const int HeaderParagraphsOffset = 8;
    private const byte WidthBytes = 4;
    private const byte HeightRows = 0x10;

    private readonly byte[] _pixels;

    private TileSet(byte[] pixels) => _pixels = pixels;

    /// <summary>Reads the tiles from the bytes of <c>ULTIMAII.EXE</c>. Null, with <paramref name="problem"/> set, when the image is not the one this was ported from.</summary>
    /// <param name="exe">The whole EXE file.</param>
    /// <param name="problem">Why it was refused.</param>
    public static TileSet? TryRead(ReadOnlySpan<byte> exe, out string? problem)
    {
        problem = null;
        if (exe.Length < HeaderParagraphsOffset + 2 || exe[0] != (byte)'M' || exe[1] != (byte)'Z')
        {
            problem = "ULTIMAII.EXE is not a DOS program.";
            return null;
        }

        int dataStart = (ushort)(exe[HeaderParagraphsOffset] | (exe[HeaderParagraphsOffset + 1] << 8)) * ParagraphBytes + DataSegmentOffset;
        if (exe.Length < dataStart + FirstBitmap + (Count * BitmapSize))
        {
            problem = "ULTIMAII.EXE is too short to hold the tile bitmaps.";
            return null;
        }

        var pixels = new byte[Count * PixelBytes];
        for (int n = 0; n < Count; n++)
        {
            int pointer = exe[dataStart + PointerTable + (2 * n)] | (exe[dataStart + PointerTable + (2 * n) + 1] << 8);
            int bitmap = dataStart + FirstBitmap + (n * BitmapSize);
            if (pointer != FirstBitmap + (n * BitmapSize) || exe[bitmap] != WidthBytes || exe[bitmap + 1] != HeightRows)
            {
                problem = "ULTIMAII.EXE does not hold the tile bitmaps where the port expects them (a different version of the game?).";
                return null;
            }

            exe.Slice(bitmap + 2, PixelBytes).CopyTo(pixels.AsSpan(n * PixelBytes, PixelBytes));
        }

        return new TileSet(pixels);
    }

    /// <summary>A tile set that is built from raw bitmaps, for tests: 64 bitmaps of <see cref="PixelBytes"/> bytes in a row.</summary>
    internal static TileSet FromPixels(byte[] pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        ArgumentOutOfRangeException.ThrowIfNotEqual(pixels.Length, Count * PixelBytes);
        return new TileSet((byte[])pixels.Clone());
    }

    /// <summary>The 64 picture bytes of bitmap <paramref name="index"/>.</summary>
    public ReadOnlySpan<byte> Bitmap(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
        return _pixels.AsSpan(index * PixelBytes, PixelBytes);
    }
}
