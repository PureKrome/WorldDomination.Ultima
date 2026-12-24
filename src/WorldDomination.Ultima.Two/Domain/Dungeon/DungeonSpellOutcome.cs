namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>What C)ast did in a tower or dungeon.</summary>
public enum DungeonSpellOutcome
{
    /// <summary>Neither a wand nor a staff is owned; no charge used.</summary>
    NeedWandOrStaff,

    /// <summary>No spell is readied; the command ends at once.</summary>
    NothingReady,

    /// <summary>The readied spell has no charges left.</summary>
    NoCharge,

    /// <summary>A charge was used and the spell did nothing (<c>3232</c>, <c>-FAILED!</c>).</summary>
    Failed,

    /// <summary>Spell 1: the light is on for 150 turns.</summary>
    Lit,

    /// <summary>Spell 2 or 3: the level changed; the host prints <c>TO LEVEL</c> and the new level (<c>382a</c>).</summary>
    LevelChanged,

    /// <summary>The player is back on the world map (spell 5, or a ladder spell before level 0).</summary>
    Left,

    /// <summary>Spell 4: the wall or door ahead is gone.</summary>
    WallRemoved,

    /// <summary>Spell 8: the player is on another cell of the level.</summary>
    Teleported,

    /// <summary>Spell 7: the monster ahead was hit and lives; the original prints nothing.</summary>
    MonsterHit,

    /// <summary>Spell 6, 7 or 9 killed the monster ahead; see <see cref="DungeonSpellResult.Killed"/>.</summary>
    MonsterKilled,

    /// <summary>Leaving failed: the world map could not be read or <c>PLAYER</c> could not be written. The charge is used and the player stays inside.</summary>
    Faulted
}
