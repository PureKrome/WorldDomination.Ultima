using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>One game data file that is not ok, as reported by <c>--check</c>.</summary>
public sealed record GameCheckFile(
    string Name,
    GameFileState State,
    long Size,
    int MinimumSize);

/// <summary>
/// The result of <c>--check</c>: whether the game can start, and what is wrong when it cannot. The JSON shape is documented in
/// docs/game-files.md; a launcher reads it without referencing any game code.
/// </summary>
public sealed record GameCheckResult(
    int SchemaVersion,
    string Game,
    bool Ready,
    string GameDirectory,
    GameDirectorySource GameDirectorySource,
    string SaveDirectory,
    string? SettingsPath,
    IReadOnlyList<string> MissingExecutables,
    IReadOnlyList<GameCheckFile> Files)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    /// <summary>The process exit code: 0 when ready, 1 when not.</summary>
    [JsonIgnore]
    public int ExitCode => Ready ? 0 : 1;

    /// <summary>The result as one JSON object (camelCase names, enum values as camelCase text).</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Options);
}

/// <summary>
/// The check-only mode (<c>--check</c>): runs proof of purchase and the game file inspection against the folder a normal start would use, without
/// throwing, opening a window or writing any file.
/// </summary>
public static class GameCheck
{
    public const int SchemaVersion = 1;
    public const string GameName = "ultima1";

    public static GameCheckResult Run(GameSettingsService settings, string? commandLineDirectory, string defaultDirectory, string saveDirectory, string? settingsPath)
    {
        var resolved = settings.ResolveGameDirectory(commandLineDirectory, defaultDirectory);
        var missing = ProofOfPurchase.FindMissing(resolved.Directory);
        var files = GameFileInspection.Inspect(resolved.Directory).Problems
            .Select(file => new GameCheckFile(file.Name, file.State, file.ActualSize, file.MinimumSize))
            .ToArray();
        return new GameCheckResult(
            SchemaVersion, GameName, missing.Count == 0 && files.Length == 0, resolved.Directory, resolved.Source,
            saveDirectory, settingsPath, missing, files);
    }
}
