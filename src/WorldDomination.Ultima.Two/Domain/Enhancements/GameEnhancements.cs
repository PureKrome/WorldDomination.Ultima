namespace WorldDomination.Ultima.Two.Domain.Enhancements;

/// <summary>
/// The port's optional extras: things the original does not do, as opposed to the fixes in <see cref="Bugs.OriginalBugs"/>. Every one defaults to false, the original behaviour, except SteadySound (U2-H8)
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

    /// <summary>
    /// When true, F2 shows the explored cells of the world map and F3 the cells seen on the current tower or dungeon level, Page Up and Page Down changing the level (U2-H3, #268); when false
    /// the keys do nothing, as in the original. What was seen is remembered either way.
    /// </summary>
    public bool ShowMaps { get; init; }

    /// <summary>
    /// When true, F4 opens the conversation log, the text of the people the player talked to, scrolled with the up and down arrows (U2-H4, #269); when false the key does nothing, as in
    /// the original. What was said is remembered either way.
    /// </summary>
    public bool ConversationLog { get; init; }

    /// <summary>
    /// When true, row 24 (under the flight panel) shows the game speed as <c>SPEED n</c> while the rocket flies, following Ctrl+Left and Ctrl+Right (U2-H7, #300); when false the row stays
    /// empty as in the original. It only reads the speed word and changes no pace.
    /// </summary>
    public bool ShowSpeed { get; init; }

    /// <summary>
    /// When true (the default, a deliberate deviation, U2-H8, #301), every speaker tone is timed as at the fastest game speed (the delay word <c>[58c]</c> read as 0) and so are the silent waits of the
    /// walking sound, so sounds never grow longer or queue up at a slow speed; the game pace is unchanged. When false the lengths follow the speed as in the original.
    /// </summary>
    public bool SteadySound { get; init; } = true;
}
