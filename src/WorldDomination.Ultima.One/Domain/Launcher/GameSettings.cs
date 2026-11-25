using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.One.Domain.Launcher;

/// <summary>
/// The player's settings for this game, read from <c>settings.json</c>. A missing value means the default, so later options can be added without
/// breaking old files (U1-14). Property names are not case-sensitive; comments and trailing commas are accepted so a hand-edited file is forgiving.
/// </summary>
public sealed record GameSettings
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    /// <summary>The Ultima I game folder, or null for the default.</summary>
    [JsonPropertyName("gameDirectory")]
    public string? GameDirectory { get; init; }

    /// <summary>Parses the file text; null when the text is not a JSON object of the expected shape.</summary>
    public static GameSettings? TryParse(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<GameSettings>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
