namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

/// <summary>Supported dungeon navigation commands.</summary>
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
    Pass
}
