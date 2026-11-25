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
