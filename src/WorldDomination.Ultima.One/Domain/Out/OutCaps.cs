namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>A frame-title cap or prompt marker drawn at a text cell: right-pointing (a3ea) or left-pointing (a48c).</summary>
/// <param name="Column">Text column (pixel x / 8).</param>
/// <param name="Row">Text row (pixel y / 8).</param>
/// <param name="Right">True for the right-pointing glyph (character 0x10), false for the left-pointing one (0x11).</param>
public readonly record struct OutCap(int Column, int Row, bool Right);

/// <summary>Colour roles of the pixels in a cap cell.</summary>
public enum OutCapRole : byte
{
    /// <summary>Not drawn: the BIOS character write leaves the pixels behind the glyph alone.</summary>
    Background = 0,

    /// <summary>Slot <c>DS:3a72</c>: the glyph and the vertical edge.</summary>
    Frame = 1,

    /// <summary>Slot <c>DS:3a70</c>: the two lines that outline the arrow.</summary>
    Bright = 2
}

/// <summary>
/// The 8×8 pixel shape of the caps. <c>a3ea</c> and <c>a48c</c> print CP437 character 0x10 or 0x11 in <c>DS:3a72</c>
/// through the BIOS, then draw two lines (<c>a88b</c>) in <c>DS:3a70</c> and a vertical edge in <c>DS:3a72</c>.
/// </summary>
public static class OutCaps
{
    // BIOS ROM 8×8 font glyphs 0x10 and 0x11, most significant bit leftmost.
    private static readonly byte[] RightGlyph = [0x80, 0xE0, 0xF8, 0xFE, 0xF8, 0xE0, 0x80, 0x00];
    private static readonly byte[] LeftGlyph = [0x02, 0x0E, 0x3E, 0xFE, 0x3E, 0x0E, 0x02, 0x00];

    /// <summary>Returns 64 roles in row-major order for the cap's 8×8 cell.</summary>
    public static OutCapRole[] Pixels(bool right)
    {
        var cell = new OutCapRole[64];
        byte[] glyph = right ? RightGlyph : LeftGlyph;
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if ((glyph[y] & (0x80 >> x)) != 0)
                {
                    cell[y * 8 + x] = OutCapRole.Frame;
                }
            }
        }

        // a3ea: (0,0)-(7,3) and (7,3)-(0,7); a48c: (7,0)-(0,3) and (0,3)-(7,7).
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

        // The vertical edge in DS:3a72: x = 0 for a3ea, x = 7 for a48c, rows 1 to 6.
        for (int y = 1; y <= 6; y++)
        {
            cell[y * 8 + (right ? 0 : 7)] = OutCapRole.Frame;
        }

        return cell;
    }

    // a8ac: Bresenham stepping along the longer axis.
    private static void Line(OutCapRole[] cell, int x1, int y1, int x2, int y2)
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
            cell[y * 8 + x] = OutCapRole.Bright;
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
