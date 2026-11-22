namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

/// <summary>Typed outcomes of dungeon navigation commands, including blocked attempts.</summary>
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
    Passed
}
