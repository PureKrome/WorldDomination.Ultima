using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// The result of <c>--check</c>: whether the game can start, and what is wrong when it cannot. The JSON shape is the launcher's common <c>--check</c> shape
/// (docs/ultima2/game-files.md), so the launcher reads both without referencing any game code; <c>game</c> is <c>ultima2</c>.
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
    IReadOnlyList<GameCheckFile> Files,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Error = null)
{
    // The enum converters are the generic (trim-safe) ones; the source-generated context supplies the type metadata.
    private static readonly GameCheckJsonContext Context = new(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters =
        {
            new JsonStringEnumConverter<GameDirectorySource>(JsonNamingPolicy.CamelCase),
            new JsonStringEnumConverter<GameFileState>(JsonNamingPolicy.CamelCase)
        }
    });

    /// <summary>The process exit code: 0 when ready, 1 when not.</summary>
    [JsonIgnore]
    public int ExitCode => Ready ? 0 : 1;

    /// <summary>The result as one JSON object (camelCase names, enum values as camelCase text).</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Context.GameCheckResult);
}
