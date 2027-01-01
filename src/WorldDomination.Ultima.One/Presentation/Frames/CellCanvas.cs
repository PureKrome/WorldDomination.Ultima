namespace WorldDomination.Ultima.One.Presentation.Frames;

/// <summary>
/// A host-only pixel buffer drawn in 8 x 8 text cells with the game's glyph renderer: the in-game overlay (<see cref="OverlayBuffer"/>)
/// and the side panel (<see cref="SidePanelBuffer"/>). It is fully opaque, row-major 0xRRGGBB.
/// </summary>
public abstract class CellCanvas
{
    /// <summary>Initializes a new instance of the <see cref="CellCanvas"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    protected CellCanvas(int width, int height)
    {
        PixelWidth = width;
        PixelHeight = height;
        Pixels = new int[width * height];
    }

    /// <summary>Gets the width in pixels.</summary>
    public int PixelWidth { get; }

    /// <summary>Gets the height in pixels.</summary>
    public int PixelHeight { get; }

    /// <summary>Gets the row-major 0xRRGGBB pixels, <see cref="PixelWidth"/> per row.</summary>
    public int[] Pixels { get; }

    /// <summary>Fills a rectangle, clipped to the buffer.</summary>
    /// <param name="x">The left column.</param>
    /// <param name="y">The top row.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void FillRect(int x, int y, int width, int height, int color)
    {
        int left = Math.Max(x, 0), right = Math.Min(x + width, PixelWidth);
        int top = Math.Max(y, 0), bottom = Math.Min(y + height, PixelHeight);
        for (int row = top; row < bottom && left < right; row++)
        {
            Pixels.AsSpan(row * PixelWidth + left, right - left).Fill(color);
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
                DrawGlyphAt(glyphs, text[i], (column + i) * PixelBuffer.CellSize, row * PixelBuffer.CellSize, color);
            }
        }
    }

    /// <summary>Draws one 8 x 8 character with its cell's top left at a pixel, not on the text grid.</summary>
    /// <param name="glyphs">The mask source.</param>
    /// <param name="character">The character.</param>
    /// <param name="left">The cell's left pixel.</param>
    /// <param name="cellTop">The cell's top pixel.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void DrawGlyphAt(IGlyphSource glyphs, char character, int left, int cellTop, int color)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        var mask = glyphs.GetMask(character, out int top);
        for (int y = 0; y < mask.Length; y++)
        {
            for (int x = 0; x < PixelBuffer.CellSize; x++)
            {
                int px = left + x, py = cellTop + top + y;
                if ((mask[y] & (0x80 >> x)) != 0 && (uint)px < PixelWidth && (uint)py < PixelHeight)
                {
                    Pixels[py * PixelWidth + px] = color;
                }
            }
        }
    }
}
