namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>What <c>D</c>escend or <c>K</c>limb did.</summary>
public enum LevelChangeOutcome
{
    /// <summary>Not in a tower or dungeon, or no ladder of that direction in the player's cell (<c>-WHAT?</c>).</summary>
    NoLadder,

    /// <summary>The level changed by one.</summary>
    Changed,

    /// <summary>The player left through the first level and is back on the world map.</summary>
    Left,

    /// <summary>The level would pass 15. The original reads past the map; the port refuses (D33).</summary>
    Refused,

    /// <summary>The world map could not be read or <c>PLAYER</c> could not be written; nothing changed.</summary>
    Faulted
}
