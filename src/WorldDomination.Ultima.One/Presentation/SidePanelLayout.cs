using WorldDomination.Ultima.Shared.Presentation;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>Where the 320 x 200 frame and the side panel beside it go in a window (the shared <see cref="FrameLayout"/> with Ultima I's buffer widths).</summary>
public static class SidePanelLayout
{
    /// <summary>
    /// Gets the frame and the side panel to its right. The frame follows <see cref="FrameLayout.Frame(int, int, FrameScaling, PixelAspect)"/> in its share of
    /// the width (640/896), the panel is as tall as the frame and 256/640 of its width (the panel buffer at the overlay's scale), and the pair is
    /// centred together.
    /// </summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <param name="scaling">Fit or whole-number scaling.</param>
    /// <param name="aspect">4:3 or square pixels.</param>
    /// <returns>The destinations of the frame and the panel.</returns>
    public static (PixelRect Frame, PixelRect Panel) WithPanel(int clientWidth, int clientHeight, FrameScaling scaling, PixelAspect aspect) =>
        FrameLayout.WithPanel(clientWidth, clientHeight, scaling, aspect, OverlayBuffer.Width, SidePanelBuffer.Width);
}
