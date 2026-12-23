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
