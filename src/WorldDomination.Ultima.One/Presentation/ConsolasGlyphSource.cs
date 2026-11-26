using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The glyph source for game text (U1-19): the Consolas look the WinForms host drew, kept as a fixed table of 1-bit masks
/// so every OS draws the same pixels with no font file, font library or OS font. Consolas inks descenders, accents and a
/// few marks outside the 8 x 8 cell, so each mask is <see cref="Rows"/> rows starting <see cref="Margin"/> rows above the
/// cell. The ► and ◄ marks stay the hard-coded IBM PC bitmaps (U1-16). Characters outside CP437 have no ink.
/// </summary>
public sealed partial class ConsolasGlyphSource : IGlyphSource
{
    /// <summary>Gets the rows each mask keeps above and below the cell.</summary>
    public const int Margin = 3;

    /// <summary>Gets the number of rows in each mask.</summary>
    public const int Rows = PixelBuffer.CellSize + 2 * Margin;

    // Unicode for CP437 0x80-0xFF.
    private const string Cp437High =
        "ÇüéâäàåçêëèïîìÄÅÉæÆôöòûùÿÖÜ¢£¥₧ƒáíóúñÑªº¿⌐¬½¼¡«»░▒▓│┤╡╢╖╕╣║╗╝╜╛┐└┴┬├─┼╞╟╚╔╩╦╠═╬╧╨╤╥╙╘╒╓╫╪┘┌█▄▌▐▀αßΓπΣσµτΦΘΩδ∞φε∩≡±≥≤⌠⌡÷≈°∙·√ⁿ²■ ";

    private static readonly Dictionary<char, int> Index =
        PrintableCp437.Select((character, index) => (character, index)).ToDictionary(pair => pair.character, pair => pair.index);

    /// <summary>Gets the characters of CP437 that print: 0x20-0x7E and 0x80-0xFF, as Unicode, in table order.</summary>
    public static IEnumerable<char> PrintableCp437 =>
        Enumerable.Range(0x20, 0x5f).Select(code => (char)code).Concat(Cp437High);

    /// <inheritdoc/>
    public ReadOnlySpan<byte> GetMask(char character, out int top)
    {
        if (character is '►' or '◄')
        {
            top = 0;
            return SpaceGlyph.Bitmap(character == '►');
        }

        top = -Margin;
        if (!Index.TryGetValue(character, out int index))
        {
            return [];
        }

        var mask = Masks.Slice(index * Rows, Rows);
        return mask.ContainsAnyExcept((byte)0) ? mask : [];
    }
}
