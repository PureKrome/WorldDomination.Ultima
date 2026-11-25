namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The 640 x 400 pixel buffer of the in-game overlay (auto-decision M2-Q4): the dimmed game frame at twice its size with the
/// options panel on top, drawn with the same glyph renderer at its native 8 x 8 cells (80 x 50 of them). It is fully opaque,
/// so the host scales it through <see cref="FrameLayout"/> exactly as it scales the 320 x 200 frame (both are 4:3).
/// </summary>
public sealed class OverlayBuffer
{
    /// <summary>The buffer width in pixels (twice the game frame).</summary>
    public const int Width = PixelBuffer.Width * Scale;

    /// <summary>The buffer height in pixels (twice the game frame).</summary>
    public const int Height = PixelBuffer.Height * Scale;

    /// <summary>The factor between a game frame pixel and an overlay pixel.</summary>
    public const int Scale = 2;

    /// <summary>The text columns (8 pixels each).</summary>
    public const int Columns = Width / PixelBuffer.CellSize;

    /// <summary>The text rows (8 pixels each).</summary>
    public const int Rows = Height / PixelBuffer.CellSize;

    /// <summary>Gets the row-major 0xRRGGBB pixels, <see cref="Width"/> per row.</summary>
    public int[] Pixels { get; } = new int[Width * Height];

    /// <summary>Fills a rectangle, clipped to the buffer.</summary>
    /// <param name="x">The left column.</param>
    /// <param name="y">The top row.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void FillRect(int x, int y, int width, int height, int color)
    {
        int left = Math.Max(x, 0), right = Math.Min(x + width, Width);
        int top = Math.Max(y, 0), bottom = Math.Min(y + height, Height);
        for (int row = top; row < bottom && left < right; row++)
        {
            Pixels.AsSpan(row * Width + left, right - left).Fill(color);
        }
    }

    /// <summary>Draws a 1-pixel outline of the given size, clipped to the buffer.</summary>
    /// <param name="x">The left column.</param>
    /// <param name="y">The top row.</param>
    /// <param name="width">The outer width in pixels.</param>
    /// <param name="height">The outer height in pixels.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void DrawFrame(int x, int y, int width, int height, int color)
    {
        FillRect(x, y, width, 1, color);
        FillRect(x, y + height - 1, width, 1, color);
        FillRect(x, y, 1, height, color);
        FillRect(x + width - 1, y, 1, height, color);
    }

    /// <summary>Draws a string one 8 x 8 cell per character from a text cell; spaces are skipped.</summary>
    /// <param name="glyphs">The mask source.</param>
    /// <param name="text">The text.</param>
    /// <param name="column">The first text column.</param>
    /// <param name="row">The text row.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void DrawText(IGlyphSource glyphs, string text, int column, int row, int color)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        ArgumentNullException.ThrowIfNull(text);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] != ' ')
            {
                DrawGlyph(glyphs, text[i], column + i, row, color);
            }
        }
    }

    private void DrawGlyph(IGlyphSource glyphs, char character, int column, int row, int color)
    {
        var mask = glyphs.GetMask(character, out int top);
        for (int y = 0; y < mask.Length; y++)
        {
            for (int x = 0; x < PixelBuffer.CellSize; x++)
            {
                int px = column * PixelBuffer.CellSize + x, py = row * PixelBuffer.CellSize + top + y;
                if ((mask[y] & (0x80 >> x)) != 0 && (uint)px < Width && (uint)py < Height)
                {
                    Pixels[py * Width + px] = color;
                }
            }
        }
    }
}
