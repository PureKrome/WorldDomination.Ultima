namespace WorldDomination.Ultima.Two.Domain.Space;

/// <summary>The flight's loops over the stars. The mode alone does not separate them: a warp passes through the same modes as the others.</summary>
public enum FlightLoop
{
    /// <summary>Modes 0 and 1 of the hyperwarp-in (<c>6e33</c>, <c>6e59</c>).</summary>
    Engage,

    /// <summary>Modes 2 to 0x7e of the hyperwarp-in (<c>6e73</c>).</summary>
    Accelerate,

    /// <summary>The two loops of a hyperwarp (<c>6f4e</c>, <c>6f6a</c>).</summary>
    Warp,

    /// <summary>An idle pass while a key is waited for (<c>6a86</c>, <c>6f7f</c>).</summary>
    Waiting
}
