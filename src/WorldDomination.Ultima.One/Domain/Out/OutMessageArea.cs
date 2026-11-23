namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The four text rows (21 to 24, columns 1 to 29) below the OUT view. <c>ac0a</c> prints a line and <c>add3</c>
/// scrolls the rows up one text row, so the newest finished line sits on row 23 and row 24 is the line being typed.
/// <c>add3</c> copies 30 words per pixel row from column 0, so the prompt marker (<c>a3ea</c>) at column 0 climbs
/// with the line it was drawn beside; each line therefore records whether it carries a marker. Text starts at column 1
/// (<c>ac0a</c> ends with <c>9fd6(1,0x18)</c>) and so fills columns 1 to 29 (<see cref="TextColumns"/>); column 29 is the
/// last scrolled column, and column 30 only holds the cursor after a full row. <c>a043</c> neither clips nor wraps (it calls BIOS
/// teletype per character), but no DOS line is longer than 29 characters: the one that would be, the 0x2f "Blocked by a
/// Wandering warlock!" in <c>04af</c>, scrolls first; the cut below is only a defensive stop.
/// </summary>
internal sealed class OutMessageArea
{
    internal const int Rows = 4, ScrolledColumns = 30, TextColumns = 29;
    private readonly List<(string Text, bool Marked)> _lines = [];

    internal void Clear() => _lines.Clear();

    /// <summary>ac0a: the text ends its line and the rows scroll up.</summary>
    internal void Line(string text, bool marked = false)
    {
        _lines.Add((text, marked));
        if (_lines.Count > Rows)
        {
            _lines.RemoveAt(0);
        }
    }

    /// <summary>
    /// Rows 21 to 24: the newest finished lines (the stored ones, then <paramref name="pending"/>) above the
    /// line being typed. Each row is cut at <see cref="TextColumns"/> (never reached by DOS text).
    /// </summary>
    internal string[] Snapshot(IEnumerable<string> pending, string open) =>
        SnapshotMarked([.. pending.Select(text => (text, false))], open);

    /// <inheritdoc cref="Snapshot(IEnumerable{string}, string)"/>
    internal string[] SnapshotMarked(IEnumerable<(string Text, bool Marked)> pending, string open)
    {
        var finished = Finished(pending);
        var rows = new string[Rows];
        for (int row = 0; row < Rows; row++)
        {
            int index = row - (Rows - 1 - finished.Length);
            string text = row == Rows - 1 ? open : index >= 0 ? finished[index].Text : "";
            rows[row] = text.Length > TextColumns ? text[..TextColumns] : text;
        }

        return rows;
    }

    /// <summary>
    /// Which of rows 21 to 24 carry a marker that has scrolled up from the prompt row. Row 24's marker is drawn
    /// fresh on every poll, so the last entry is always false here.
    /// </summary>
    internal bool[] ScrolledMarks(IEnumerable<(string Text, bool Marked)> pending)
    {
        var finished = Finished(pending);
        var marks = new bool[Rows];
        for (int index = 0; index < finished.Length; index++)
        {
            marks[Rows - 1 - finished.Length + index] = finished[index].Marked;
        }

        return marks;
    }

    private (string Text, bool Marked)[] Finished(IEnumerable<(string Text, bool Marked)> pending) =>
        [.. _lines.Concat(pending).TakeLast(Rows - 1)];
}
