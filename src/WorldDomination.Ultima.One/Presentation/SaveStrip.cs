namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The thin strip under the frame that shows where saves go (auto-decision M2-Q3 a). It is drawn with the game's own glyph
/// source, so it needs no UI toolkit: light text on black, at two pixels per font pixel when the text fits that way and
/// at one otherwise, cut with an ellipsis when it still does not fit.
/// </summary>
public static class SaveStrip
{
    private const int Foreground = 0xd0d0d0, Background = 0x000000, Ellipsis = 3;

    /// <summary>Renders the strip.</summary>
    /// <param name="glyphs">The glyph source.</param>
    /// <param name="text">The text.</param>
    /// <param name="width">The strip width in pixels.</param>
    /// <returns>Row-major 0xRRGGBB pixels, <paramref name="width"/> by <see cref="FrameLayout.StripHeight"/>.</returns>
    public static int[] Render(IGlyphSource glyphs, string text, int width)
    {
        ArgumentNullException.ThrowIfNull(glyphs);
        ArgumentNullException.ThrowIfNull(text);
        int height = FrameLayout.StripHeight;
        var pixels = new int[Math.Max(0, width) * height];
        Array.Fill(pixels, Background);
        int cell = PixelBuffer.CellSize;
        int scale = text.Length * cell * 2 + cell * 2 <= width ? 2 : 1;
        int columns = Math.Max(0, (width - cell) / (cell * scale));
        if (text.Length > columns)
        {
            text = columns > Ellipsis ? string.Concat(text.AsSpan(0, columns - Ellipsis), "...") : text[..columns];
        }

        int top = (height - cell * scale) / 2;
        for (int i = 0; i < text.Length; i++)
        {
            var mask = glyphs.GetMask(text[i], out int maskTop);
            for (int row = 0; row < mask.Length; row++)
            {
                for (int bit = 0; bit < cell; bit++)
                {
                    if ((mask[row] & (0x80 >> bit)) == 0)
                    {
                        continue;
                    }

                    int x = cell / 2 + (i * cell + bit) * scale, y = top + (row + maskTop) * scale;
                    for (int dy = 0; dy < scale; dy++)
                    {
                        for (int dx = 0; dx < scale; dx++)
                        {
                            int px = x + dx, py = y + dy;
                            if ((uint)px < (uint)width && (uint)py < (uint)height)
                            {
                                pixels[py * width + px] = Foreground;
                            }
                        }
                    }
                }
            }
        }

        return pixels;
    }
}
