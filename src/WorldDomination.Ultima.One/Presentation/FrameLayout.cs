namespace WorldDomination.Ultima.One.Presentation;

/// <summary>A rectangle in window pixels.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct PixelRect(int X, int Y, int Width, int Height);

/// <summary>
/// Where the 320 x 200 frame and the save-path strip go in a window. The DOS image fills a 4:3 display, so the frame
/// is the largest 4:3 rectangle that fits above the strip, centred, with whole-pixel division (the rule the WinForms
/// host used: <c>width = min(clientWidth, viewportHeight * 4 / 3)</c>, <c>height = width * 3 / 4</c>). The scale is
/// therefore not forced to a whole number; the host samples the frame by nearest neighbour.
/// </summary>
public static class FrameLayout
{
    /// <summary>The save-path strip height, in pixels.</summary>
    public const int StripHeight = 24;

    /// <summary>The smallest client size the host allows (the 4:3 frame stays at least 320 x 240 plus the strip).</summary>
    public const int MinimumWidth = 336, MinimumHeight = 280;

    /// <summary>Gets the frame rectangle.</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <returns>The destination of the frame.</returns>
    public static PixelRect Frame(int clientWidth, int clientHeight)
    {
        int viewportHeight = Math.Max(0, clientHeight - StripHeight);
        int width = Math.Max(0, Math.Min(clientWidth, viewportHeight * 4 / 3));
        int height = width * 3 / 4;
        return new PixelRect((clientWidth - width) / 2, (viewportHeight - height) / 2, width, height);
    }

    /// <summary>Gets the strip rectangle, docked at the bottom of the window.</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <returns>The strip rectangle.</returns>
    public static PixelRect Strip(int clientWidth, int clientHeight)
    {
        int height = Math.Min(StripHeight, Math.Max(0, clientHeight));
        return new PixelRect(0, Math.Max(0, clientHeight) - height, Math.Max(0, clientWidth), height);
    }
}
