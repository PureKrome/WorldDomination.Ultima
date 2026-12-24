using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Text;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The port's settings screen (host-only, no DOS counterpart): one switch per original bug that is ported faithfully (U2-01). A switch that is off keeps the original's behaviour; on, it fixes
/// the bug. Bugs that crash or hang the original are always fixed and have no switch, so they are not here. Drawn as 40 x 25 text so it looks like the rest of the game.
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
    ];

    private const int FirstRow = 7;
    private const int MessageRow = 22;
    private const int FooterRow = 24;
    private const int RowsPerSwitch = 3;

    private readonly Func<OriginalBugs, string?> _save;
    private readonly IReadOnlyList<BugSwitch> _switches;

    /// <summary>Opens the screen on the port's <see cref="Switches"/>.</summary>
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
    {
        ArgumentNullException.ThrowIfNull(bugs);
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(switches);
        ArgumentOutOfRangeException.ThrowIfZero(switches.Count);
        Bugs = bugs;
        _save = save;
        _switches = switches;
        Draw();
    }

    /// <summary>How many switches fit on a page: three rows each (title, description, blank) between row 7 and the message rows.</summary>
    public static int PageCapacity => (MessageRow - FirstRow) / RowsPerSwitch;

    /// <summary>The switches as chosen.</summary>
    public OriginalBugs Bugs { get; private set; }

    /// <summary>The highlighted row.</summary>
    public int Selected { get; private set; }

    /// <summary>Why the last change could not be kept, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>The drawn screen.</summary>
    public TextScreen Screen { get; } = new();

    /// <summary>The page the highlighted row is on, from 0.</summary>
    public int Page => Selected / PageCapacity;

    /// <summary>How many pages the switches need.</summary>
    public int PageCount => (_switches.Count + PageCapacity - 1) / PageCapacity;

    /// <summary>Handles a key: Up and Down move (across pages too), Page Up and Page Down change page, Enter or Space flip the switch, ESC closes. Returns true when the screen should close.</summary>
    public bool Press(ushort key)
    {
        switch (key)
        {
            case BiosKeys.Escape:
                return true;
            case BiosKeys.Up:
                Selected = (Selected + _switches.Count - 1) % _switches.Count;
                break;
            case BiosKeys.Down:
                Selected = (Selected + 1) % _switches.Count;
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
        var row = _switches[Selected];
        var changed = row.Set(Bugs, !row.Get(Bugs));
        Problem = _save(changed);
        if (Problem is null)
        {
            Bugs = changed;
        }
    }

    private void Draw()
    {
        Screen.Reset();
        Put(9, 0, "ULTIMA II SETTINGS");
        Put(0, 2, "ORIGINAL BUGS: OFF KEEPS THE ORIGINAL,");
        Put(0, 3, "ON FIXES IT. CRASH AND HANG BUGS ARE");
        Put(0, 4, "ALWAYS FIXED AND HAVE NO SWITCH.");
        if (PageCount > 1)
        {
            Put(31, 0, $"PAGE {Page + 1}/{PageCount}");
        }

        int first = Page * PageCapacity;
        for (int i = first; i < Math.Min(_switches.Count, first + PageCapacity); i++)
        {
            int row = FirstRow + ((i - first) * RowsPerSwitch);
            var line = _switches[i];
            Put(0, row, $"{(i == Selected ? '>' : ' ')} [{(line.Get(Bugs) ? 'X' : ' ')}] {line.Title}");
            Put(6, row + 1, line.Description);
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
