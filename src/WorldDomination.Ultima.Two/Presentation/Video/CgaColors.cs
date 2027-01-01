namespace WorldDomination.Ultima.Two.Presentation.Video;

/// <summary>
/// The colours of the two video modes the EXE uses. <c>cga_graphics_mode</c> (<c>4a3e</c>) sets BIOS mode 4, then INT 10h <c>AH=0Bh</c> with background 0 (<c>4a46-4a4c</c>) and
/// palette 1 (<c>4a4e-4a54</c>): black, cyan, magenta and white at normal intensity. Text mode 1 uses the 16 standard CGA colours. The RGB values are the
/// IBM CGA monitor's (the same ones DOSBox shows); they are host choices, so only the palette numbers are evidence.
/// </summary>
public static class CgaColors
{
    /// <summary>Mode 4, palette 1, low intensity: pixel value 0 to 3 as opaque ARGB.</summary>
    public static IReadOnlyList<int> Palette1 { get; } = [unchecked((int)0xFF000000), unchecked((int)0xFF00AAAA), unchecked((int)0xFFAA00AA), unchecked((int)0xFFAAAAAA)];

    /// <summary>The 16 text colours (RGBI) as opaque ARGB, indexed by the attribute nibble.</summary>
    public static IReadOnlyList<int> Text { get; } =
    [
        unchecked((int)0xFF000000), unchecked((int)0xFF0000AA), unchecked((int)0xFF00AA00), unchecked((int)0xFF00AAAA),
        unchecked((int)0xFFAA0000), unchecked((int)0xFFAA00AA), unchecked((int)0xFFAA5500), unchecked((int)0xFFAAAAAA),
        unchecked((int)0xFF555555), unchecked((int)0xFF5555FF), unchecked((int)0xFF55FF55), unchecked((int)0xFF55FFFF),
        unchecked((int)0xFFFF5555), unchecked((int)0xFFFF55FF), unchecked((int)0xFFFFFF55), unchecked((int)0xFFFFFFFF),
    ];
}
