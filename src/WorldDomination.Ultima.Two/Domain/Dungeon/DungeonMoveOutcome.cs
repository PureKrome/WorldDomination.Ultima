namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>What a tower or dungeon movement command did.</summary>
public enum DungeonMoveOutcome
{
    /// <summary>The player moved one cell, forward or back.</summary>
    Moved,

    /// <summary>The player turned left or right.</summary>
    Turned,

    /// <summary>The step was refused (<c>-BLOCKED!</c>).</summary>
    Blocked,

    /// <summary><c>PASS</c>: nothing changed.</summary>
    Passed,

    /// <summary>The player moved onto a trap and used one tool to escape; the light went out.</summary>
    TrapEscaped,

    /// <summary>The player moved onto a trap with no tools and died. No monster turn follows.</summary>
    Died,

    /// <summary>The player could not act (<c>[26d]</c>); no key is read and the turn runs.</summary>
    Asleep
}
