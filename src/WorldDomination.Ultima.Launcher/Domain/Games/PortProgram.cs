namespace WorldDomination.Ultima.Launcher.Domain.Games;

/// <summary>Where the launcher got a game's port program from.</summary>
public enum PortSource
{
    /// <summary>The player chose it (the launcher's <c>settings.json</c>).</summary>
    Chosen,

    /// <summary>The default: the game exe in the launcher's own folder.</summary>
    BesideLauncher
}

/// <summary>A port program path and where it came from.</summary>
/// <param name="Path">The program to check and start.</param>
/// <param name="Source">Where it came from.</param>
/// <param name="ChosenUnusable">True when the player's stored path was not a full path and the default is used instead.</param>
public sealed record PortProgram(string Path, PortSource Source, bool ChosenUnusable = false)
{
    /// <summary>The source as shown to the player.</summary>
    public string SourceText => Source == PortSource.Chosen
        ? "chosen in Settings"
        : ChosenUnusable ? "beside the launcher; the path chosen in Settings is not a full path" : "beside the launcher";

    /// <summary>The hover line.</summary>
    public string Line => $"Port program: {Path} ({SourceText})";

    /// <summary>Chosen path (a full path) wins; blank or unusable falls back to the default beside the launcher.</summary>
    public static PortProgram Resolve(string? stored, string defaultPath)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return new PortProgram(defaultPath, PortSource.BesideLauncher);
        }

        return System.IO.Path.IsPathFullyQualified(stored)
            ? new PortProgram(stored, PortSource.Chosen)
            : new PortProgram(defaultPath, PortSource.BesideLauncher, ChosenUnusable: true);
    }
}
