namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>The outcome of the monster part of a tower or dungeon turn (<c>115e-12d5</c>).</summary>
/// <param name="Light">What the light did.</param>
/// <param name="Died">True when a monster or starvation killed the player; the record is already cleared and the rest of the turn did not run.</param>
/// <param name="Events">What happened, in order.</param>
public sealed record DungeonTurnResult(DungeonLight Light, bool Died, IReadOnlyList<DungeonEvent> Events);
