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

    /// <summary>The fix switch for bugs row 22 (the tower and dungeon hit damage); off when absent.</summary>
    [JsonPropertyName("fixDungeonDamageSum")]
    public bool? FixDungeonDamageSum { get; init; }

    /// <summary>The fix switch for bugs row 23 (a monster appearing on the player's cell); off when absent.</summary>
    [JsonPropertyName("fixDungeonSpawnOnPlayer")]
    public bool? FixDungeonSpawnOnPlayer { get; init; }

    /// <summary>The fix switch for bugs row 24 (the countdowns frozen in a tower or dungeon); off when absent.</summary>
    [JsonPropertyName("fixDungeonFrozenTimers")]
    public bool? FixDungeonFrozenTimers { get; init; }

    /// <summary>The fix switch for bugs row 25 (the cell the ladder spells test); off when absent.</summary>
    [JsonPropertyName("fixDungeonLadderSpell")]
    public bool? FixDungeonLadderSpell { get; init; }

    /// <summary>The fix switch for bugs row 26 (the level O)ffer does not compare in a tower or dungeon); off when absent.</summary>
    [JsonPropertyName("fixDungeonOfferLevel")]
    public bool? FixDungeonOfferLevel { get; init; }

    /// <summary>The fix switch for bugs row 27 (A)ttack never finds the monster in slot 0); off when absent.</summary>
    [JsonPropertyName("fixAttackSlotZero")]
    public bool? FixAttackSlotZero { get; init; }

    /// <summary>The optional extra that lets the up and down arrows scroll the helm's map; off when absent.</summary>
    [JsonPropertyName("scrollHelmMap")]
    public bool? ScrollHelmMap { get; init; }

    /// <summary>The optional extra that shows the time period on row 24; off when absent.</summary>
    [JsonPropertyName("showTimePeriod")]
    public bool? ShowTimePeriod { get; init; }

    /// <summary>The optional extra that opens the explored-map overlays on F2 and F3; off when absent.</summary>
    [JsonPropertyName("showMaps")]
    public bool? ShowMaps { get; init; }

    /// <summary>The optional extra that opens the conversation log on F4; off when absent.</summary>
    [JsonPropertyName("conversationLog")]
    public bool? ConversationLog { get; init; }

    /// <summary>The optional extra that shows the game speed on the rocket flight screen; off when absent.</summary>
    [JsonPropertyName("showSpeed")]
    public bool? ShowSpeed { get; init; }

    /// <summary>The extra that times every sound as at the fastest speed; on when absent, off only when the file says false.</summary>
    [JsonPropertyName("steadySound")]
    public bool? SteadySound { get; init; }

    /// <summary>The window size: <c>2x</c>, <c>3x</c> or <c>4x</c> times 320 x 240 (U2-H6); absent or unknown means <c>3x</c>.</summary>
    [JsonPropertyName("windowSize")]
    public string? WindowSize { get; init; }

    /// <summary>Whether the game fills the screen; off when absent.</summary>
    [JsonPropertyName("fullscreen")]
    public bool? Fullscreen { get; init; }

    /// <summary>The scaling: <c>fit</c> or <c>integer</c>; absent or unknown means <c>fit</c>.</summary>
    [JsonPropertyName("scaling")]
    public string? Scaling { get; init; }

    /// <summary>The pixel shape: <c>4:3</c> or <c>square</c>; absent or unknown means <c>4:3</c>.</summary>
    [JsonPropertyName("aspect")]
    public string? Aspect { get; init; }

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
