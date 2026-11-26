using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The side panel (auto-decisions, "Side panel beside the game frame"): the dungeon map and the quest log, shown live beside the frame
/// while the game runs, not only on the overlay pages. The <c>dungeonMap</c> and <c>questLog</c> options decide whether each part exists;
/// F11 and F12 hide or show it for this run. The map is shown only while the player is in a dungeon, the quest log whenever OUT runs.
/// The <c>turnCount</c> and <c>coordinates</c> options add the turn counter (whenever OUT runs) and the overworld x/y (on the overworld only)
/// at its foot. Like the overlay pages it only reads the running session. F11 and F12 are keys DOS never reads (every program maps them to a scan code
/// it ignores), so taking them changes nothing the original does.
/// </summary>
/// <param name="overlay">The overlay, which holds the two options and the scene.</param>
public sealed class SidePanel(GameOverlay overlay)
{
    /// <summary>The key that hides or shows the map.</summary>
    public const HostKey MapKey = HostKey.F11;

    /// <summary>The key that hides or shows the quest log.</summary>
    public const HostKey QuestKey = HostKey.F12;

    private readonly GameOverlay _overlay = overlay ?? throw new ArgumentNullException(nameof(overlay));

    /// <summary>Gets a value indicating whether the player hid the map with <see cref="MapKey"/>.</summary>
    public bool MapHidden { get; private set; }

    /// <summary>Gets a value indicating whether the player hid the quest log with <see cref="QuestKey"/>.</summary>
    public bool QuestsHidden { get; private set; }

    /// <summary>Gets the running OUT session, or null.</summary>
    public OutSession? Out => _overlay.Scene?.Out;

    /// <summary>Gets a value indicating whether the map can be shown (the <c>dungeonMap</c> option is on), so <see cref="MapKey"/> works.</summary>
    public bool HasMap => _overlay.DungeonMapEnabled;

    /// <summary>Gets a value indicating whether the quest log can be shown (the <c>questLog</c> option is on), so <see cref="QuestKey"/> works.</summary>
    public bool HasQuests => _overlay.QuestLogEnabled;

    /// <summary>Gets a value indicating whether the map shows what the game hides (the <c>mapReveals</c> option is on).</summary>
    public bool Reveals => _overlay.MapRevealsEnabled;

    /// <summary>Gets a value indicating whether the map is drawn: its option is on, it is not hidden, and the player is in a dungeon.</summary>
    public bool ShowsMap => _overlay.DungeonMapEnabled && !MapHidden && Out is { Zone: OutZone.Dungeon }
        && _overlay.Scene is { ShowsSpaceView: false };

    /// <summary>Gets a value indicating whether the quest log is drawn: its option is on, it is not hidden, and OUT runs.</summary>
    public bool ShowsQuests => _overlay.QuestLogEnabled && !QuestsHidden && Out is not null;

    /// <summary>Gets a value indicating whether the turn counter line is drawn: the <c>turnCount</c> option is on and OUT runs.</summary>
    public bool ShowsTurns => _overlay.TurnCountEnabled && Out is not null;

    /// <summary>Gets a value indicating whether the overworld x/y line is drawn: the <c>coordinates</c> option is on and the player is on the overworld.</summary>
    public bool ShowsCoordinates => _overlay.CoordinatesEnabled && Out is { Zone: OutZone.Overworld } && _overlay.Scene is { ShowsSpaceView: false };

    /// <summary>Gets a value indicating whether the panel takes room beside the frame.</summary>
    public bool IsVisible => ShowsMap || ShowsQuests || ShowsTurns || ShowsCoordinates;

    /// <summary>
    /// Hides or shows the part a key names. Only a bare <see cref="MapKey"/> or <see cref="QuestKey"/> counts, only while OUT runs, and only when
    /// that part's option is on; any other key is left alone so it reaches the programs as before.
    /// </summary>
    /// <param name="key">The key pressed.</param>
    /// <returns>True when the key toggled a part.</returns>
    public bool PressKey(HostKeyEvent key)
    {
        if (Out is null || key.Modifiers != HostModifiers.None)
        {
            return false;
        }

        if (key.Key == MapKey && _overlay.DungeonMapEnabled)
        {
            MapHidden = !MapHidden;
            return true;
        }

        if (key.Key == QuestKey && _overlay.QuestLogEnabled)
        {
            QuestsHidden = !QuestsHidden;
            return true;
        }

        return false;
    }
}
