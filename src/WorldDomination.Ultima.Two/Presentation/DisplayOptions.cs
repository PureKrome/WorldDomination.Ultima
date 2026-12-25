using WorldDomination.Ultima.Shared.Presentation;
using WorldDomination.Ultima.Two.Domain.Display;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The window's view of <see cref="GameDisplay"/>: the size it asks for, whether it fills the screen, and where the 320 x 200 frame goes in it. The defaults give the 960 x 720 window and the
/// largest centred 4:3 rectangle the port always drew.
/// </summary>
/// <param name="Display">The chosen options.</param>
public sealed record DisplayOptions(GameDisplay Display)
{
    /// <summary>The window width the size option asks for, in pixels.</summary>
    public int WindowWidth => 320 * Display.WindowScale;

    /// <summary>The window height the size option asks for, in pixels.</summary>
    public int WindowHeight => 240 * Display.WindowScale;

    /// <summary>Whether the game fills the screen.</summary>
    public bool Fullscreen => Display.Fullscreen;

    /// <summary>How the frame is sized in the window.</summary>
    public FrameScaling Scaling => Display.Scaling == "integer" ? FrameScaling.Integer : FrameScaling.Fit;

    /// <summary>The shape of a source pixel.</summary>
    public PixelAspect Aspect => Display.Aspect == "square" ? PixelAspect.Square : PixelAspect.Dos43;

    /// <summary>The frame rectangle for a window of this client size under the current scaling and pixel shape.</summary>
    /// <param name="clientWidth">The client width.</param>
    /// <param name="clientHeight">The client height.</param>
    /// <returns>The frame destination.</returns>
    public PixelRect Frame(int clientWidth, int clientHeight) => FrameLayout.Frame(clientWidth, clientHeight, Scaling, Aspect);
}
