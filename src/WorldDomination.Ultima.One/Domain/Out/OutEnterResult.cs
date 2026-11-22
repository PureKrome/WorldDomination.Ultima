namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>The result of E)nter in OUT.</summary>
public abstract record OutEnterResult
{
    private OutEnterResult() { }

    /// <summary>Entered the named interior.</summary>
    public sealed record Entered(OutZone Zone, string Name) : OutEnterResult;

    /// <summary>Visited a landmark without changing zones.</summary>
    public sealed record Landmark(string Name) : OutEnterResult;

    /// <summary>No location was found, or the player was already inside.</summary>
    public sealed record NothingToEnter : OutEnterResult;

    /// <summary>The location is outside the implemented slice.</summary>
    public sealed record OtherLocation : OutEnterResult;

    /// <summary>A read-only asset needed for entry was missing or invalid.</summary>
    public sealed record Unavailable(string Problem) : OutEnterResult;
}
