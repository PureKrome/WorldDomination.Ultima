using System.Text.Json;
using System.Text.Json.Serialization;

namespace WorldDomination.Ultima.Two.Domain.Launcher;

/// <summary>
/// The player's settings for this game, read from <c>settings.json</c>. A missing value means the default, so later options can be added without
/// breaking old files. Property names are not case-sensitive; comments and trailing commas are accepted so a hand-edited file is forgiving.
/// </summary>
public sealed record GameSettings
{
    /// <summary>The Ultima II game folder, or null for the default.</summary>
    [JsonPropertyName("gameDirectory")]
    public string? GameDirectory { get; init; }

    /// <summary>The video adapter (only <c>cga</c> is supported), or null for the default.</summary>
    [JsonPropertyName("video")]
    public string? Video { get; init; }

    /// <summary>Fix switch for bugs row 8 (a wrong key at the TYPE step shifts the race byte); absent or false keeps the original behaviour.</summary>
    [JsonPropertyName("fixRaceShift")]
    public bool? FixRaceShift { get; init; }

    /// <summary>Fix switch for bugs row 9 (Backspace in the name keeps its first letter); absent or false keeps the original behaviour.</summary>
    [JsonPropertyName("fixNameFirstByte")]
    public bool? FixNameFirstByte { get; init; }

    /// <summary>Fix switch for bugs row 16 (a full shop counter wraps); absent or false keeps the original behaviour.</summary>
    [JsonPropertyName("fixShopCounterWrap")]
    public bool? FixShopCounterWrap { get; init; }

    /// <summary>Fix switch for bugs row 17 (a female cleric is greeted as BROTHER); absent or false keeps the original behaviour.</summary>
    [JsonPropertyName("fixClericSisterTitle")]
    public bool? FixClericSisterTitle { get; init; }

    /// <summary>Fix switch for bugs row 15 (the pub purchase gossip roll).</summary>
    [JsonPropertyName("fixPubBuyGossipRoll")]
    public bool? FixPubBuyGossipRoll { get; init; }

    /// <summary>Fix switch for bugs row 19 (<c>U</c>nlock ignores north and south); absent or false keeps the original behaviour.</summary>
    [JsonPropertyName("fixUnlockNorthSouth")]
    public bool? FixUnlockNorthSouth { get; init; }

    /// <summary>Fix switch for bugs row 20 (a found, stolen or given weapon, armour or food count wraps at 99); absent or false keeps the original behaviour.</summary>
    [JsonPropertyName("fixFoundCounterWrap")]
    public bool? FixFoundCounterWrap { get; init; }

    /// <summary>Fix switch for bugs row 21 (the offer attribute gift wraps and adds stray carries); absent or false keeps the original behaviour.</summary>
    [JsonPropertyName("fixOfferAttributeGift")]
    public bool? FixOfferAttributeGift { get; init; }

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
