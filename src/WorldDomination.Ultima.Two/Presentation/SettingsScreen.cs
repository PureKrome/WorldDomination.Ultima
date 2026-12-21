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
        new("FIX UNLOCK NORTH SOUTH", "U ONLY OPENS EAST AND WEST DOORS", bugs => bugs.FixUnlockNorthSouth, (bugs, on) => bugs with { FixUnlockNorthSouth = on }),
        new("FIX FOUND COUNTER WRAP", "A FOUND OR STOLEN 99 WRAPS TO 00", bugs => bugs.FixFoundCounterWrap, (bugs, on) => bugs with { FixFoundCounterWrap = on }),
        new("FIX OFFER ATTRIBUTE GIFT", "A GIFT ADDS STRAY CARRIES, WRAPS", bugs => bugs.FixOfferAttributeGift, (bugs, on) => bugs with { FixOfferAttributeGift = on }),
    ];

    private readonly Func<OriginalBugs, string?> _save;

    /// <summary>Opens the screen.</summary>
    /// <param name="bugs">The switches as they are now.</param>
    /// <param name="save">Keeps the switches; returns null, or the message to show when they could not be kept.</param>
    public SettingsScreen(OriginalBugs bugs, Func<OriginalBugs, string?> save)
    {
        ArgumentNullException.ThrowIfNull(bugs);
        ArgumentNullException.ThrowIfNull(save);
        Bugs = bugs;
        _save = save;
        Draw();
    }

    /// <summary>The switches as chosen.</summary>
    public OriginalBugs Bugs { get; private set; }

    /// <summary>The highlighted row.</summary>
    public int Selected { get; private set; }

    /// <summary>Why the last change could not be kept, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>The drawn screen.</summary>
    public TextScreen Screen { get; } = new();

    /// <summary>Handles a key: Up and Down move, Enter or Space flip the switch, ESC closes. Returns true when the screen should close.</summary>
    public bool Press(ushort key)
    {
        switch (key)
        {
            case BiosKeys.Escape:
                return true;
            case BiosKeys.Up:
                Selected = (Selected + Switches.Count - 1) % Switches.Count;
                break;
            case BiosKeys.Down:
                Selected = (Selected + 1) % Switches.Count;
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
        var row = Switches[Selected];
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
        for (int i = 0; i < Switches.Count; i++)
        {
            int row = 7 + (i * 2);
            var line = Switches[i];
            Put(0, row, $"{(i == Selected ? '>' : ' ')} [{(line.Get(Bugs) ? 'X' : ' ')}] {line.Title}");
            Put(6, row + 1, line.Description);
        }

        if (Problem is not null)
        {
            string message = $"NOT KEPT: {Problem}";
            Put(0, 23, message.Length > TextScreen.Columns ? message[..TextScreen.Columns] : message);
        }

        Put(0, 24, "UP/DOWN  SPACE: SWITCH  ESC: BACK");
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
