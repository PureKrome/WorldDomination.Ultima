namespace WorldDomination.Ultima.One.Domain.Gen;

/// <summary>
/// The screen border GEN <c>1000:3ad7</c> draws before it launches OUT (<c>1643</c> clears the screen first). OUT
/// (<c>b2ae(0)</c>) and MONDAIN set no video mode and clear only the view and the message area, so this frame stays
/// under both; they cut only their title bands into it. Pixels are palette indices in a 320 × 200 buffer.
/// </summary>
public static class GenBorder
{
    /// <summary>Screen width in pixels.</summary>
    public const int Width = 320;

    /// <summary>Screen height in pixels.</summary>
    public const int Height = 200;

    // 3d41 with colour 0: the pixels next to the top corners.
    private static readonly (int X, int Y)[] Corners = [(0, 0), (0, 5), (5, 0), (0x13f, 0), (0x13a, 0), (0x13f, 5)];

    /// <summary>
    /// Paints 3ad7: bars in <paramref name="frame"/> (<c>DS:2042</c>), edge lines in <paramref name="bright"/>
    /// (<c>DS:2040</c>), the status split at x 0xf1 and 0xf6 under the message area, and the black notches at the top
    /// corners only. The bottom notches belong to 048a, which 3ad7 does not call for them.
    /// </summary>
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

    /// <summary>Fills an inclusive rectangle, as the DOS fill routine.</summary>
    internal static void Fill(Span<int> pixels, int left, int top, int right, int bottom, int colour)
    {
        for (int y = top; y <= bottom; y++)
        {
            pixels.Slice(y * Width + left, right - left + 1).Fill(colour);
        }
    }

    /// <summary>Draws an inclusive horizontal, vertical or 45-degree line, which is all 3ad7 and the title bands draw.</summary>
    internal static void Line(Span<int> pixels, int x1, int y1, int x2, int y2, int colour)
    {
        int stepX = Math.Sign(x2 - x1), stepY = Math.Sign(y2 - y1);
        int count = Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1));
        for (int i = 0; i <= count; i++)
        {
            pixels[(y1 + i * stepY) * Width + x1 + i * stepX] = colour;
        }
    }
}
