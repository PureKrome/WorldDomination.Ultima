namespace WorldDomination.Ultima.Two.Domain.Display;

/// <summary>
/// How the window shows the game (enhancement 3 stage 1, #292): the window size, full screen, scaling and pixel shape, with the ids and values Ultima I saves. Every default is what the
/// port did before the options existed (a 960 x 720 window, windowed, fit, 4:3), so with no settings the picture does not change. A value that is not one of the choices is the default.
/// </summary>
public sealed record GameDisplay
{
    /// <summary>The window size choices: 2, 3 or 4 times 320 x 240.</summary>
    public static IReadOnlyList<string> WindowSizes { get; } = ["2x", "3x", "4x"];

    /// <summary>The scaling choices: the largest 4:3 (or 8:5) rectangle that fits, or the largest whole multiple of the frame.</summary>
    public static IReadOnlyList<string> ScalingModes { get; } = ["fit", "integer"];

    /// <summary>The pixel shape choices: <c>4:3</c> fills a 4:3 display as on DOS, <c>square</c> shows the 320 x 200 frame as 8:5.</summary>
    public static IReadOnlyList<string> Aspects { get; } = ["4:3", "square"];

    /// <summary>The window size, one of <see cref="WindowSizes"/>; <c>3x</c> (960 x 720) is the port's start size.</summary>
    public string WindowSize { get; init; } = "3x";

    /// <summary>Whether the game fills the screen (borderless, at the desktop size).</summary>
    public bool Fullscreen { get; init; }

    /// <summary>The scaling, one of <see cref="ScalingModes"/>.</summary>
    public string Scaling { get; init; } = "fit";

    /// <summary>The pixel shape, one of <see cref="Aspects"/>.</summary>
    public string Aspect { get; init; } = "4:3";

    /// <summary>The window size as a multiple of 320 x 240.</summary>
    public int WindowScale => WindowSize[0] - '0';

    /// <summary>Builds the options from saved values; a missing value or one that is not a choice gives the default.</summary>
    /// <param name="windowSize">The saved window size.</param>
    /// <param name="fullscreen">The saved full screen switch.</param>
    /// <param name="scaling">The saved scaling.</param>
    /// <param name="aspect">The saved pixel shape.</param>
    /// <returns>The options.</returns>
    public static GameDisplay From(string? windowSize, bool? fullscreen, string? scaling, string? aspect)
    {
        var defaults = new GameDisplay();
        return new GameDisplay
        {
            WindowSize = Choice(WindowSizes, windowSize, defaults.WindowSize),
            Fullscreen = fullscreen == true,
            Scaling = Choice(ScalingModes, scaling, defaults.Scaling),
            Aspect = Choice(Aspects, aspect, defaults.Aspect),
        };
    }

    /// <summary>The choice after <paramref name="current"/> in <paramref name="choices"/>, wrapping to the first; the first when <paramref name="current"/> is not one.</summary>
    /// <param name="choices">The choices in order.</param>
    /// <param name="current">The current choice.</param>
    /// <returns>The next choice.</returns>
    public static string Cycle(IReadOnlyList<string> choices, string current)
    {
        ArgumentNullException.ThrowIfNull(choices);
        int index = -1;
        for (int i = 0; i < choices.Count; i++)
        {
            if (string.Equals(choices[i], current, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        return choices[(index + 1) % choices.Count];
    }

    private static string Choice(IReadOnlyList<string> choices, string? value, string fallback)
    {
        foreach (string choice in choices)
        {
            if (string.Equals(choice, value, StringComparison.Ordinal))
            {
                return choice;
            }
        }

        return fallback;
    }
}
