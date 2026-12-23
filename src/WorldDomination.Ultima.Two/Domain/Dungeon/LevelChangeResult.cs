using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;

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

    /// <summary>The level would pass 15. The original reads past the map; the port refuses (D31).</summary>
    Refused,

    /// <summary>The world map could not be read or <c>PLAYER</c> could not be written; nothing changed.</summary>
    Faulted
}

/// <summary>The outcome of <c>D</c> or <c>K</c>. The turn that follows is <see cref="DungeonTurn"/> while still inside, and the world's after leaving.</summary>
/// <param name="Text">What the handler printed.</param>
/// <param name="End">How the handler left.</param>
/// <param name="Outcome">What happened.</param>
/// <param name="Fault">The file fault, when <paramref name="Outcome"/> is <see cref="LevelChangeOutcome.Faulted"/>.</param>
public sealed record LevelChangeResult(string Text, CommandEnd End, LevelChangeOutcome Outcome, OverworldFault? Fault = null) : CommandResult(Text, End);
