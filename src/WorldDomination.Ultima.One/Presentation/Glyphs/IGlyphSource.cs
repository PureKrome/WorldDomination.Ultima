namespace WorldDomination.Ultima.One.Presentation.Glyphs;

/// <summary>Supplies the 8-pixel-wide text-cell masks that <see cref="PixelBuffer.DrawText"/> stamps.</summary>
public interface IGlyphSource
{
    /// <summary>
    /// Gets the mask for a character: one byte per pixel row, where bit 0x80 is the leftmost pixel of the row. A
    /// bitmap font returns the eight rows of its 8 x 8 cell with <paramref name="top"/> zero. A font that draws
    /// outside the cell, such as descenders and accents, returns the rows around it and sets <paramref name="top"/> to
    /// the (negative) cell row of the first byte, so the ink lands on the neighbouring rows as it does in the font.
    /// </summary>
    /// <param name="character">The character to draw.</param>
    /// <param name="top">The row of the first byte relative to the top of the cell.</param>
    /// <returns>The row bytes, or an empty span for a character with no ink.</returns>
    ReadOnlySpan<byte> GetMask(char character, out int top);
}
