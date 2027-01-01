namespace WorldDomination.Ultima.Two.Presentation.Video;

/// <summary>
/// The CGA mode 4 video memory (<c>B800:0000</c>, 0x4000 bytes): 320 x 200 pixels at 2 bits each, four to a byte with the leftmost in the top bits. Even rows are in the first
/// 0x2000 bytes and odd rows in the second bank, 80 bytes per row, which is what the row segment table at <c>CS:48dc</c> says (<c>0xb800 + (row and 1) * 0x200 + (row shr 1) * 5</c>
/// paragraphs; docs/ultima2/exe/ULTIMAII-data.md). The picture files are this memory image, read in whole (<c>file_io_fcb_inline</c>, <c>5349</c>).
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
    private const int PlayfieldBankBytes = 0x1900;
    private const int BlockRows = 4;
    private static ReadOnlySpan<byte> PixelMasks => [0xc0, 0x30, 0x0c, 0x03];

    private readonly byte[] _memory = new byte[MemorySize];

    /// <summary>The raw video memory.</summary>
    public ReadOnlySpan<byte> Memory => _memory;

    /// <summary>Copies the whole video memory of <paramref name="other"/> into this one.</summary>
    public void CopyFrom(CgaVideo other)
    {
        ArgumentNullException.ThrowIfNull(other);
        other._memory.CopyTo(_memory, 0);
    }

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

    /// <summary>
    /// Clears the playfield as <c>clear_cga_screen</c> does (<c>4b4e</c>, <c>4b5d</c>): the first 0x1900 bytes of each bank, which is pixel rows 0 to 159. The text rows below are kept.
    /// </summary>
    internal void ClearPlayfield()
    {
        Array.Clear(_memory, 0, PlayfieldBankBytes);
        Array.Clear(_memory, OddBank, PlayfieldBankBytes);
    }

    /// <summary>
    /// Inverts the playfield as <c>4b26</c> does (<c>4b35</c>: XOR <c>0xffff</c> over the first 0x1900 bytes of each bank, pixel rows 0 to 159), so colour c becomes 3 - c. Doing it twice restores the picture.
    /// </summary>
    internal void InvertPlayfield()
    {
        for (int i = 0; i < PlayfieldBankBytes; i++)
        {
            _memory[i] ^= 0xff;
            _memory[OddBank + i] ^= 0xff;
        }
    }

    /// <summary>
    /// XORs a tile bitmap onto the screen as <c>4c1e</c> does: the same bytes and rows as <see cref="DrawTile"/>, combined with the picture instead of replacing it. Doing it twice restores the
    /// picture. The same refusals as <see cref="DrawTile"/>.
    /// </summary>
    internal void XorTile(int x, int y, ReadOnlySpan<byte> rows)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(rows.Length, TileSet.PixelBytes);
        if (x % PixelsPerByte != 0 || x < 0 || x + TileSet.Side > Width || y < 0 || y + TileSet.Side > Height)
        {
            throw new ArgumentOutOfRangeException(nameof(x), "The tile does not lie on the screen.");
        }

        for (int row = 0; row < TileSet.Side; row++)
        {
            int at = RowOffset(y + row) + (x / PixelsPerByte);
            for (int b = 0; b < TileSet.RowBytes; b++)
            {
                _memory[at + b] ^= rows[(row * TileSet.RowBytes) + b];
            }
        }
    }

    /// <summary>Clears one pixel (<c>4baa</c>: the same mask, inverted and ANDed), with the same refusal as <see cref="OrPixel"/>.</summary>
    internal void AndNotPixel(int column, int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, Width);
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, Height);
        _memory[RowOffset(row) + (column / PixelsPerByte)] &= (byte)~PixelMasks[column % PixelsPerByte];
    }

    /// <summary>
    /// ORs colour 3 into one pixel (<c>4b76</c>: mask <c>CS:48d0 + (column and 3)</c> into the byte at column shr 2). The caller adds the viewport origin. A position outside the
    /// 320 x 200 screen is refused because the original would index past its row table.
    /// </summary>
    internal void OrPixel(int column, int row)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(column);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(column, Width);
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row, Height);
        _memory[RowOffset(row) + (column / PixelsPerByte)] |= PixelMasks[column % PixelsPerByte];
    }

    /// <summary>
    /// Stores one byte (four pixels) into a 4 x 4 pixel block (<c>4be0</c>): at byte column <paramref name="byteColumn"/> of rows <paramref name="row"/> and <paramref name="row"/> + 1
    /// and of the rows two below them (offset <c>+0x50</c>). A column outside the 80-byte row is refused (owner decision 2026-12-21, bugs row D28): the original would write into the
    /// following row or past the video memory.
    /// </summary>
    internal void FillBlock(int byteColumn, int row, byte pattern)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(byteColumn);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(byteColumn, RowBytes);
        ArgumentOutOfRangeException.ThrowIfNegative(row);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(row + BlockRows - 1, Height);
        for (int r = row; r < row + BlockRows; r++)
        {
            _memory[RowOffset(r) + byteColumn] = pattern;
        }
    }

    private static int RowOffset(int row) => ((row & 1) * OddBank) + ((row >> 1) * RowBytes);
}
