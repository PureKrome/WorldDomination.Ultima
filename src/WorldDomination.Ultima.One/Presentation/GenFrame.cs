using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>GEN frame furniture: corner notches (1000:048a), arrow caps (387e, 3920). The 3ad7 frame is the portable <see cref="GenBorder"/>.</summary>
public static class GenFrame
{
    // IBM 8 x 8 ROM glyphs 10h and 11h, which GEN 1000:357c prints inside the cap cell.
    private static readonly byte[] RightGlyph = [0x80, 0xe0, 0xf8, 0xfe, 0xf8, 0xe0, 0x80, 0x00];
    private static readonly byte[] LeftGlyph = [0x02, 0x0e, 0x3e, 0xfe, 0x3e, 0x0e, 0x02, 0x00];

    /// <summary>Draws 048a: black diagonals and corner pixels.</summary>
    /// <param name="buffer">The frame to draw into.</param>
    /// <param name="black">The 0xRRGGBB colour of the notches.</param>
    public static void DrawNotches(PixelBuffer buffer, int black)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        for (int i = 1; i < 5; i++)
        {
            buffer.DrawLine(i, 0, 0, i, black);
            buffer.DrawLine(319 - i, 0, 319, i, black);
            buffer.DrawLine(0, 199 - i, i, 199, black);
            buffer.DrawLine(319, 199 - i, 319 - i, 199, black);
        }

        int[] top = [0, 0, 0, 5, 5, 0, 319, 0, 314, 0, 319, 5];
        int[] low = [0, 199, 0, 194, 5, 199, 319, 199, 319, 194, 314, 199];
        foreach (int[] points in new[] { top, low })
        {
            for (int i = 0; i < points.Length; i += 2)
            {
                buffer.SetPixel(points[i], points[i + 1], black);
            }
        }
    }

    /// <summary>Draws 387e or 3920: glyph in the border colour, then the outline in the edge colour.</summary>
    /// <param name="buffer">The frame to draw into.</param>
    /// <param name="cap">The cap cell and its direction.</param>
    /// <param name="border">The 0xRRGGBB border colour.</param>
    /// <param name="edge">The 0xRRGGBB edge colour.</param>
    public static void DrawCap(PixelBuffer buffer, GenCap cap, int border, int edge)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        int x = cap.Column * 8;
        int y = cap.Row * 8;
        byte[] glyph = cap.PointsRight ? RightGlyph : LeftGlyph;
        for (int row = 0; row < 8; row++)
        {
            for (int bit = 0; bit < 8; bit++)
            {
                if ((glyph[row] & (0x80 >> bit)) != 0)
                {
                    buffer.SetPixel(x + bit, y + row, border);
                }
            }
        }

        if (cap.PointsRight)
        {
            buffer.DrawLine(x, y, x + 7, y + 3, edge);
            buffer.DrawLine(x + 7, y + 3, x, y + 7, edge);
            buffer.DrawLine(x, y + 1, x, y + 6, border);
        }
        else
        {
            buffer.DrawLine(x + 7, y, x, y + 3, edge);
            buffer.DrawLine(x, y + 3, x + 7, y + 7, edge);
            buffer.DrawLine(x + 7, y + 1, x + 7, y + 6, border);
        }
    }
}
