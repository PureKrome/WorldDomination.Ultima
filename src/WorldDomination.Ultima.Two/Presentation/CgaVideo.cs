namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The CGA mode 4 video memory (<c>B800:0000</c>, 0x4000 bytes): 320 x 200 pixels at 2 bits each, four to a byte with the leftmost in the top bits. Even rows are in the first
/// 0x2000 bytes and odd rows in the second bank, 80 bytes per row, which is what the row segment table at <c>CS:48dc</c> says (<c>0xb800 + (row and 1) * 0x200 + (row shr 1) * 5</c>
/// paragraphs; docs/exe/ULTIMAII-data.md). The picture files are this memory image, read in whole (<c>file_io_fcb_inline</c>, <c>5349</c>).
/// </summary>
public sealed class CgaVideo
{
    /// <summary>Pixels per row.</summary>
    public const int Width = 320;

    /// <summary>Pixel rows.</summary>
    public const int Height = 200;

    /// <summary>The bytes of video memory a picture file fills.</summary>
    public const int MemorySize = 0x4000;

    /// <summary>The offset of the odd rows' bank.</summary>
    public const int OddBank = 0x2000;

    /// <summary>The bytes of one pixel row.</summary>
    public const int RowBytes = Width / PixelsPerByte;

    private const int PixelsPerByte = 4;
    private const int PixelMask = 3;
    private const int BitsPerPixel = 2;

    private readonly byte[] _memory = new byte[MemorySize];

    /// <summary>The raw video memory.</summary>
    public ReadOnlySpan<byte> Memory => _memory;

    /// <summary>Sets every pixel to colour 0, as the mode change does (<c>4a3e</c>).</summary>
    public void Clear() => Array.Clear(_memory);

    /// <summary>Reads a picture file into video memory. False (and nothing changes) when the file has fewer than <see cref="MemorySize"/> bytes; extra bytes are ignored.</summary>
    public bool LoadPicture(ReadOnlySpan<byte> file)
    {
        if (file.Length < MemorySize)
        {
            return false;
        }

        file[..MemorySize].CopyTo(_memory);
        return true;
    }

    /// <summary>The colour number (0 to 3) of a pixel.</summary>
    public int PixelAt(int x, int y)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(x);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(x, Width);
        ArgumentOutOfRangeException.ThrowIfNegative(y);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(y, Height);
        int shift = (PixelsPerByte - 1 - (x % PixelsPerByte)) * BitsPerPixel;
        return (_memory[RowOffset(y) + (x / PixelsPerByte)] >> shift) & PixelMask;
    }

    /// <summary>
    /// Copies a tile's 16 rows of 4 bytes to video memory at a pixel position (<c>4a74</c>: the byte column is <c>x shr 2</c> and each row goes where the row table says).
    /// <paramref name="x"/> must be a multiple of 4 because the copy is whole bytes; a tile that would leave the screen is refused.
    /// </summary>
    /// <param name="x">The left pixel column (a multiple of 4).</param>
    /// <param name="y">The top pixel row.</param>
    /// <param name="rows">The 64 bytes after the two-byte header of a tile bitmap.</param>
    public void DrawTile(int x, int y, ReadOnlySpan<byte> rows)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(rows.Length, TileSet.PixelBytes);
        if (x % PixelsPerByte != 0 || x < 0 || x + TileSet.Side > Width || y < 0 || y + TileSet.Side > Height)
        {
            throw new ArgumentOutOfRangeException(nameof(x), "The tile does not lie on the screen.");
        }

        for (int row = 0; row < TileSet.Side; row++)
        {
            rows.Slice(row * TileSet.RowBytes, TileSet.RowBytes).CopyTo(_memory.AsSpan(RowOffset(y + row) + (x / PixelsPerByte), TileSet.RowBytes));
        }
    }

    private static int RowOffset(int row) => ((row & 1) * OddBank) + ((row >> 1) * RowBytes);
}
