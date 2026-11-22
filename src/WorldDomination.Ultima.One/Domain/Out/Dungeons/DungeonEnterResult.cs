namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

/// <summary>Outcome of E)nter in the dungeon navigation slice.</summary>
public abstract record DungeonEnterResult
{
    private DungeonEnterResult() { }

    /// <summary>Entered the dungeon named by the location table.</summary>
    public sealed record Entered(string Name) : DungeonEnterResult;

    /// <summary>No location was found, or the player was already inside.</summary>
    public sealed record NothingToEnter : DungeonEnterResult;

    /// <summary>The coordinate is a known location outside this slice.</summary>
    public sealed record OtherLocation : DungeonEnterResult;

    /// <summary>The read-only OUT dungeon tables could not be loaded.</summary>
    public sealed record Unavailable(string Problem) : DungeonEnterResult;
}
