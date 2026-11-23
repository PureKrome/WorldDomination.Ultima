namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

/// <summary>Typed outcomes of dungeon commands, including blocked attempts.</summary>
public enum DungeonCommandResult
{
    /// <summary>There is no current dungeon.</summary>
    NotInDungeon,
    /// <summary>Advanced one cell.</summary>
    Moved,
    /// <summary>The next cell blocked movement.</summary>
    Blocked,
    /// <summary>Changed facing in place.</summary>
    Turned,
    /// <summary>Revealed a secret door.</summary>
    FoundDoor,
    /// <summary>No secret door was revealed.</summary>
    FoundNothing,
    /// <summary>No ladder in the current cell.</summary>
    NoLadder,
    /// <summary>Turn north or south before climbing.</summary>
    FaceLadder,
    /// <summary>Climbed up and regenerated the destination floor.</summary>
    Ascended,
    /// <summary>Climbed down and regenerated the destination floor.</summary>
    Descended,
    /// <summary>Climbed out to the overworld.</summary>
    Exited,
    /// <summary>Passed in place.</summary>
    Passed,
    /// <summary>The readied weapon cannot attack.</summary>
    CannotAttack,
    /// <summary>No monster was in reach.</summary>
    NoTarget,
    /// <summary>The attack missed.</summary>
    Missed,
    /// <summary>The attack wounded the target.</summary>
    Hit,
    /// <summary>The attack killed the target.</summary>
    Killed,
    /// <summary>No matching container opened.</summary>
    NothingToOpen,
    /// <summary>A creature emerged from the coffin.</summary>
    Ambushed,
    /// <summary>The coffin ambush roll succeeded but 58f8 found no free cell ahead, so nothing appeared and the coffin stayed shut.</summary>
    AmbushBlocked,
    /// <summary>The chest trap went off.</summary>
    Trapped,
    /// <summary>The container was emptied.</summary>
    Looted,
    /// <summary>The readied spell is out of charges.</summary>
    NoSpell,
    /// <summary>The spell's preconditions were not met.</summary>
    SpellFailed,
    /// <summary>The spell has no effect underground.</summary>
    NoSpellEffect,
    /// <summary>A ladder was created.</summary>
    LadderCreated,
    /// <summary>Blink moved the player.</summary>
    Teleported,
    /// <summary>A force field was created.</summary>
    FieldCreated,
    /// <summary>A force field was removed.</summary>
    FieldDestroyed,
    /// <summary>The DOS damage roll would not terminate on these bounds.</summary>
    StalledRoll
}
