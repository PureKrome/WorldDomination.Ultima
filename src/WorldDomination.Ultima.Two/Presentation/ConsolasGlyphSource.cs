namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>The mask table for printable ASCII (<c>0x20</c> to <c>0x7e</c>), 14 rows per character from three rows above the cell.</summary>
public sealed partial class ConsolasGlyphSource
{
    private const int Margin = 3;
    private const int Rows = 8 + (2 * Margin);
    private const int FirstCode = 0x20;
    private const int LastCode = 0x7e;

    /// <summary>The masks of one character; empty when it has no ink.</summary>
    public static ReadOnlySpan<byte> Mask(char character, out int top)
    {
        top = -Margin;
        if (character is < (char)FirstCode or > (char)LastCode)
        {
            return [];
        }

        var mask = Masks.Slice((character - FirstCode) * Rows, Rows);
        return mask.ContainsAnyExcept((byte)0) ? mask : [];
    }
}
