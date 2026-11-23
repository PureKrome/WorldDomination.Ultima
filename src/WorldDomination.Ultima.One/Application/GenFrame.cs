using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Application;

/// <summary>GEN frame furniture: corner notches (1000:048a), arrow caps (387e, 3920). The 3ad7 frame is the portable <see cref="GenBorder"/>.</summary>
internal static class GenFrame
{
    // IBM 8 x 8 ROM glyphs 10h and 11h, which GEN 1000:357c prints inside the cap cell.
    private static readonly byte[] RightGlyph = [0x80, 0xe0, 0xf8, 0xfe, 0xf8, 0xe0, 0x80, 0x00];
    private static readonly byte[] LeftGlyph = [0x02, 0x0e, 0x3e, 0xfe, 0x3e, 0x0e, 0x02, 0x00];

    /// <summary>Draws 048a: black diagonals and corner pixels.</summary>
    public static void DrawNotches(Graphics graphics, Color black)
    {
        using var brush = new SolidBrush(black);
        for (int i = 1; i < 5; i++)
        {
            Line(graphics, brush, i, 0, 0, i);
            Line(graphics, brush, 319 - i, 0, 319, i);
            Line(graphics, brush, 0, 199 - i, i, 199);
            Line(graphics, brush, 319, 199 - i, 319 - i, 199);
        }

        int[] top = [0, 0, 0, 5, 5, 0, 319, 0, 314, 0, 319, 5];
        int[] low = [0, 199, 0, 194, 5, 199, 319, 199, 319, 194, 314, 199];
        foreach (int[] points in new[] { top, low })
        {
            for (int i = 0; i < points.Length; i += 2)
            {
                Pixel(graphics, brush, points[i], points[i + 1]);
            }
        }
    }

    /// <summary>Draws 387e or 3920: glyph in the border colour, then the outline in the edge colour.</summary>
    public static void DrawCap(Graphics graphics, GenCap cap, Color border, Color edge)
    {
        int x = cap.Column * 8;
        int y = cap.Row * 8;
        using var borderBrush = new SolidBrush(border);
        using var edgeBrush = new SolidBrush(edge);
        byte[] glyph = cap.PointsRight ? RightGlyph : LeftGlyph;
        for (int row = 0; row < 8; row++)
        {
            for (int bit = 0; bit < 8; bit++)
            {
                if ((glyph[row] & (0x80 >> bit)) != 0)
                {
                    Pixel(graphics, borderBrush, x + bit, y + row);
                }
            }
        }

        if (cap.PointsRight)
        {
            Line(graphics, edgeBrush, x, y, x + 7, y + 3);
            Line(graphics, edgeBrush, x + 7, y + 3, x, y + 7);
            Line(graphics, borderBrush, x, y + 1, x, y + 6);
        }
        else
        {
            Line(graphics, edgeBrush, x + 7, y, x, y + 3);
            Line(graphics, edgeBrush, x, y + 3, x + 7, y + 7);
            Line(graphics, borderBrush, x + 7, y + 1, x + 7, y + 6);
        }
    }

    private static void Pixel(Graphics graphics, Brush brush, int x, int y) =>
        graphics.FillRectangle(brush, x, y, 1, 1);

    // Inclusive Bresenham line, as DOS 1000:3a1d.
    private static void Line(Graphics graphics, Brush brush, int x0, int y0, int x1, int y1)
    {
        int dx = Math.Abs(x1 - x0);
        int dy = -Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int error = dx + dy;
        while (true)
        {
            Pixel(graphics, brush, x0, y0);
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
}
