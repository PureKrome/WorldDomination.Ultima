using System.Globalization;

namespace WorldDomination.Ultima.Launcher.Domain;

/// <summary>The kind of status line shown for a game.</summary>
public enum StatusKind
{
    Ready,
    NotFound,
    CannotCheck,
    ComingSoon
}

/// <summary>What the launcher shows for one game: a one-line summary and the lines for the (i) tooltip.</summary>
/// <param name="Kind">The kind of summary.</param>
/// <param name="Summary">The one-line summary, e.g. "Ready" or "Not Found".</param>
/// <param name="Details">The tooltip lines. Empty for games that are not ported yet.</param>
public sealed record GameStatus(StatusKind Kind, string Summary, IReadOnlyList<string> Details)
{
    /// <summary>True only when the game was checked and can start.</summary>
    public bool CanStart => Kind == StatusKind.Ready;

    /// <summary>The tooltip as one text block.</summary>
    public string DetailsText => string.Join(Environment.NewLine, Details);

    public static GameStatus ComingSoon { get; } = new(StatusKind.ComingSoon, "Coming Soon", []);

    /// <summary>Maps a check result, the folder the launcher passed (null when it passed none) and the game program path to a status.</summary>
    public static GameStatus From(CheckResult result, GameFolder? folder, string executablePath) => result switch
    {
        CheckResult.Success success => FromReport(success.Report, folder),
        CheckResult.Failure failure => new GameStatus(
            StatusKind.CannotCheck,
            "Cannot check",
            [failure.Reason, $"Game program: {executablePath}", .. FolderLines(folder)]),
        _ => throw new ArgumentOutOfRangeException(nameof(result))
    };

    private static GameStatus FromReport(GameCheckReport report, GameFolder? folder)
    {
        var lines = new List<string>
        {
            $"Game folder: {report.GameDirectory} ({SourceText(report, folder)})",
            $"Save folder: {report.SaveDirectory}",
            $"Settings file: {report.SettingsPath ?? "none (no per-user folder on this system)"}"
        };

        if (report.MissingExecutables.Count > 0)
        {
            lines.Add($"Missing programs: {string.Join(", ", report.MissingExecutables)}");
        }

        foreach (var file in report.Files)
        {
            lines.Add(file.State == "tooShort"
                ? string.Create(CultureInfo.InvariantCulture, $"Too short: {file.Name} ({file.Size} of at least {file.MinimumSize} bytes)")
                : $"Missing: {file.Name}");
        }

        return new GameStatus(report.Ready ? StatusKind.Ready : StatusKind.NotFound, report.Ready ? "Ready" : "Not Found", lines);
    }

    private static string SourceText(GameCheckReport report, GameFolder? folder) => folder?.SourceText ?? report.GameDirectorySource switch
    {
        "commandLine" => "from the command line",
        "settings" => "from the game's settings file",
        _ => "game default"
    };

    private static IEnumerable<string> FolderLines(GameFolder? folder) =>
        folder is null ? [] : [$"Game folder: {folder.Path} ({folder.SourceText})"];
}
