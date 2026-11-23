namespace WorldDomination.Ultima.One.Domain.Out;

public sealed partial class OutSession
{
    private const int PromptRow = 24, CursorShapeTable = 0x3a24, CursorPhases = 4, CursorRowCount = 8;
    private readonly OutMessageArea _area = new();

    // Row 24 as the last command left it (an unfinished print, for example "Killed the <name>" when 0761 had no coins to
    // print), and the same text while the next command prints over it from its cursor.
    private OutOpenRow _open, _inherit;

    /// <summary>
    /// The four message rows (21 to 24) as DOS leaves them: <c>ac0a</c> ends a line and <c>add3</c> scrolls, so the
    /// newest finished line is on the third row and the last row is the text being typed (the prompt), each cut at
    /// columns 1 to 29 (add3 scrolls 30 columns from 0).
    /// </summary>
    public IReadOnlyList<string> MessageRows
    {
        get
        {
            var (pending, open) = PendingLines();
            return _area.SnapshotMarked(pending, open);
        }
    }

    private (List<(string Text, bool Marked)> Pending, string Open) PendingLines()
    {
        // The command line is the text printed after the prompt marker, so it carries one; the lines a command
        // prints after it (TurnMessages) do not.
        var pending = new List<(string Text, bool Marked)>();
        string open = "";
        if (IsInteracting)
        {
            // A king or landmark prompt follows a command line that has already ended; a shop or Drop prompt is the line.
            if (_dialogue.PromptIsOwnLine && CommandLine.Length > 0)
            {
                pending.Add((CommandLine, true));
            }

            open = _delayTicks > 0 ? "" : _dialogue.Prompt; // 7738 prints the ab39 prompt only after ac2b(10).
        }
        else if (CommandLine.Length > 0)
        {
            pending.Add((CommandLine, true));
        }

        var frame = _animation?[_frame];
        pending.AddRange((frame?.Lines ?? _turnMessages).Select(message => (message, false)));
        if (!IsInteracting)
        {
            open = frame is null ? _open.Text : frame.Open;
        }

        // What the last command left on row 24 is printed over by the first text of this command.
        if (_inherit.Text.Length > 0)
        {
            if (pending.Count > 0)
            {
                pending[0] = (_inherit.Overlay(pending[0].Text), pending[0].Marked);
            }
            else
            {
                open = _inherit.Overlay(open);
            }
        }

        return (pending, open);
    }

    /// <summary>
    /// The prompt markers (8ec3, <c>a3ea</c> at column 0: a fresh one on row 24 every poll and the older ones
    /// <c>add3</c> has scrolled up beside their command lines) and the dungeon label caps (4577, 3cf3).
    /// </summary>
    public IReadOnlyList<OutCap> Caps
    {
        get
        {
            var caps = new List<OutCap>();
            var scrolled = _area.ScrolledMarks(PendingLines().Pending);
            for (int row = 0; row < scrolled.Length - 1; row++)
            {
                if (scrolled[row])
                {
                    caps.Add(new(0, PromptRow - (scrolled.Length - 1) + row, true));
                }
            }

            if (!IsDead && !IsDeparting)
            {
                caps.Add(new(0, PromptRow, true));
            }

            if (DungeonLevelLabel is not null && !HidesDungeonLabels)
            {
                // 4577: (15,0) and (26,0) around the level; 3cf3: (16,19) and (24,19) around the facing.
                caps.AddRange([new(0xf, 0, true), new(0x1a, 0, false), new(0x10, 0x13, true), new(0x18, 0x13, false)]);
            }

            return caps;
        }
    }

    /// <summary>
    /// Where DOS blinks its 8×8 cursor while it waits for a key (<c>c5bc</c> with colour <c>DS:3a76</c> in the main
    /// poll, <c>a81d</c> and <c>b9b9</c>): after the text on row 24. Null while dead or suspended at a handoff.
    /// </summary>
    public (int Column, int Row)? CursorCell => IsDead || IsDeparting || IsAnimating
        ? null
        : (Math.Min(1 + (IsInteracting ? _dialogue.Prompt.Length : 0), OutMessageArea.ScrolledColumns), PromptRow);

    /// <summary>The four phase shapes of the cursor (<c>c655</c>, <c>DS:3a24</c>): eight rows of eight pixels, least significant bit leftmost.</summary>
    public IReadOnlyList<byte> CursorRows(int phase)
    {
        int first = CursorShapeTable + (phase & (CursorPhases - 1)) * CursorRowCount;
        return [.. Enumerable.Range(0, CursorRowCount).Select(row => (byte)_executable.ByteAt(first + row))];
    }

    /// <summary>Adds a line the port itself prints (for example a save failure), which DOS has no text for.</summary>
    public void Notice(string text) => _turnMessages.Add(text);

    // The finished lines of the last command join the scrolled rows when the next command starts.
    private void CommitMessages()
    {
        var lines = new List<(string Text, bool Marked)>();
        if (CommandLine.Length > 0)
        {
            lines.Add((CommandLine, true));
        }

        lines.AddRange(_turnMessages.Select(message => (message, false)));
        if (lines.Count > 0 && _inherit.Text.Length > 0)
        {
            lines[0] = (_inherit.Overlay(lines[0].Text), lines[0].Marked);
            _inherit = default;
        }

        foreach (var (text, marked) in lines)
        {
            _area.Line(text, marked);
        }

        if (_open.Text.Length > 0)
        {
            _inherit = _open;
            _open = default;
        }

        CommandLine = string.Empty;
    }

    private void ClearTurn()
    {
        _turnMessages.Clear();
        _writer = null;
    }
}