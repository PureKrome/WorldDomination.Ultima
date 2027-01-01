namespace WorldDomination.Ultima.Launcher.Domain.Games;

/// <summary>One data file that a game's <c>--check</c> found missing or too short.</summary>
/// <param name="Name">The file name.</param>
/// <param name="State">Either <c>missing</c> or <c>tooShort</c>.</param>
/// <param name="Size">The size on disk (0 when missing).</param>
/// <param name="MinimumSize">The smallest size the game accepts.</param>
public sealed record GameCheckFile(string Name, string State, long Size, int MinimumSize);

/// <summary>What a game's <c>--check</c> reported (docs/ultima1/game-files.md, "Check mode").</summary>
/// <param name="Ready">True when the game can start.</param>
/// <param name="GameDirectory">The folder that was checked.</param>
/// <param name="GameDirectorySource">Where the game took the folder from: <c>commandLine</c>, <c>settings</c> or <c>default</c>.</param>
/// <param name="SaveDirectory">The folder the game saves to.</param>
/// <param name="SettingsPath">The game's settings file, or null when the OS gives no per-user folder.</param>
/// <param name="MissingExecutables">The original program files that were not found.</param>
/// <param name="Files">The data files that are missing or too short.</param>
/// <param name="Error">A problem that stopped the check, such as two files that differ only by letter case; null when there is none.</param>
public sealed record GameCheckReport(
    bool Ready,
    string GameDirectory,
    string GameDirectorySource,
    string SaveDirectory,
    string? SettingsPath,
    IReadOnlyList<string> MissingExecutables,
    IReadOnlyList<GameCheckFile> Files,
    string? Error = null);

/// <summary>The outcome of running a game's <c>--check</c>: a report, or the reason no report could be read.</summary>
public abstract record CheckResult
{
    private CheckResult()
    {
    }

    /// <summary>The check ran and printed a valid report (the game may still be not ready).</summary>
    public sealed record Success(GameCheckReport Report) : CheckResult;

    /// <summary>The check could not be run, failed, or printed something unreadable.</summary>
    public sealed record Failure(string Reason) : CheckResult;
}
