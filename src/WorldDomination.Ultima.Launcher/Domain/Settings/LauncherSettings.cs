using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.Launcher.Domain.Settings;

/// <summary>
/// The launcher's own <c>settings.json</c> (<c>&lt;root&gt;/world-domination.ultima/settings.json</c>), keyed by game id. The game never reads it.
/// Property names are not case-sensitive, but game ids (the keys under games) are and are lowercase; comments and trailing commas are accepted; keys this version does not know are kept when the file is saved.
/// </summary>
public sealed record LauncherSettings
{
    /// <summary>Per-game settings by game id (for example <c>ultima1</c>).</summary>
    [JsonPropertyName("games")]
    public Dictionary<string, LauncherGameSettings>? Games { get; init; }

    /// <summary>Keys this version does not know, kept so saving does not drop them.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }

    /// <summary>The stored port program path for a game, or null when none is stored.</summary>
    public string? ExecutablePathOf(string gameId) =>
        Games is not null && Games.TryGetValue(gameId, out var game) && !string.IsNullOrWhiteSpace(game?.ExecutablePath) ? game.ExecutablePath : null;

    /// <summary>A copy with the game's port program path set (null or blank removes it). Other games and unknown keys are kept.</summary>
    public LauncherSettings WithExecutablePath(string gameId, string? path)
    {
        var games = Games is null ? [] : new Dictionary<string, LauncherGameSettings>(Games);
        var current = games.TryGetValue(gameId, out var existing) && existing is not null ? existing : new LauncherGameSettings();
        games[gameId] = current with { ExecutablePath = string.IsNullOrWhiteSpace(path) ? null : path };
        return this with { Games = games };
    }

    /// <summary>True when the player turned on "Skip this menu" for the game (U1-10); false when unset.</summary>
    public bool SkipOptionsMenuOf(string gameId) =>
        Games is not null && Games.TryGetValue(gameId, out var game) && game?.SkipOptionsMenu == true;

    /// <summary>A copy with the game's "Skip this menu" set; off removes the key, so unset and off are the same. Other games and unknown keys are kept.</summary>
    public LauncherSettings WithSkipOptionsMenu(string gameId, bool skip)
    {
        var games = Games is null ? [] : new Dictionary<string, LauncherGameSettings>(Games);
        var current = games.TryGetValue(gameId, out var existing) && existing is not null ? existing : new LauncherGameSettings();
        games[gameId] = current with { SkipOptionsMenu = skip ? true : null };
        return this with { Games = games };
    }

    /// <summary>Parses the file text; null when the text is not a JSON object of the expected shape.</summary>
    public static LauncherSettings? TryParse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, LauncherSettingsJsonContext.Default.LauncherSettings);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The file text (indented JSON, camelCase names).</summary>
    public string ToJson() => JsonSerializer.Serialize(this, LauncherSettingsJsonContext.Default.LauncherSettings);
}

/// <summary>The launcher's settings for one game.</summary>
public sealed record LauncherGameSettings
{
    /// <summary>The port program the player chose (a full path), or null for the default beside the launcher.</summary>
    [JsonPropertyName("executablePath")]
    public string? ExecutablePath { get; init; }

    /// <summary>True to start the game without showing its options menu; null (the default) shows it. The Options action always opens it.</summary>
    [JsonPropertyName("skipOptionsMenu")]
    public bool? SkipOptionsMenu { get; init; }

    /// <summary>Keys this version does not know, kept so saving does not drop them.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Unknown { get; init; }
}

/// <summary>Source-generated JSON metadata for <see cref="LauncherSettings"/>, so reading and writing stay trim-safe.</summary>
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true,
    WriteIndented = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(LauncherSettings))]
[ExcludeFromCodeCoverage(Justification = "Source-generated serializer metadata.")]
public sealed partial class LauncherSettingsJsonContext : JsonSerializerContext;
