using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Space;

// SPACE 5b4c/5c82: a four-row text log at the bottom of the screen (text rows 21-24, columns 0-29). Text goes on
// the last row; a line print then scrolls every row up one and clears the last row. Column 0 holds the prompt
// marker (5662 at (0,24)), which scrolls with its row.
internal sealed class SpaceMessageLog
{
    internal const int Rows = 4;
    private readonly string[] _rows = new string[Rows];
    private readonly bool[] _markers = new bool[Rows];
    private string _lastLine = string.Empty;
    private int _cursor;

    internal SpaceMessageLog() => Array.Fill(_rows, string.Empty);

    /// <summary>The visible rows, oldest first; the last row is the cursor row.</summary>
    internal IReadOnlyList<string> Lines => _rows;

    /// <summary>Whether each visible row starts with the prompt marker (column 0).</summary>
    internal IReadOnlyList<bool> Markers => _markers;

    /// <summary>The text column of the cursor on the last row (text columns count from one here, as 5b4c's 52f1 does).</summary>
    internal int CursorColumn => _cursor + 1;

    /// <summary>The unfinished line if one is being built, otherwise the last finished line.</summary>
    internal string Last => _rows[^1].Length != 0 ? _rows[^1] : _lastLine;

    // 5662 at (0,24): the prompt marker is drawn on the last row before the key loop reads a key.
    internal void MarkPrompt() => _markers[^1] = true;

    // 535e: print at the cursor without ending the line; the characters replace what is already there.
    internal void Print(string text)
    {
        string row = _rows[^1].PadRight(_cursor);
        int end = _cursor + text.Length;
        _rows[^1] = row[.._cursor] + text + (row.Length > end ? row[end..] : string.Empty);
        _cursor = end;
    }

    // 5915: a number, left to right, with the minimum width one.
    internal void Print(int value) => Print(value.ToString(CultureInfo.InvariantCulture));

    // 52f1: move the cursor along the last row. Columns count from one, as the screen's text columns do.
    internal void SetColumn(int column) => _cursor = column - 1;

    // 5b4c: print, then scroll and return the cursor to column one (52f1).
    internal void PrintLine(string text)
    {
        Print(text);
        _lastLine = _rows[^1];
        Array.Copy(_rows, 1, _rows, 0, Rows - 1);
        Array.Copy(_markers, 1, _markers, 0, Rows - 1);
        _rows[^1] = string.Empty;
        _markers[^1] = false;
        _cursor = 0;
    }
}
