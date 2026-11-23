namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>A frame-title cap drawn at a text cell: right-pointing (33f3) or left-pointing (3495).</summary>
public sealed record MondainCap(int Column, int Row, bool Right);

/// <summary>Colour roles of the pixels in a cap cell.</summary>
public enum MondainCapRole : byte { Background = 0, Frame = 1, Bright = 2 }

/// <summary>
/// The 8×8 pixel shape of the frame-title caps. 33f3 and 3495 print CP437 character 0x10 or 0x11 in the frame
/// colour (DS:2042) through the BIOS, then overdraw two Bresenham lines in the bright colour (DS:2040) and a
/// vertical edge in the frame colour.
/// </summary>
public static class MondainCaps
{
    // BIOS ROM 8×8 font glyphs 0x10 and 0x11, most significant bit leftmost.
    private static readonly byte[] RightGlyph = [0x80, 0xE0, 0xF8, 0xFE, 0xF8, 0xE0, 0x80, 0x00];
    private static readonly byte[] LeftGlyph = [0x02, 0x0E, 0x3E, 0xFE, 0x3E, 0x0E, 0x02, 0x00];

    /// <summary>Returns 64 roles in row-major order for the cap's 8×8 cell.</summary>
    public static MondainCapRole[] Pixels(bool right)
    {
        var cell = new MondainCapRole[64];
        byte[] glyph = right ? RightGlyph : LeftGlyph;
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if ((glyph[y] & (0x80 >> x)) != 0)
                {
                    cell[y * 8 + x] = MondainCapRole.Frame;
                }
            }
        }

        // 33f3: (0,0)-(7,3) and (7,3)-(0,7); 3495: (7,0)-(0,3) and (0,3)-(7,7).
        if (right)
        {
            Line(cell, 0, 0, 7, 3);
            Line(cell, 7, 3, 0, 7);
        }
        else
        {
            Line(cell, 7, 0, 0, 3);
            Line(cell, 0, 3, 7, 7);
        }

        // The vertical edge in the frame colour: x = 0 for 33f3, x = 7 for 3495, rows 1-6.
        for (int y = 1; y <= 6; y++)
        {
            cell[y * 8 + (right ? 0 : 7)] = MondainCapRole.Frame;
        }

        return cell;
    }

    // 3855: Bresenham stepping along the longer axis.
    private static void Line(MondainCapRole[] cell, int x1, int y1, int x2, int y2)
    {
        int dx = x2 - x1, dy = y2 - y1;
        int stepX = dx < 0 ? -1 : 1, stepY = dy < 0 ? -1 : 1;
        int major = Math.Abs(dx), minor = Math.Abs(dy);

        // The straight step moves along the major axis only; the diagonal step moves both axes.
        int straightX = stepX, straightY = 0;
        if (major < minor)
        {
            (major, minor) = (minor, major);
            (straightX, straightY) = (0, stepY);
        }

        int x = x1, y = y1, error = 2 * minor - major;
        for (int i = 0; i <= major; i++)
        {
            cell[y * 8 + x] = MondainCapRole.Bright;
            if (error < 0)
            {
                x += straightX;
                y += straightY;
                error += 2 * minor;
            }
            else
            {
                x += stepX;
                y += stepY;
                error += 2 * (minor - major);
            }
        }
    }
}
