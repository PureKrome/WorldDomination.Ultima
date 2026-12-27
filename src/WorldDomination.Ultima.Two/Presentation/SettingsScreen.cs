using WorldDomination.Ultima.Shared.Presentation;
using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Enhancements;
using WorldDomination.Ultima.Two.Domain.Launcher;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The port's settings screen (host-only, no DOS counterpart): one switch per original bug that is ported faithfully (U2-01), then one per optional extra (U2-G4). A switch that is off keeps the original's behaviour; on, it fixes
/// the bug or adds the extra. Bugs that crash or hang the original are always fixed and have no switch, so they are not here. Drawn as 40 x 25 text so it looks like the rest of the game.
/// </summary>
public sealed class SettingsScreen
{
    /// <summary>One row per bug switch; <see cref="OriginalBugs"/> has exactly these properties (a test keeps the two in step).</summary>
    public static IReadOnlyList<BugSwitch> Switches { get; } =
    [
        new("FIX RACE SHIFT", "WRONG TYPE KEY SHIFTS THE RACE", bugs => bugs.FixRaceShift, (bugs, on) => bugs with { FixRaceShift = on }),
        new("FIX NAME FIRST LETTER", "BACKSPACE KEEPS THE FIRST LETTER", bugs => bugs.FixNameFirstByte, (bugs, on) => bugs with { FixNameFirstByte = on }),
        new("FIX SHOP COUNTER WRAP", "A FULL COUNTER WRAPS 99 TO 00", bugs => bugs.FixShopCounterWrap, (bugs, on) => bugs with { FixShopCounterWrap = on }),
        new("FIX CLERIC SISTER TITLE", "A FEMALE CLERIC IS CALLED BROTHER", bugs => bugs.FixClericSisterTitle, (bugs, on) => bugs with { FixClericSisterTitle = on }),
        new("FIX PUB GOSSIP ROLL", "A PUB DRINK GIVES A RANDOM GOSSIP", bugs => bugs.FixPubBuyGossipRoll, (bugs, on) => bugs with { FixPubBuyGossipRoll = on }),
        new("FIX DUNGEON DAMAGE", "MONSTER HITS CAN SPOIL HIT POINTS", bugs => bugs.FixDungeonDamageSum, (bugs, on) => bugs with { FixDungeonDamageSum = on }),
        new("FIX DUNGEON SPAWN", "MONSTERS APPEAR ON THE PLAYER", bugs => bugs.FixDungeonSpawnOnPlayer, (bugs, on) => bugs with { FixDungeonSpawnOnPlayer = on }),
        new("FIX DUNGEON TIMERS", "BLOCK TIMERS PAUSE IN DUNGEONS", bugs => bugs.FixDungeonFrozenTimers, (bugs, on) => bugs with { FixDungeonFrozenTimers = on }),
        new("FIX LADDER SPELLS", "THEY TEST THE CELL BEHIND YOU", bugs => bugs.FixDungeonLadderSpell, (bugs, on) => bugs with { FixDungeonLadderSpell = on }),
        new("FIX DUNGEON OFFER", "MONSTERS ON OTHER LEVELS TAKE GOLD", bugs => bugs.FixDungeonOfferLevel, (bugs, on) => bugs with { FixDungeonOfferLevel = on }),
        new("FIX ATTACK SLOT 0", "THE SLOT 0 MONSTER CAN BE HIT", bugs => bugs.FixAttackSlotZero, (bugs, on) => bugs with { FixAttackSlotZero = on }),
    ];

    /// <summary>One row per optional extra; <see cref="GameEnhancements"/> has exactly these properties (a test keeps the two in step).</summary>
    public static IReadOnlyList<EnhancementSwitch> Extras { get; } =
    [
        new("EXTRA: SCROLL HELM MAP", "UP AND DOWN SCROLL THE V)IEW MAP", extras => extras.ScrollHelmMap, (extras, on) => extras with { ScrollHelmMap = on }),
        new("EXTRA: SHOW TIME PERIOD", "ROW 24 SHOWS THE TIME PERIOD", extras => extras.ShowTimePeriod, (extras, on) => extras with { ShowTimePeriod = on }),
        new("EXTRA: SHOW MAPS", "F2 WORLD MAP, F3 TOWER MAP", extras => extras.ShowMaps, (extras, on) => extras with { ShowMaps = on }),
        new("EXTRA: CONVERSATION LOG", "F4 LISTS WHAT PEOPLE SAID", extras => extras.ConversationLog, (extras, on) => extras with { ConversationLog = on }),
        new("EXTRA: SHOW SPEED", "ROW 24 SHOWS THE ROCKET SPEED", extras => extras.ShowSpeed, (extras, on) => extras with { ShowSpeed = on }),
        new("EXTRA: STEADY SOUND", "SOUNDS KEEP FASTEST-SPEED TIMING", extras => extras.SteadySound, (extras, on) => extras with { SteadySound = on }),
    ];

    /// <summary>One row per window or display choice (U2-H6): window size, full screen, scaling and pixel shape. They come after the extras and take effect at once.</summary>
    public static IReadOnlyList<DisplayRow> DisplayRows { get; } =
    [
        new(
            "WINDOW SIZE",
            "640 X 480, 960 X 720 OR 1280 X 960",
            display => display.WindowScale switch { 2 => "640 X 480", 4 => "1280 X 960", _ => "960 X 720" },
            display => display with { WindowScale = display.WindowScale >= DisplaySettings.MaximumScale ? DisplaySettings.MinimumScale : display.WindowScale + 1 }),
        new("FULL SCREEN", "FILLS THE SCREEN, WITHOUT A BORDER", display => display.Fullscreen ? "ON" : "OFF", display => display with { Fullscreen = !display.Fullscreen }),
        new("SCALING", "FIT WINDOW OR WHOLE-NUMBER STEPS", display => display.IntegerScaling ? "WHOLE STEPS" : "FIT WINDOW", display => display with { IntegerScaling = !display.IntegerScaling }),
        new("PIXEL SHAPE", "4:3 AS ON DOS, OR SQUARE PIXELS", display => display.SquarePixels ? "SQUARE" : "4:3 (DOS)", display => display with { SquarePixels = !display.SquarePixels }),
    ];

    private const int FirstRow = 7;
    private const int MessageRow = 22;
    private const int AudioRow = 5;
    private const int FooterRow = 24;
    private const int RowsPerSwitch = 3;

    private readonly Func<OriginalBugs, string?> _save;
    private readonly Func<GameEnhancements, string?> _saveExtras;
    private readonly IReadOnlyList<BugSwitch> _switches;
    private readonly IReadOnlyList<EnhancementSwitch> _extras;
    private readonly Func<DisplaySettings, string?> _saveDisplay;
    private readonly IReadOnlyList<DisplayRow> _displayRows;

    /// <summary>Opens the screen on the port's <see cref="Switches"/> and <see cref="Extras"/>.</summary>
    /// <param name="bugs">The switches as they are now.</param>
    /// <param name="save">Keeps the switches; returns null, or the message to show when they could not be kept.</param>
    /// <param name="enhancements">The extras as they are now.</param>
    /// <param name="saveEnhancements">Keeps the extras; returns null, or the message to show when they could not be kept.</param>
    public SettingsScreen(OriginalBugs bugs, Func<OriginalBugs, string?> save, GameEnhancements enhancements, Func<GameEnhancements, string?> saveEnhancements)
        : this(bugs, save, Switches, enhancements, saveEnhancements, Extras, new DisplaySettings(), _ => null, [])
    {
    }

    /// <summary>Opens the screen on the port's <see cref="Switches"/>, <see cref="Extras"/> and <see cref="DisplayRows"/>.</summary>
    /// <param name="bugs">The switches as they are now.</param>
    /// <param name="save">Keeps the switches; returns null, or the message to show when they could not be kept.</param>
    /// <param name="enhancements">The extras as they are now.</param>
    /// <param name="saveEnhancements">Keeps the extras; returns null, or the message to show when they could not be kept.</param>
    /// <param name="display">The window and display choices as they are now.</param>
    /// <param name="saveDisplay">Keeps the choices; returns null, or the message to show when they could not be kept.</param>
    public SettingsScreen(
        OriginalBugs bugs,
        Func<OriginalBugs, string?> save,
        GameEnhancements enhancements,
        Func<GameEnhancements, string?> saveEnhancements,
        DisplaySettings display,
        Func<DisplaySettings, string?> saveDisplay)
        : this(bugs, save, Switches, enhancements, saveEnhancements, Extras, display, saveDisplay, DisplayRows)
    {
    }

    /// <summary>Opens the screen on the port's <see cref="Switches"/> alone.</summary>
    /// <param name="bugs">The switches as they are now.</param>
    /// <param name="save">Keeps the switches; returns null, or the message to show when they could not be kept.</param>
    public SettingsScreen(OriginalBugs bugs, Func<OriginalBugs, string?> save)
        : this(bugs, save, Switches)
    {
    }

    /// <summary>Opens the screen on a given list of switches (a seam so that paging can be tested with more switches than the port has).</summary>
    /// <param name="bugs">The switches as they are now.</param>
    /// <param name="save">Keeps the switches; returns null, or the message to show when they could not be kept.</param>
    /// <param name="switches">The rows to show, at least one.</param>
    public SettingsScreen(OriginalBugs bugs, Func<OriginalBugs, string?> save, IReadOnlyList<BugSwitch> switches)
        : this(bugs, save, switches, GameEnhancements.None, _ => null, [], new DisplaySettings(), _ => null, [])
    {
    }

    private SettingsScreen(
        OriginalBugs bugs,
        Func<OriginalBugs, string?> save,
        IReadOnlyList<BugSwitch> switches,
        GameEnhancements enhancements,
        Func<GameEnhancements, string?> saveEnhancements,
        IReadOnlyList<EnhancementSwitch> extras,
        DisplaySettings display,
        Func<DisplaySettings, string?> saveDisplay,
        IReadOnlyList<DisplayRow> displayRows)
    {
        ArgumentNullException.ThrowIfNull(bugs);
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(switches);
        ArgumentNullException.ThrowIfNull(enhancements);
        ArgumentNullException.ThrowIfNull(saveEnhancements);
        ArgumentNullException.ThrowIfNull(display);
        ArgumentNullException.ThrowIfNull(saveDisplay);
        ArgumentOutOfRangeException.ThrowIfZero(switches.Count);
        Bugs = bugs;
        _save = save;
        Enhancements = enhancements;
        _saveExtras = saveEnhancements;
        _switches = switches;
        _extras = extras;
        Display = display;
        _saveDisplay = saveDisplay;
        _displayRows = displayRows;
        Draw();
    }

    /// <summary>How many switches fit on a page: three rows each (title, description, blank) between row 7 and the message rows.</summary>
    public static int PageCapacity => (MessageRow - FirstRow) / RowsPerSwitch;

    /// <summary>The switches as chosen.</summary>
    public OriginalBugs Bugs { get; private set; }

    /// <summary>The extras as chosen.</summary>
    public GameEnhancements Enhancements { get; private set; }

    /// <summary>The window and display choices as chosen.</summary>
    public DisplaySettings Display { get; private set; }

    /// <summary>Whether the sound device runs (#302); shown as the constant line <c>AUDIO: OK</c> or <c>AUDIO: FAILED (SEE AUDIO.LOG)</c>.</summary>
    public bool AudioWorking
    {
        get;
        init
        {
            field = value;
            Draw();
        }
    } = true;

    /// <summary>The highlighted row.</summary>
    public int Selected { get; private set; }

    /// <summary>Why the last change could not be kept, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>The drawn screen.</summary>
    public TextScreen Screen { get; } = new();

    /// <summary>The page the highlighted row is on, from 0.</summary>
    public int Page => Selected / PageCapacity;

    /// <summary>How many pages the switches need.</summary>
    public int PageCount => (RowCount + PageCapacity - 1) / PageCapacity;

    private int RowCount => _switches.Count + _extras.Count + _displayRows.Count;

    /// <summary>Handles a key: Up and Down move (across pages too), Page Up and Page Down change page, Enter or Space flip the switch, ESC closes. Returns true when the screen should close.</summary>
    public bool Press(ushort key)
    {
        switch (key)
        {
            case BiosKeys.Escape:
                return true;
            case BiosKeys.Up:
                Selected = (Selected + RowCount - 1) % RowCount;
                break;
            case BiosKeys.Down:
                Selected = (Selected + 1) % RowCount;
                break;
            case BiosKeys.PageUp:
                Selected = ((Page + PageCount - 1) % PageCount) * PageCapacity;
                break;
            case BiosKeys.PageDown:
                Selected = ((Page + 1) % PageCount) * PageCapacity;
                break;
            case BiosKeys.Enter:
            case 0x0020:
                Flip();
                break;
            default:
                return false;
        }

        Draw();
        return false;
    }

    private void Flip()
    {
        if (Selected >= _switches.Count + _extras.Count)
        {
            FlipDisplay(_displayRows[Selected - _switches.Count - _extras.Count]);
            return;
        }

        if (Selected >= _switches.Count)
        {
            FlipExtra(_extras[Selected - _switches.Count]);
            return;
        }

        var row = _switches[Selected];
        var changed = row.Set(Bugs, !row.Get(Bugs));
        Problem = _save(changed);
        if (Problem is null)
        {
            Bugs = changed;
        }
    }

    private void FlipExtra(EnhancementSwitch row)
    {
        var changed = row.Set(Enhancements, !row.Get(Enhancements));
        Problem = _saveExtras(changed);
        if (Problem is null)
        {
            Enhancements = changed;
        }
    }

    private void FlipDisplay(DisplayRow row)
    {
        var changed = row.Next(Display);
        Problem = _saveDisplay(changed);
        if (Problem is null)
        {
            Display = changed;
        }
    }

    private (string Line, string Description) RowAt(int index)
    {
        if (index < _switches.Count)
        {
            var bug = _switches[index];
            return ($"[{(bug.Get(Bugs) ? 'X' : ' ')}] {bug.Title}", bug.Description);
        }

        if (index < _switches.Count + _extras.Count)
        {
            var extra = _extras[index - _switches.Count];
            return ($"[{(extra.Get(Enhancements) ? 'X' : ' ')}] {extra.Title}", extra.Description);
        }

        var choice = _displayRows[index - _switches.Count - _extras.Count];
        return ($"{choice.Title}: {choice.Value(Display)}", choice.Description);
    }

    private void Draw()
    {
        Screen.Reset();
        Put(9, 0, "ULTIMA II SETTINGS");
        Put(9, 1, ProductVersion.Label(ProductVersion.Current));
        if (Page == 0)
        {
            Put(0, 2, "SELECT NON-CRASHING BUGS OR NEW");
            Put(0, 3, "OPTIONAL ENHANCEMENTS.");
        }

        Put(0, AudioRow, AudioWorking ? "AUDIO: OK" : "AUDIO: FAILED (SEE AUDIO.LOG)");

        if (PageCount > 1)
        {
            Put(31, 0, $"PAGE {Page + 1}/{PageCount}");
        }

        int first = Page * PageCapacity;
        for (int i = first; i < Math.Min(RowCount, first + PageCapacity); i++)
        {
            int row = FirstRow + ((i - first) * RowsPerSwitch);
            var (line, description) = RowAt(i);
            Put(0, row, $"{(i == Selected ? '>' : ' ')} {line}");
            Put(6, row + 1, description);
        }

        if (Problem is not null)
        {
            Put(0, MessageRow, "COULD NOT KEEP THE CHOICE:");
            Put(0, MessageRow + 1, Problem.Length > TextScreen.Columns ? Problem[..TextScreen.Columns] : Problem);
        }

        Put(0, FooterRow, PageCount > 1 ? "UP/DN SPACE:SWITCH PGUP/PGDN ESC: BACK" : "UP/DOWN  SPACE: SWITCH  ESC: BACK");
    }

    private void Put(int column, int row, string text)
    {
        Screen.SetCursor(column, row);
        Screen.Print(text.ToUpperInvariant());
    }
}

/// <summary>One row of the settings screen.</summary>
/// <param name="Title">The switch's name.</param>
/// <param name="Description">What the original does that the switch fixes.</param>
/// <param name="Get">Whether the fix is on.</param>
/// <param name="Set">The switches with this one changed.</param>
public sealed record BugSwitch(string Title, string Description, Func<OriginalBugs, bool> Get, Func<OriginalBugs, bool, OriginalBugs> Set);
