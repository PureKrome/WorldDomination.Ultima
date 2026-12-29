namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The era-gate position table at <c>CS:2798</c> (40 bytes): 5 eras x 4 positions x (x, y). The gate sits at the pair for the current era
/// and the position index <c>[6e]</c> (0, 2, 4, 6); the byte index is <c>[49] * 8 + [6e]</c>. Read at <c>26de</c>, <c>26e7</c>, <c>271d</c>, <c>2726</c>,
/// <c>2762</c> and <c>276b</c>. The values were checked against the EXE bytes. Evidence: docs/ultima2/exe/ULTIMAII-data.md, "Data tables in the code segment".
/// </summary>
public static class EraGateTable
{
    /// <summary>The number of eras the table covers.</summary>
    public const int EraCount = 5;

    /// <summary>The size of one era's rows in bytes (4 positions of 2 bytes).</summary>
    public const int EraStride = 8;

    private static readonly byte[] Bytes =
    [
        0x1d, 0x38, 0x1f, 0x38, 0x21, 0x38, 0x23, 0x38,
        0x22, 0x08, 0x2f, 0x1c, 0x24, 0x38, 0x14, 0x25,
        0x10, 0x10, 0x30, 0x18, 0x2a, 0x18, 0x13, 0x34,
        0x38, 0x34, 0x1c, 0x0c, 0x21, 0x17, 0x14, 0x34,
        0x12, 0x17, 0x32, 0x22, 0x34, 0x18, 0x08, 0x0b
    ];

    /// <summary>The table size in bytes.</summary>
    public static int Length => Bytes.Length;

    /// <summary>
    /// The gate cell for an era and a position index. False when the index (<c>[49] * 8 + [6e]</c>) would read past the table, which the original does
    /// into the code that follows it; the port does not invent that, and such a record is reported instead.
    /// </summary>
    public static bool TryGet(byte era, byte positionIndex, out byte x, out byte y)
    {
        int index = (era * EraStride) + positionIndex;
        if (index + 1 >= Bytes.Length)
        {
            x = 0;
            y = 0;
            return false;
        }

        x = Bytes[index];
        y = Bytes[index + 1];
        return true;
    }
}
