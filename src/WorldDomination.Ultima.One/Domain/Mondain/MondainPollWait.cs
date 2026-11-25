namespace WorldDomination.Ultima.One.Domain.Mondain;

/// <summary>
/// The wait one main-loop poll (<c>1b46</c>) spends before it returns: BIOS timer ticks through <c>3b67</c>, then,
/// while the gem is lit, vertical retraces through <c>3cf1</c>.
/// </summary>
/// <param name="BiosTicks">The BIOS timer ticks (18.2 a second) waited.</param>
/// <param name="Retraces">The vertical retraces (port 3DAh) waited.</param>
public readonly record struct MondainPollWait(int BiosTicks, int Retraces)
{
    /// <summary>Gets the wait of an empty poll with the gem dark: three ticks (<c>1b64</c>, <c>1b73</c>, <c>1b83</c>).</summary>
    public static MondainPollWait Dark { get; } = new(3, 0);

    /// <summary>
    /// Gets the wait of an empty poll with the gem lit: two ticks (<c>1b64</c>, <c>1b73</c>), then four retraces
    /// (<c>1b8e</c>) in place of the third tick.
    /// </summary>
    public static MondainPollWait Lit { get; } = new(2, 4);
}
