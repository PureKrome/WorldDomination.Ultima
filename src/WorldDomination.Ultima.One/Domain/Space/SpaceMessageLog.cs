using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Space;

// SPACE 5b4c/5c82: a four-row text log at the bottom of the screen (text rows 21-24, 30 columns). Text goes on
// the last row; a line print then scrolls every row up one and clears the last row.
internal sealed class SpaceMessageLog
{
    internal const int Rows = 4;
    private readonly string[] _rows = new string[Rows];
    private string _lastLine = string.Empty;

    internal SpaceMessageLog() => Array.Fill(_rows, string.Empty);

    /// <summary>The visible rows, oldest first; the last row is the cursor row.</summary>
    internal IReadOnlyList<string> Lines => _rows;

    /// <summary>The unfinished line if one is being built, otherwise the last finished line.</summary>
    internal string Last => _rows[^1].Length != 0 ? _rows[^1] : _lastLine;

    // 535e: print without ending the line.
    internal void Print(string text) => _rows[^1] += text;

    // 5915: a number, left to right, with the minimum width one.
    internal void Print(int value) => Print(value.ToString(CultureInfo.InvariantCulture));

    // 5b4c: print, then scroll.
    internal void PrintLine(string text)
    {
        Print(text);
        _lastLine = _rows[^1];
        Array.Copy(_rows, 1, _rows, 0, Rows - 1);
        _rows[^1] = string.Empty;
    }
}
