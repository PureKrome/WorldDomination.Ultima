using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>
/// The player's settings for this game, read from <c>settings.json</c>. A missing value means the default, so later options can be added without
/// breaking old files (U1-14). Property names are not case-sensitive; comments and trailing commas are accepted so a hand-edited file is forgiving.
/// The launcher links this file and <see cref="GameSettingsJsonContext"/> instead of re-declaring the schema.
/// </summary>
public sealed record GameSettings
{
    /// <summary>The Ultima I game folder, or null for the default.</summary>
    [JsonPropertyName("gameDirectory")]
    public string? GameDirectory { get; init; }

    /// <summary>The video adapter (<c>cga</c>, <c>ega</c> or <c>tandy</c>), or null for the default.</summary>
    [JsonPropertyName("video")]
    public string? Video { get; init; }

    /// <summary>The window size (<c>2x</c>, <c>3x</c> or <c>4x</c> times 320 x 240), or null for the default.</summary>
    [JsonPropertyName("windowSize")]
    public string? WindowSize { get; init; }

    /// <summary>Whether the game starts full screen, or null for the default (off).</summary>
    [JsonPropertyName("fullscreen")]
    public bool? Fullscreen { get; init; }

    /// <summary>The scaling mode (<c>fit</c> or <c>integer</c>), or null for the default.</summary>
    [JsonPropertyName("scaling")]
    public string? Scaling { get; init; }

    /// <summary>The pixel shape (<c>4:3</c> or <c>square</c>), or null for the default.</summary>
    [JsonPropertyName("aspect")]
    public string? Aspect { get; init; }

    /// <summary>The volume from 0 to 100, or null for the default (100).</summary>
    [JsonPropertyName("volume")]
    public int? Volume { get; init; }

    /// <summary>Whether sound is muted, or null for the default (off).</summary>
    [JsonPropertyName("mute")]
    public bool? Mute { get; init; }

    /// <summary>Whether the side panel shows the dungeon map while in a dungeon, or null for the default (off). The map is recorded either way.</summary>
    [JsonPropertyName("dungeonMap")]
    public bool? DungeonMap { get; init; }

    /// <summary>Whether the dungeon map also shows what the game hides (unfound secret doors, monsters on explored cells), or null for the default (off).</summary>
    [JsonPropertyName("mapReveals")]
    public bool? MapReveals { get; init; }

    /// <summary>Whether turning in a dungeon leaves the monsters waiting (an opt-in gameplay change), or null for the default (off: they act, as in DOS).</summary>
    [JsonPropertyName("freeTurning")]
    public bool? FreeTurning { get; init; }

    /// <summary>Whether a dungeon level keeps destroyed force fields and found secret doors between levels during a visit (an opt-in gameplay change), or null for the default (off: every level change generates the level again, as in DOS).</summary>
    [JsonPropertyName("keepLevelChanges")]
    public bool? KeepLevelChanges { get; init; }

    /// <summary>Whether the side panel shows the quest log, or null for the default (off).</summary>
    [JsonPropertyName("questLog")]
    public bool? QuestLog { get; init; }

    /// <summary>Whether the side panel shows the turn counter while OUT runs, or null for the default (off).</summary>
    [JsonPropertyName("turnCount")]
    public bool? TurnCount { get; init; }

    /// <summary>Whether the side panel shows the overworld x/y while on the overworld, or null for the default (off).</summary>
    [JsonPropertyName("coordinates")]
    public bool? Coordinates { get; init; }

    /// <summary>Whether the character creation info page is available in the overlay while GEN creates a character, or null for the default (off).</summary>
    [JsonPropertyName("creationInfo")]
    public bool? CreationInfo { get; init; }

    /// <summary>Parses the file text; null when the text is not a JSON object of the expected shape.</summary>
    public static GameSettings? TryParse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, GameSettingsJsonContext.Default.GameSettings);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The file text for these settings (indented JSON, camelCase names).</summary>
    public string ToJson() => JsonSerializer.Serialize(this, GameSettingsJsonContext.Default.GameSettings);
}
