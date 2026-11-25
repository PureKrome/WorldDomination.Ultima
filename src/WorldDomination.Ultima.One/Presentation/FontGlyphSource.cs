using System.Reflection;
using WorldDomination.Ultima.One.Domain.Space;
using StbTrueType = StbTrueTypeSharp.StbTrueType;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The glyph source for game text (#154, revising U1-19): Cascadia Mono (SIL OFL 1.1, embedded unmodified)
/// rasterised once into 1-bit 8 x 8 masks, so every OS draws the same pixels and no OS font is read. Each
/// character is scaled into the cell, centred on its advance width, thresholded, and returned as eight rows with
/// <c>top</c> zero. The ► and ◄ marks stay the hard-coded IBM PC bitmaps (U1-16). Not thread-safe.
/// </summary>
public sealed class FontGlyphSource : IGlyphSource
{
    private const int Cell = PixelBuffer.CellSize;
    private const string ResourceName = "CascadiaMono.ttf";

    // Size, shape and cut-off chosen so caps take rows 0-5 and descenders rows 6-7 of the 8-row cell (no overflow),
    // with the horizontal stretch filling the 8-pixel width the way the wider Consolas glyphs did.
    private const float EmPixels = 8.65f, Stretch = 1.3f;
    // 90 is the highest cut-off that keeps the one-pixel-thick hyphen.
    private const int Baseline = 6, Threshold = 90;

    // Unicode for CP437 0x80-0xFF.
    private const string Cp437High =
        "ÇüéâäàåçêëèïîìÄÅÉæÆôöòûùÿÖÜ¢£¥₧ƒáíóúñÑªº¿⌐¬½¼¡«»░▒▓│┤╡╢╖╕╣║╗╝╜╛┐└┴┬├─┼╞╟╚╔╩╦╠═╬╧╨╤╥╙╘╒╓╫╪┘┌█▄▌▐▀αßΓπΣσµτΦΘΩδ∞φε∩≡±≥≤⌠⌡÷≈°∙·√ⁿ²■ ";

    private static readonly byte[] NoInk = [];

    private readonly byte[] _font;
    private readonly StbTrueType.stbtt_fontinfo _info = new();
    private readonly Dictionary<char, byte[]> _masks = [];

    /// <summary>Loads the embedded font and rasterises the printable CP437 characters.</summary>
    public FontGlyphSource()
    {
        using var stream = typeof(FontGlyphSource).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded font {ResourceName} is missing.");
        _font = new byte[stream.Length];
        stream.ReadExactly(_font);
        if (!InitFont())
        {
            throw new InvalidOperationException($"Embedded font {ResourceName} is not a readable TrueType font.");
        }

        foreach (char character in PrintableCp437)
        {
            _masks[character] = Rasterize(character);
        }
    }

    /// <summary>Gets the characters of CP437 that print: 0x20-0x7E and 0x80-0xFF, as Unicode.</summary>
    public static IEnumerable<char> PrintableCp437 =>
        Enumerable.Range(0x20, 0x5f).Select(code => (char)code).Concat(Cp437High);

    /// <inheritdoc/>
    public ReadOnlySpan<byte> GetMask(char character, out int top)
    {
        top = 0;
        if (character is '►' or '◄')
        {
            return SpaceGlyph.Bitmap(character == '►');
        }

        if (!_masks.TryGetValue(character, out byte[]? mask))
        {
            mask = Rasterize(character);
            _masks[character] = mask;
        }

        return mask;
    }

    private unsafe bool InitFont()
    {
        fixed (byte* data = _font)
        {
            return StbTrueType.stbtt_InitFont(_info, data, 0) != 0;
        }
    }

    private unsafe byte[] Rasterize(char character)
    {
        if (StbTrueType.stbtt_FindGlyphIndex(_info, character) == 0)
        {
            return NoInk;
        }

        const int side = 24, origin = 8;
        float scaleY = StbTrueType.stbtt_ScaleForMappingEmToPixels(_info, EmPixels), scaleX = scaleY * Stretch;
        int advance, bearing;
        StbTrueType.stbtt_GetCodepointHMetrics(_info, character, &advance, &bearing);
        float left = (Cell - advance * scaleX) / 2f, whole = MathF.Floor(left), fraction = left - whole;
        int x0, y0, x1, y1;
        StbTrueType.stbtt_GetCodepointBitmapBoxSubpixel(_info, character, scaleX, scaleY, fraction, 0, &x0, &y0, &x1, &y1);

        // Rasterise into a padded scratch so glyphs wider or taller than the cell clip instead of overrunning.
        var scratch = new byte[side * side];
        int column = origin + (int)whole + x0, row = origin + Baseline + y0;
        fixed (byte* pixels = scratch)
        {
            StbTrueType.stbtt_MakeCodepointBitmapSubpixel(
                _info, pixels + row * side + column, x1 - x0, y1 - y0, side, scaleX, scaleY, fraction, 0, character);
        }

        var mask = new byte[Cell];
        bool any = false;
        for (int y = 0; y < Cell; y++)
        {
            for (int x = 0; x < Cell; x++)
            {
                if (scratch[(origin + y) * side + origin + x] >= Threshold)
                {
                    mask[y] |= (byte)(0x80 >> x);
                    any = true;
                }
            }
        }

        return any ? mask : NoInk;
    }
}
