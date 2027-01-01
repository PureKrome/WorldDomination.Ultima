namespace WorldDomination.Ultima.Two.Presentation.Video;

/// <summary>
/// The glyph for a character code the game prints with INT 10h <c>AH=9</c>. Ordinary text uses the project-wide 8 x 14 Consolas masks (accepted decision U1-19), so every port has one text look; BEL
/// (<c>0x07</c>), which the BIOS draws as a bullet and which the invalid-stat screen prints (docs/ultima2/exe/ULTIMAII-boot.md, row 5), is the IBM PC bitmap.
/// </summary>
public static class ScreenFont
{
    /// <summary>The cell is 8 x 8 pixels (40 x 25 characters on 320 x 200).</summary>
    public const int CellSize = 8;

    private const byte Bell = 0x07;
    private static readonly byte[] Bullet = [0x00, 0x00, 0x18, 0x3c, 0x3c, 0x18, 0x00, 0x00];

    /// <summary>The ink rows of a code (bit 0x80 is the leftmost pixel), and how many rows above the cell's top the first one lies (negative for rows above). Empty for no ink.</summary>
    public static ReadOnlySpan<byte> Glyph(byte code, out int top)
    {
        if (code == Bell)
        {
            top = 0;
            return Bullet;
        }

        top = 0;
        var symbol = TimePeriodSymbols.Mask(code);
        if (!symbol.IsEmpty)
        {
            return symbol;
        }

        return code is >= 0x20 and <= 0x7e ? ConsolasGlyphSource.Mask((char)code, out top) : [];
    }
}
