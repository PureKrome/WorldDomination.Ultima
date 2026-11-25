namespace WorldDomination.Ultima.One.Domain.Space;

/// <summary>The ► and ◄ frame-title caps and the prompt marker, as SPACE's 5662 and 5704 build them in an 8 × 8 cell.</summary>
public static class SpaceGlyph
{
    // The BIOS 8 x 8 ROM font glyphs 10h and 11h that 5341 prints (INT 10h AH=0Eh); the EXE holds no copy of them.
    private static readonly byte[] PointRight = [0x80, 0xe0, 0xf8, 0xfe, 0xf8, 0xe0, 0x80, 0x00];
    private static readonly byte[] PointLeft = [0x02, 0x0e, 0x3e, 0xfe, 0x3e, 0x0e, 0x02, 0x00];

    /// <summary>The eight row bytes of the IBM PC BIOS ROM glyph (10h for ►, 11h for ◄); bit 0x80 is the leftmost pixel.</summary>
    /// <param name="pointRight">True for ►, false for ◄.</param>
    public static ReadOnlySpan<byte> Bitmap(bool pointRight) => pointRight ? PointRight : PointLeft;

    /// <summary>
    /// The lit pixels of the cell, relative to its top-left corner. 5662 and 5704 print the character in the accent
    /// colour, draw its two slanted edges in white (583a) and redraw its straight edge in the accent colour.
    /// </summary>
    /// <param name="pointRight">True for the ► built by 5662, false for the ◄ built by 5704.</param>
    public static IReadOnlyList<(int X, int Y, SpaceTextColor Color)> Pixels(bool pointRight)
    {
        var cell = new Dictionary<(int, int), SpaceTextColor>();
        byte[] rows = pointRight ? PointRight : PointLeft;
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if ((rows[y] & (0x80 >> x)) != 0)
                {
                    cell[(x, y)] = SpaceTextColor.Accent;
                }
            }
        }

        int tip = pointRight ? 7 : 0, edge = 7 - tip;
        foreach (var point in SpaceLine.Points((edge, 0), (tip, 3)).Concat(SpaceLine.Points((tip, 3), (edge, 7))))
        {
            cell[point] = SpaceTextColor.Plain;
        }

        foreach (var point in SpaceLine.Points((edge, 1), (edge, 6)))
        {
            cell[point] = SpaceTextColor.Accent;
        }

        return [.. cell.Select(pixel => (pixel.Key.Item1, pixel.Key.Item2, pixel.Value)).Order()];
    }
}
