namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>What happened in a tower or dungeon monster turn, in order.</summary>
public enum DungeonEventKind
{
    /// <summary>A monster appeared (<c>1486-1529</c>); <see cref="DungeonEvent.Value"/> is its number, 1 to 7.</summary>
    Spawned,

    /// <summary>A monster swung at the player, hit or miss; the original sounds <c>5eac</c>.</summary>
    Attacked,

    /// <summary>The swing hit (<c>1367-13a4</c>); <see cref="DungeonEvent.Value"/> is the damage taken from the hit points in BCD, the hundreds in the high byte.</summary>
    Hit,

    /// <summary>Monster 2 put the torch out (<c>13ab-13d4</c>).</summary>
    TorchBlownOut,

    /// <summary>Monster 5 took 100 food (<c>13da-1408</c>).</summary>
    FoodStolen,

    /// <summary>Monster 7 put the player to sleep (<c>1410-1436</c>); <see cref="DungeonEvent.Value"/> is the number of turns, 0 to 7.</summary>
    StrongMagic
}
