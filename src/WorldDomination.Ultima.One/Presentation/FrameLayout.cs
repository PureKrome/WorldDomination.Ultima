using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// Where the 320 x 200 frame goes in a window, and the side panel beside it. The frame rule itself (fit or whole-number scaling, 4:3 or square pixels) is
/// <see cref="FrameFit"/>, shared with Ultima II; this adds the panel.
/// </summary>
public static class FrameLayout
{
    /// <summary>The smallest client size the host allows (the 4:3 frame stays at least 320 x 240).</summary>
    public const int MinimumWidth = FrameFit.MinimumWidth, MinimumHeight = FrameFit.MinimumHeight;

    /// <summary>The frame's width in source pixels.</summary>
    public const int SourceWidth = FrameFit.SourceWidth;

    /// <summary>The frame's height in source pixels.</summary>
    public const int SourceHeight = FrameFit.SourceHeight;

    /// <summary>Gets the frame rectangle with the default shape (fit, 4:3).</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <returns>The destination of the frame.</returns>
    public static PixelRect Frame(int clientWidth, int clientHeight) => FrameFit.Frame(clientWidth, clientHeight, FrameScaling.Fit, PixelAspect.Dos43);

    /// <summary>Gets the frame rectangle.</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <param name="scaling">Fit or whole-number scaling.</param>
    /// <param name="aspect">4:3 or square pixels.</param>
    /// <returns>The destination of the frame, centred in the window.</returns>
    public static PixelRect Frame(int clientWidth, int clientHeight, FrameScaling scaling, PixelAspect aspect) => FrameFit.Frame(clientWidth, clientHeight, scaling, aspect);

    /// <summary>
    /// Gets the frame and the side panel to its right. The frame follows <see cref="Frame(int, int, FrameScaling, PixelAspect)"/> in its share of
    /// the width (640/896), the panel is as tall as the frame and 256/640 of its width (the panel buffer at the overlay's scale), and the pair is
    /// centred together.
    /// </summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <param name="scaling">Fit or whole-number scaling.</param>
    /// <param name="aspect">4:3 or square pixels.</param>
    /// <returns>The destinations of the frame and the panel.</returns>
    public static (PixelRect Frame, PixelRect Panel) WithPanel(int clientWidth, int clientHeight, FrameScaling scaling, PixelAspect aspect)
    {
        const int frameUnits = OverlayBuffer.Width, panelUnits = SidePanelBuffer.Width;
        var frame = Frame(Math.Max(0, clientWidth) * frameUnits / (frameUnits + panelUnits), clientHeight, scaling, aspect);
        int panelWidth = frame.Width * panelUnits / frameUnits;
        int left = (clientWidth - frame.Width - panelWidth) / 2;
        return (frame with { X = left }, new PixelRect(left + frame.Width, frame.Y, panelWidth, frame.Height));
    }
}
