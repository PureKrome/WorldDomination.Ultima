using WorldDomination.Ultima.Two.Domain.Commands;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>What a movement command printed, how it ended and what it did. A monster turn (<see cref="DungeonTurn.Run"/>) follows unless the player died.</summary>
/// <param name="Text">What the handler printed; <c>\n</c> is a new line.</param>
/// <param name="End">How the handler left.</param>
/// <param name="Outcome">What happened.</param>
public sealed record DungeonMoveResult(string Text, CommandEnd End, DungeonMoveOutcome Outcome) : CommandResult(Text, End);
