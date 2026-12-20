namespace WorldDomination.Ultima.Two.Domain.Boot;

/// <summary>The video mode the boot screens are in: <c>text_mode</c> (<c>4a1c</c>) or <c>cga_graphics_mode</c> (<c>4a3e</c>).</summary>
public enum DisplayMode
{
    /// <summary>BIOS mode 1: 40 x 25 colour text.</summary>
    Text,

    /// <summary>BIOS mode 4: CGA 320 x 200; the screen text is drawn over the picture.</summary>
    Cga,
}
