namespace WorldDomination.Ultima.Shared.Presentation;

/// <summary>
/// The shared 1-bit Consolas mask table (U1-19), used by both games. The table holds one <see cref="Rows"/>-row mask per
/// character: printable ASCII <c>0x20</c> to <c>0x7e</c> first, then CP437 <c>0x80</c> to <c>0xff</c>, each starting
/// <see cref="Margin"/> rows above the 8 x 8 cell.
/// </summary>
public static partial class ConsolasMasks
{
    /// <summary>Gets the rows each mask keeps above and below the 8 x 8 cell.</summary>
    public const int Margin = 3;

    /// <summary>Gets the number of rows in each mask.</summary>
    public const int Rows = 8 + (2 * Margin);

    /// <summary>Gets the mask at a table position, or an empty span when it has no ink.</summary>
    /// <param name="index">The position in table order: 0 is the space, 0x5e is <c>~</c>, then CP437 <c>0x80</c> onward.</param>
    public static ReadOnlySpan<byte> Get(int index)
    {
        var mask = Table.Slice(index * Rows, Rows);
        return mask.ContainsAnyExcept((byte)0) ? mask : [];
    }
}
