namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>
/// The screen border MONDAIN finds on screen and never draws itself. <c>init_graphics(0)</c> (3f58) does not set
/// a video mode, and neither OUT (<c>main</c> calls <c>b2ae(0)</c>) nor <c>exec_with_player</c> (1135) clears the
/// screen, so the "game loads" frame GEN drew with <c>3ad7</c> before launching OUT is still there. MONDAIN only
/// clears (8,8)-(311,151) and the message area, and cuts the title bands (3bf6, 3c46, 41cf) into this border.
/// Pixels are written as palette indices into a 320 × 200 buffer.
/// </summary>
public static class MondainFrame
{
    /// <summary>Screen width in pixels.</summary>
    public const int Width = 320;

    /// <summary>Left and right edge (inclusive) of the title bands (3bf6, 3c46).</summary>
    public const int BandLeft = 0x50, BandRight = 0xd8;

    /// <summary>Left and right edge (inclusive) of the title restore after Ready (41cf).</summary>
    public const int ReadyLeft = 0x7f, ReadyRight = 199;

    // 3d41 with colour 0: the pixels next to the top corners.
    private static readonly (int X, int Y)[] Corners = [(0, 0), (0, 5), (5, 0), (0x13f, 0), (0x13a, 0), (0x13f, 5)];

    /// <summary>Paints 3ad7: border bars in <paramref name="frame"/>, edge lines in <paramref name="bright"/> and the black corner notches.</summary>
    public static void Paint(Span<int> pixels, int frame, int bright, int black)
    {
        Fill(pixels, 0, 0, 0x13c, 6, frame);
        Fill(pixels, 0, 7, 7, 0x9e, frame);
        Fill(pixels, 0x138, 2, 0x13f, 0x9e, frame);
        Fill(pixels, 0, 0x98, 0x13f, 0x9e, frame);
        Line(pixels, 8, 7, 0x137, 7, bright);
        Line(pixels, 7, 8, 7, 0x97, bright);
        Line(pixels, 0x138, 8, 0x138, 0x97, bright);
        Line(pixels, 8, 0x98, 0x137, 0x98, bright);

        // The status split under the message area: bright lines at x 0xf1 and 0xf6 over y 0x9f-199.
        Line(pixels, 0, 0x9f, 0x13f, 0x9f, bright);
        Line(pixels, 0xf1, 0x9f, 0xf1, 199, bright);
        Line(pixels, 0xf6, 0x9f, 0xf6, 199, bright);
        for (int i = 1; i < 5; i++)
        {
            Line(pixels, i, 0, 0, i, black);
            Line(pixels, 0x13f - i, 0, 0x13f, i, black);
            Line(pixels, i + 0xf1, 0x9f, i + 0xf1, 199, frame);
        }

        foreach (var (x, y) in Corners)
        {
            pixels[y * Width + x] = black;
        }
    }

    /// <summary>3c46: erases the top title band (x 0x50-0xd8, y 0-8) and redraws the border line at y 7.</summary>
    public static void EraseTopBand(Span<int> pixels, int frame, int bright)
    {
        Fill(pixels, BandLeft, 0, BandRight, 8, frame);
        Line(pixels, BandLeft, 7, BandRight, 7, bright);
    }

    /// <summary>3bf6: erases the bottom title band (x 0x50-0xd8, y 0x99-0x9e) and redraws the lines at y 0x9f and 0x98.</summary>
    public static void EraseBottomBand(Span<int> pixels, int frame, int bright)
    {
        Fill(pixels, BandLeft, 0x99, BandRight, 0x9e, frame);
        Line(pixels, BandLeft, 0x9f, BandRight, 0x9f, bright);
        Line(pixels, BandLeft, 0x98, BandRight, 0x98, bright);
    }

    /// <summary>41cf: restores the top border after Ready (x 0x7f-199, y 0-6, then the line at y 7).</summary>
    public static void RestoreTopTitle(Span<int> pixels, int frame, int bright)
    {
        Fill(pixels, ReadyLeft, 0, ReadyRight, 6, frame);
        Line(pixels, ReadyLeft, 7, ReadyRight, 7, bright);
    }

    // Inclusive rectangle, as the fill routine.
    private static void Fill(Span<int> pixels, int left, int top, int right, int bottom, int colour)
    {
        for (int y = top; y <= bottom; y++)
        {
            pixels.Slice(y * Width + left, right - left + 1).Fill(colour);
        }
    }

    // Inclusive horizontal, vertical or 45-degree line, which is all 3ad7 and the bands draw.
    private static void Line(Span<int> pixels, int x1, int y1, int x2, int y2, int colour)
    {
        int stepX = Math.Sign(x2 - x1), stepY = Math.Sign(y2 - y1);
        int count = Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1));
        for (int i = 0; i <= count; i++)
        {
            pixels[(y1 + i * stepY) * Width + x1 + i * stepX] = colour;
        }
    }
}
