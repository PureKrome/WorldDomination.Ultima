namespace WorldDomination.Ultima.One.Presentation.Panels;

/// <summary>
/// The 256 x 400 pixel buffer of the side panel (the dungeon map and the quest log beside the game frame while it runs). It has the
/// overlay's pixel scale (half a game pixel each way), so the host draws it at the frame's height and 256/640 of the frame's width
/// (<see cref="FrameLayout.WithPanel"/>).
/// </summary>
public sealed class SidePanelBuffer() : CellCanvas(Width, Height)
{
    /// <summary>The buffer width in pixels (32 text columns).</summary>
    public const int Width = 256;

    /// <summary>The buffer height in pixels, the same as the overlay's.</summary>
    public const int Height = OverlayBuffer.Height;

    /// <summary>The text columns.</summary>
    public const int Columns = Width / PixelBuffer.CellSize;

    /// <summary>The text rows.</summary>
    public const int Rows = Height / PixelBuffer.CellSize;
}
