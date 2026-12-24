using WorldDomination.Ultima.Two.Domain.Combat;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>The outcome of C)ast in a tower or dungeon. The turn that follows is <see cref="DungeonTurn"/> while still inside, and the world's after leaving.</summary>
/// <param name="Outcome">What happened.</param>
/// <param name="Killed">The kill and its reward, when <paramref name="Outcome"/> is <see cref="DungeonSpellOutcome.MonsterKilled"/>.</param>
/// <param name="Fault">The file fault, when <paramref name="Outcome"/> is <see cref="DungeonSpellOutcome.Faulted"/>.</param>
public sealed record DungeonSpellResult(DungeonSpellOutcome Outcome, CombatEvent? Killed = null, OverworldFault? Fault = null);
