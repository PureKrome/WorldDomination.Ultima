namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>What a <see cref="SpaceFlight"/> waits for.</summary>
public enum SpacePrompt
{
    /// <summary>The flight is over; see <see cref="SpaceFlight.End"/>.</summary>
    None,

    /// <summary>A command key (<c>CMD:</c>, <c>6a86</c>); the stars keep moving while it waits.</summary>
    Command,

    /// <summary>A digit 0-9 for <c>XENO=</c> (<c>6f09</c>).</summary>
    Xeno,

    /// <summary>A digit 0-9 for <c>YAKO=</c> (<c>6f19</c>).</summary>
    Yako,

    /// <summary>A digit 0-9 for <c>ZABO=</c> (<c>6f29</c>).</summary>
    Zabo
}
