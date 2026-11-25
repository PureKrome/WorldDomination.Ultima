namespace WorldDomination.Ultima.One.Domain.Gen;

/// <summary>
/// The animated block cursor GEN draws at its key prompts (FUN_1000_41d5, called from the key wait 413c). It is not an XOR:
/// each frame overwrites the 8 x 8 text cell, the set bits of an 8-row shape in the prompt's colour (DS:0a2e) and the
/// clear bits in colour 0. The shapes are DS:09fe, 8 bytes each, row 0 first, bit 0 the left pixel: four frames
/// and a blank fifth that erases the cell. DS:0a2a holds the shape the next draw uses; it starts at 0.
/// </summary>
public sealed class GenCursor
{
    /// <summary>Timer ticks the key wait 39c5 sleeps (3e5e) when no key was read (CS:39da).</summary>
    public const int IdleTicks = 3;

    /// <summary>Timer ticks 39c5 sleeps after a key was read, before it returns the key (CS:39e5).</summary>
    public const int KeyTicks = 1;

    /// <summary>The blank shape the key read draws (CS:41c3 stores 4 into DS:0a2a).</summary>
    public const int BlankShape = 4;

    private const int Frames = 4, RowsPerShape = 8;

    // DS:09fe..0a25, read from the original GEN.EXE.
    private static readonly byte[] Shapes =
    [
        0x66, 0x3c, 0x18, 0x66, 0x66, 0x18, 0x3c, 0x66,
        0x3c, 0x18, 0x66, 0x24, 0x24, 0x66, 0x18, 0x3c,
        0x18, 0x66, 0x24, 0x3c, 0x3c, 0x24, 0x66, 0x18,
        0x66, 0x24, 0x18, 0x18, 0x18, 0x18, 0x3c, 0x66,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00
    ];

    private int _next;

    /// <summary>Gets the shape drawn last (0 to 3 a frame, 4 blank), or -1 before any draw.</summary>
    public int Shape { get; private set; } = -1;

    /// <summary>Gets the 8 pixel rows of a shape.</summary>
    /// <param name="shape">0 to 4.</param>
    /// <returns>One byte per row, bit 0 the leftmost pixel.</returns>
    public static ReadOnlySpan<byte> Rows(int shape)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(shape);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(shape, BlankShape);
        return Shapes.AsSpan(shape * RowsPerShape, RowsPerShape);
    }

    /// <summary>Draws the next frame (41d5): the shape in DS:0a2a, then the shape advances modulo four.</summary>
    /// <param name="visible">False when the prompt passed colour 0, where 41d5 returns before it draws or advances.</param>
    public void Draw(bool visible)
    {
        if (!visible)
        {
            return;
        }

        Shape = _next;
        _next = (_next + 1) & (Frames - 1);
    }

    /// <summary>Erases the cell as a key is read (413c at 41c3): the blank shape is drawn, so the next frame is the second.</summary>
    /// <param name="visible">False when the prompt passed colour 0; the blank shape is then left for the next prompt's first draw.</param>
    public void Erase(bool visible)
    {
        _next = BlankShape;
        Draw(visible);
    }
}
