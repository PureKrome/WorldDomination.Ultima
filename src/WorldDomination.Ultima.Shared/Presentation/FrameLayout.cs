namespace WorldDomination.Ultima.Shared.Presentation;

/// <summary>A rectangle in window pixels.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public readonly record struct PixelRect(int X, int Y, int Width, int Height);

/// <summary>How the frame is sized inside the window.</summary>
public enum FrameScaling
{
    /// <summary>The largest rectangle of the right shape that fits, not forced to a whole scale (the M2 behaviour and the default).</summary>
    Fit,

    /// <summary>The largest whole-number multiple of the base size that fits, so every source pixel is the same size; falls back to fit when not even 1x fits.</summary>
    Integer
}

/// <summary>The shape of one source pixel.</summary>
public enum PixelAspect
{
    /// <summary>The DOS image fills a 4:3 display: the 320 x 200 frame is shown as 4:3 (pixels 1.2 times taller than wide; the default).</summary>
    Dos43,

    /// <summary>Square pixels: the 320 x 200 frame is shown as 8:5.</summary>
    Square
}

/// <summary>
/// Where the 320 x 200 frame goes in a window. By default the frame is the largest 4:3 rectangle that
/// fits the window, centred, with whole-pixel division (the rule the WinForms host used:
/// <c>width = min(clientWidth, viewportHeight * 4 / 3)</c>, <c>height = width * 3 / 4</c>), so the scale is not forced to
/// a whole number; the host samples the frame by nearest neighbour. The scaling and pixel-aspect options (enhancement 3, stage 1)
/// choose an integer scale or square pixels instead; their defaults give exactly the rule above.
/// </summary>
public static class FrameLayout
{
    /// <summary>The smallest client size the host allows (the 4:3 frame stays at least 320 x 240).</summary>
    public const int MinimumWidth = 336, MinimumHeight = 256;

    /// <summary>The frame's width in source pixels.</summary>
    public const int SourceWidth = 320;

    /// <summary>The frame's height in source pixels.</summary>
    public const int SourceHeight = 200;

    /// <summary>Gets the frame rectangle with the default shape (fit, 4:3).</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <returns>The destination of the frame.</returns>
    public static PixelRect Frame(int clientWidth, int clientHeight) => Frame(clientWidth, clientHeight, FrameScaling.Fit, PixelAspect.Dos43);

    /// <summary>Gets the frame rectangle.</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <param name="scaling">Fit or whole-number scaling.</param>
    /// <param name="aspect">4:3 or square pixels.</param>
    /// <returns>The destination of the frame, centred in the window.</returns>
    public static PixelRect Frame(int clientWidth, int clientHeight, FrameScaling scaling, PixelAspect aspect)
    {
        int viewportHeight = Math.Max(0, clientHeight);

        // The shape as a ratio num:den (4:3 or 8:5), and the base height of one whole-number step (240 or 200).
        (int num, int den, int baseHeight) = aspect == PixelAspect.Square ? (8, 5, SourceHeight) : (4, 3, 240);
        int width = Math.Max(0, Math.Min(clientWidth, viewportHeight * num / den));
        int height = width * den / num;
        if (scaling == FrameScaling.Integer)
        {
            int scale = Math.Min(clientWidth / SourceWidth, viewportHeight / baseHeight);
            if (scale >= 1)
            {
                (width, height) = (SourceWidth * scale, baseHeight * scale);
            }
        }

        return new PixelRect((clientWidth - width) / 2, (viewportHeight - height) / 2, width, height);
    }

    /// <summary>
    /// Gets the frame and a side panel to its right. The frame follows <see cref="Frame(int, int, FrameScaling, PixelAspect)"/> in its share of
    /// the width (<paramref name="frameUnits"/> out of <paramref name="frameUnits"/> + <paramref name="panelUnits"/>), the panel is as tall as the
    /// frame and <paramref name="panelUnits"/> / <paramref name="frameUnits"/> of its width, and the pair is centred together.
    /// </summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <param name="scaling">Fit or whole-number scaling.</param>
    /// <param name="aspect">4:3 or square pixels.</param>
    /// <param name="frameUnits">The frame buffer's width, in the units the panel is measured in.</param>
    /// <param name="panelUnits">The panel buffer's width, in the same units.</param>
    /// <returns>The destinations of the frame and the panel.</returns>
    public static (PixelRect Frame, PixelRect Panel) WithPanel(int clientWidth, int clientHeight, FrameScaling scaling, PixelAspect aspect, int frameUnits, int panelUnits)
    {
        var frame = Frame(Math.Max(0, clientWidth) * frameUnits / (frameUnits + panelUnits), clientHeight, scaling, aspect);
        int panelWidth = frame.Width * panelUnits / frameUnits;
        int left = (clientWidth - frame.Width - panelWidth) / 2;
        return (frame with { X = left }, new PixelRect(left + frame.Width, frame.Y, panelWidth, frame.Height));
    }
}
