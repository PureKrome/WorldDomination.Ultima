namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// The window and display choices of the port (enhancement 15, U2-H6, #292), the same four Ultima I has: window size, full screen, scaling and pixel shape. The defaults are the faithful
/// look the port had before they existed: a 960 x 720 window, not full screen, scaled to fit, 4:3 pixels as on DOS. The saved texts are Ultima I's own (<c>2x</c> to <c>4x</c>,
/// <c>fit</c> or <c>integer</c>, <c>4:3</c> or <c>square</c>) so the launcher's list and the game agree; a missing or unknown text means the default.
/// </summary>
public sealed record DisplaySettings
{
    /// <summary>The smallest window scale (times 320 x 240).</summary>
    public const int MinimumScale = 2;

    /// <summary>The largest window scale (times 320 x 240).</summary>
    public const int MaximumScale = 4;

    /// <summary>The window scale of the default look.</summary>
    public const int DefaultScale = 3;

    /// <summary>The window size as a multiple of 320 x 240: 2, 3 or 4 (640 x 480, 960 x 720, 1280 x 960).</summary>
    public int WindowScale { get; init; } = DefaultScale;

    /// <summary>Whether the game fills the screen.</summary>
    public bool Fullscreen { get; init; }

    /// <summary>True for whole-number steps, false (the default) to fit the window.</summary>
    public bool IntegerScaling { get; init; }

    /// <summary>True for square pixels, false (the default) for the 4:3 shape of DOS.</summary>
    public bool SquarePixels { get; init; }

    /// <summary>The window width the size choice asks for, in pixels.</summary>
    public int WindowWidth => 320 * WindowScale;

    /// <summary>The window height the size choice asks for, in pixels.</summary>
    public int WindowHeight => 240 * WindowScale;

    /// <summary>The saved text of the window size (<c>2x</c>, <c>3x</c> or <c>4x</c>).</summary>
    public string WindowSizeText => $"{WindowScale}x";

    /// <summary>The saved text of the scaling (<c>fit</c> or <c>integer</c>).</summary>
    public string ScalingText => IntegerScaling ? "integer" : "fit";

    /// <summary>The saved text of the pixel shape (<c>4:3</c> or <c>square</c>).</summary>
    public string AspectText => SquarePixels ? "square" : "4:3";

    /// <summary>Reads the choices from their saved texts; a missing or unknown text gives the default for that choice.</summary>
    /// <param name="windowSize">The saved window size.</param>
    /// <param name="fullscreen">The saved full screen choice.</param>
    /// <param name="scaling">The saved scaling.</param>
    /// <param name="aspect">The saved pixel shape.</param>
    /// <returns>The choices.</returns>
    public static DisplaySettings FromText(string? windowSize, bool? fullscreen, string? scaling, string? aspect) => new()
    {
        WindowScale = windowSize is { Length: 2 } && windowSize[1] == 'x' && windowSize[0] is >= '2' and <= '4' ? windowSize[0] - '0' : DefaultScale,
        Fullscreen = fullscreen == true,
        IntegerScaling = scaling == "integer",
        SquarePixels = aspect == "square",
    };
}
