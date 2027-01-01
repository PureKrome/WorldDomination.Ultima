namespace WorldDomination.Ultima.One.Presentation.Overlay;

/// <summary>
/// The 640 x 400 pixel buffer of the in-game overlay (auto-decision M2-Q4): the dimmed game frame at twice its size with the
/// options panel on top, drawn with the same glyph renderer at its native 8 x 8 cells (80 x 50 of them). It is fully opaque,
/// so the host scales it through <see cref="FrameLayout"/> exactly as it scales the 320 x 200 frame (both are 4:3).
/// </summary>
public sealed class OverlayBuffer() : CellCanvas(Width, Height)
{
    /// <summary>The buffer width in pixels (twice the game frame).</summary>
    public const int Width = PixelBuffer.Width * Scale;

    /// <summary>The buffer height in pixels (twice the game frame).</summary>
    public const int Height = PixelBuffer.Height * Scale;

    /// <summary>The factor between a game frame pixel and an overlay pixel.</summary>
    public const int Scale = 2;

    /// <summary>The text columns (8 pixels each).</summary>
    public const int Columns = Width / PixelBuffer.CellSize;

    /// <summary>The text rows (8 pixels each).</summary>
    public const int Rows = Height / PixelBuffer.CellSize;
}
