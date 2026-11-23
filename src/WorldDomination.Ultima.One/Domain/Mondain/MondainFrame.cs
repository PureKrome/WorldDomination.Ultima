using WorldDomination.Ultima.One.Domain.Gen;

namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>
/// The title bands MONDAIN (3bf6, 3c46, 41cf) cuts into the <see cref="GenBorder"/> it finds on screen; the DOS
/// evidence is in docs/exe/MONDAIN.EXE.md. Pixels are palette indices in a 320 × 200 buffer.
/// </summary>
public static class MondainFrame
{
    /// <summary>Screen width in pixels.</summary>
    public const int Width = GenBorder.Width;

    /// <summary>Left and right edge (inclusive) of the title bands (3bf6, 3c46).</summary>
    public const int BandLeft = 0x50, BandRight = 0xd8;

    /// <summary>Left and right edge (inclusive) of the title restore after Ready (41cf).</summary>
    public const int ReadyLeft = 0x7f, ReadyRight = 199;

    /// <summary>3c46: erases the top title band (x 0x50-0xd8, y 0-8) and redraws the border line at y 7.</summary>
    public static void EraseTopBand(Span<int> pixels, int frame, int bright)
    {
        GenBorder.Fill(pixels, BandLeft, 0, BandRight, 8, frame);
        GenBorder.Line(pixels, BandLeft, 7, BandRight, 7, bright);
    }

    /// <summary>3bf6: erases the bottom title band (x 0x50-0xd8, y 0x99-0x9e) and redraws the lines at y 0x9f and 0x98.</summary>
    public static void EraseBottomBand(Span<int> pixels, int frame, int bright)
    {
        GenBorder.Fill(pixels, BandLeft, 0x99, BandRight, 0x9e, frame);
        GenBorder.Line(pixels, BandLeft, 0x9f, BandRight, 0x9f, bright);
        GenBorder.Line(pixels, BandLeft, 0x98, BandRight, 0x98, bright);
    }

    /// <summary>41cf: restores the top border after Ready (x 0x7f-199, y 0-6, then the line at y 7).</summary>
    public static void RestoreTopTitle(Span<int> pixels, int frame, int bright)
    {
        GenBorder.Fill(pixels, ReadyLeft, 0, ReadyRight, 6, frame);
        GenBorder.Line(pixels, ReadyLeft, 7, ReadyRight, 7, bright);
    }
}
