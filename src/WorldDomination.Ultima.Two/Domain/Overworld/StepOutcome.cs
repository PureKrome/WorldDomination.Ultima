namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>What one step command did (<c>094f-09f1</c> with <c>check_map_exit</c>, <c>2423</c>).</summary>
public enum StepOutcome
{
    /// <summary>The step was taken and the step toggle flipped (<c>09e9</c>).</summary>
    Moved,

    /// <summary>The step was refused and the position put back (<c>096c</c>, <c>0993</c>, <c>09b9</c>, <c>09df</c> then the blocked text).</summary>
    Blocked,

    /// <summary>The player walked off the edge of a village, town, castle, tower or dungeon and is back on the world map at the saved position (<c>243e-2488</c>).</summary>
    LeftSubMap,

    /// <summary>The player stepped onto the era gate and now stands in another era (<c>2677-26f6</c>).</summary>
    SteppedThroughEraGate,

    /// <summary>Hit points or food ran out: the record's hit points, food, experience and gold are cleared and the game stops (<c>player_dies</c>, <c>0c62</c>).</summary>
    Died,

    /// <summary>A file could not be read or written, or the record points past a table; see <see cref="StepResult.Fault"/>.</summary>
    Faulted
}
