using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>The mask lookup for printable ASCII (<c>0x20</c> to <c>0x7e</c>) over the shared table, 14 rows per character from three rows above the cell.</summary>
public sealed class ConsolasGlyphSource
{
    private const int FirstCode = 0x20;
    private const int LastCode = 0x7e;

    /// <summary>The masks of one character; empty when it has no ink.</summary>
    public static ReadOnlySpan<byte> Mask(char character, out int top)
    {
        top = -ConsolasMasks.Margin;
        return character is < (char)FirstCode or > (char)LastCode ? [] : ConsolasMasks.Get(character - FirstCode);
    }
}
