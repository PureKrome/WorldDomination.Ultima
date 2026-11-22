namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

/// <summary>Supported commands underground.</summary>
public enum DungeonCommand
{
    /// <summary>Up arrow.</summary>
    Forward,
    /// <summary>Left arrow.</summary>
    TurnLeft,
    /// <summary>Right arrow.</summary>
    TurnRight,
    /// <summary>Down arrow.</summary>
    TurnAround,
    /// <summary>I)nform and search ahead.</summary>
    Search,
    /// <summary>K)limb the ladder in the current cell.</summary>
    Climb,
    /// <summary>Space: take a turn without moving.</summary>
    Pass,
    /// <summary>A)ttack in the direction faced.</summary>
    Attack,
    /// <summary>O)pen a coffin at the current cell.</summary>
    Open,
    /// <summary>U)nlock a chest at the current cell.</summary>
    Unlock,
    /// <summary>C)ast the readied spell.</summary>
    Cast
}
