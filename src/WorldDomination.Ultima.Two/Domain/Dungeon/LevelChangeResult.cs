using WorldDomination.Ultima.Two.Domain.Commands;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>The outcome of <c>D</c> or <c>K</c>. The turn that follows is <see cref="DungeonTurn"/> while still inside, and the world's after leaving.</summary>
/// <param name="Text">What the handler printed.</param>
/// <param name="End">How the handler left.</param>
/// <param name="Outcome">What happened.</param>
/// <param name="Fault">The file fault, when <paramref name="Outcome"/> is <see cref="LevelChangeOutcome.Faulted"/>.</param>
public sealed record LevelChangeResult(string Text, CommandEnd End, LevelChangeOutcome Outcome, OverworldFault? Fault = null) : CommandResult(Text, End);
