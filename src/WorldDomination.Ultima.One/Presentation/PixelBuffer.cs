using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// A 320 x 200 frame of 0xRRGGBB pixels with the software primitives the frame furniture needs. Every primitive
/// clips to the frame, as the GDI calls it replaces did.
/// </summary>
public sealed class PixelBuffer
{
    /// <summary>The frame width in pixels.</summary>
    public const int Width = LauncherSession.Width;

    /// <summary>The frame height in pixels.</summary>
    public const int Height = LauncherSession.Height;

    /// <summary>The width and height of one text cell.</summary>
    public const int CellSize = 8;

    /// <summary>Gets the row-major pixels, <see cref="Width"/> per row.</summary>
    public int[] Pixels { get; } = new int[Width * Height];

    /// <summary>Fills the whole frame.</summary>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void Clear(int color) => Array.Fill(Pixels, color);

    /// <summary>Sets one pixel; a pixel outside the frame is ignored.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void SetPixel(int x, int y, int color)
    {
        if ((uint)x < Width && (uint)y < Height)
        {
            Pixels[y * Width + x] = color;
        }
    }

    /// <summary>Fills x to x + width - 1 and y to y + height - 1, as GDI FillRectangle does.</summary>
    /// <param name="x">The left column.</param>
    /// <param name="y">The top row.</param>
    /// <param name="width">The width in pixels; zero or less fills nothing.</param>
    /// <param name="height">The height in pixels; zero or less fills nothing.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void FillRect(int x, int y, int width, int height, int color)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        int left = Math.Max(x, 0);
        int right = (int)Math.Min((long)x + width, Width);
        int top = Math.Max(y, 0);
        int bottom = (int)Math.Min((long)y + height, Height);
        for (int row = top; row < bottom && left < right; row++)
        {
            Pixels.AsSpan(row * Width + left, right - left).Fill(color);
        }
    }

    /// <summary>
    /// Draws a 1-pixel outline from x to x + width and y to y + height inclusive, as GDI DrawRectangle does with a
    /// 1-pixel pen: the outline covers width + 1 by height + 1 pixels.
    /// </summary>
    /// <param name="x">The left column.</param>
    /// <param name="y">The top row.</param>
    /// <param name="width">The width between the left and right edges; negative draws nothing.</param>
    /// <param name="height">The height between the top and bottom edges; negative draws nothing.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void DrawRect(int x, int y, int width, int height, int color)
    {
        if (width < 0 || height < 0)
        {
            return;
        }

        FillRect(x, y, width + 1, 1, color);
        FillRect(x, y + height, width + 1, 1, color);
        FillRect(x, y + 1, 1, height - 1, color);
        FillRect(x + width, y + 1, 1, height - 1, color);
    }

    /// <summary>Draws an inclusive Bresenham line, as the DOS routine at 1000:3a1d does.</summary>
    /// <param name="x0">The first column.</param>
    /// <param name="y0">The first row.</param>
    /// <param name="x1">The last column.</param>
    /// <param name="y1">The last row.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void DrawLine(int x0, int y0, int x1, int y1, int color)
    {
        int dx = Math.Abs(x1 - x0);
        int dy = -Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int error = dx + dy;
        while (true)
        {
            SetPixel(x0, y0, color);
            if (x0 == x1 && y0 == y1)
            {
                return;
            }

            int doubled = 2 * error;
            if (doubled >= dy)
            {
                error += dy;
                x0 += sx;
            }

            if (doubled <= dx)
            {
                error += dx;
                y0 += sy;
            }
        }
    }

    /// <summary>Stamps one glyph mask into the text cell at a column and row; set bits take the colour.</summary>
    /// <param name="glyphs">The mask source.</param>
    /// <param name="character">The character to draw.</param>
    /// <param name="column">The text column (8 pixels each).</param>
    /// <param name="row">The text row (8 pixels each).</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void DrawGlyph(IGlyphSource glyphs, char character, int column, int row, int color)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        var mask = glyphs.GetMask(character, out int top);
        for (int y = 0; y < mask.Length; y++)
        {
            for (int x = 0; x < CellSize; x++)
            {
                if ((mask[y] & (0x80 >> x)) != 0)
                {
                    SetPixel(column * CellSize + x, row * CellSize + top + y, color);
                }
            }
        }
    }

    /// <summary>Draws a string one cell per character from a text position; spaces are skipped.</summary>
    /// <param name="glyphs">The mask source.</param>
    /// <param name="text">The string and its first cell.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public void DrawText(IGlyphSource glyphs, ScreenText text, int color)
    {
        for (int i = 0; i < text.Value.Length; i++)
        {
            if (text.Value[i] != ' ')
            {
                DrawGlyph(glyphs, text.Value[i], text.Column + i, text.Row, color);
            }
        }
    }
}
