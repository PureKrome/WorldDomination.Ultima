namespace WorldDomination.Ultima.Two.Domain.Enhancements;

/// <summary>
/// The port's optional extras: things the original does not do, as opposed to the fixes in <see cref="Bugs.OriginalBugs"/>. Every one defaults to false, the original behaviour
/// (U1-12 and U2-G4 in docs/decisions.md).
/// </summary>
public sealed record GameEnhancements
{
    /// <summary>No extras: the original game.</summary>
    public static GameEnhancements None { get; } = new();

    /// <summary>
    /// When true, the up and down arrows scroll the helm's map (<c>V</c>) to the 28 map rows that do not fit on the screen; when false, every key closes it, as in the original (<c>43cf-43d5</c>).
    /// </summary>
    public bool ScrollHelmMap { get; init; }

    /// <summary>
    /// When true, row 24 (under the status panel) shows the time period: its symbol and name once a sign has told it, a <c>?</c> before (U2-H2, #267); when false, the row stays
    /// empty as in the original. Which periods are known is remembered either way.
    /// </summary>
    public bool ShowTimePeriod { get; init; }
}
