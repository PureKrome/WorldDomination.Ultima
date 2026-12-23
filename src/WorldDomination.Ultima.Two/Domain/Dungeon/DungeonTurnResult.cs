namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>What the light did at the end of a turn (<c>1292-12cd</c>).</summary>
public enum DungeonLight
{
    /// <summary>The torch is burning.</summary>
    Lit,

    /// <summary>The torch went out this turn (<c>TORCH BURNED OUT!</c>, with a beep); the old picture stays on screen.</summary>
    BurnedOut,

    /// <summary>There was no light: the screen is cleared and <c>IT'S DARK!</c> is printed.</summary>
    Dark
}

/// <summary>The outcome of the monster part of a tower or dungeon turn (<c>115e-12d5</c>).</summary>
/// <param name="Light">What the light did.</param>
/// <param name="Died">True when a monster or starvation killed the player; the record is already cleared and the rest of the turn did not run.</param>
/// <param name="Events">What happened, in order.</param>
public sealed record DungeonTurnResult(DungeonLight Light, bool Died, IReadOnlyList<DungeonEvent> Events);
