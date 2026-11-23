namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The four text rows (21 to 24, columns 1 to 30) below the OUT view. <c>ac0a</c> prints a line and <c>add3</c>
/// scrolls the rows up one text row, so the newest finished line sits on row 23 and row 24 is the line being typed.
/// </summary>
internal sealed class OutMessageArea
{
    internal const int Rows = 4, Width = 30;
    private readonly List<string> _lines = [];

    internal void Clear() => _lines.Clear();

    /// <summary>ac0a: the text ends its line and the rows scroll up.</summary>
    internal void Line(string text)
    {
        _lines.Add(text);
        if (_lines.Count > Rows)
        {
            _lines.RemoveAt(0);
        }
    }

    /// <summary>
    /// Rows 21 to 24: the newest finished lines (the stored ones, then <paramref name="pending"/>) above the
    /// line being typed. Each row is cut at the width of the scrolled region.
    /// </summary>
    internal string[] Snapshot(IEnumerable<string> pending, string open)
    {
        string[] finished = [.. _lines.Concat(pending).TakeLast(Rows - 1)];
        var rows = new string[Rows];
        for (int row = 0; row < Rows; row++)
        {
            int index = row - (Rows - 1 - finished.Length);
            string text = row == Rows - 1 ? open : index >= 0 ? finished[index] : "";
            rows[row] = text.Length > Width ? text[..Width] : text;
        }

        return rows;
    }
}
