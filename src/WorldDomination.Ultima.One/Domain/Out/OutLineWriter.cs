using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The unfinished text row DOS leaves on row 24 (columns 1 to 29) and where its cursor stands: the characters
/// already printed (<c>a043</c> and <c>a026</c> draw them without clearing the row) and the zero-based text column.
/// </summary>
internal readonly record struct OutOpenRow
{
    private readonly string? _text;

    internal OutOpenRow(string text, int column)
    {
        _text = text.Length == 0 ? null : text; // So that default equals an empty row.
        Column = column;
    }

    /// <summary>The characters on the row.</summary>
    internal string Text => _text ?? "";

    /// <summary>The zero-based column of the cursor.</summary>
    internal int Column { get; }

    /// <summary>Writes <paramref name="text"/> over <paramref name="row"/> from <paramref name="column"/>; a longer old row keeps its tail.</summary>
    internal static string Write(string row, int column, string text)
    {
        string padded = row.PadRight(column);
        int end = column + text.Length;
        return padded[..column] + text + (padded.Length > end ? padded[end..] : "");
    }

    /// <summary>What row 24 shows once <paramref name="text"/> is printed from this cursor.</summary>
    internal string Overlay(string text) => Write(Text, Column, text);
}

/// <summary>
/// The message cursor of OUT: <c>a043</c> and <c>a026</c> print on the open row 24 at the cursor, <c>ac0a</c> prints and
/// ends the line (<c>add3</c> scrolls it into the finished <paramref name="lines"/>), and <c>9fd6(1,0x18)</c> (the end of
/// the status redraws <c>bc8f</c>, <c>bd65</c> and <c>bdb0</c>) puts the cursor back at column 1 of row 24 without clearing it.
/// </summary>
internal sealed class OutLineWriter(List<string> lines)
{
    private string _row = "";
    private int _column;

    /// <summary>The finished lines, oldest first.</summary>
    internal IReadOnlyList<string> Lines => lines;

    /// <summary>The unfinished row 24 and the cursor.</summary>
    internal OutOpenRow Open => new(_row, _column);

    /// <summary><c>a043</c>/<c>a026</c>: prints at the cursor without ending the line.</summary>
    internal void Print(string text)
    {
        _row = OutOpenRow.Write(_row, _column, text);
        _column += text.Length;
    }

    /// <summary><c>ac0a</c>: prints at the cursor, then ends the line.</summary>
    internal void Line(string text)
    {
        Print(text);
        lines.Add(_row);
        _row = "";
        _column = 0;
    }

    /// <summary><c>9fd6(1,0x18)</c>: the cursor returns to column 1 of row 24; what is printed there stays.</summary>
    internal void ResetCursor() => _column = 0;

    /// <summary>
    /// <c>0761</c> after its caller's inline prefix: the terminator of the prefix (DS:018f after a name of fewer than 7
    /// characters, DS:018d on its own line after a longer one, none for a zero <paramref name="nameLength"/>) and the
    /// copper, silver and gold amounts, two to a line. A <paramref name="gain"/> of 0 prints nothing at all: the
    /// whole body of 0761, the terminator included, is inside <c>if (param_1 != 0)</c>.
    /// </summary>
    internal void Coins(int gain, int nameLength)
    {
        if (gain == 0)
        {
            return;
        }

        bool open;
        if (nameLength == 0)
        {
            open = true;
        }
        else if (nameLength < 7)
        {
            Print(OutText.ShortExclaim);
            open = true;
        }
        else
        {
            Line(OutText.Exclaim);
            open = false;
        }

        int copper = gain % 10, silver = gain % 100 / 10, gold = gain / 1000;
        (int Value, int Width, string Label)[] parts =
            [(copper, 1, OutText.Copper), (silver, 2, OutText.Silver), (gold, 2, OutText.Gold)];
        foreach (var (value, width, label) in parts)
        {
            if (value == 0)
            {
                continue;
            }

            Print(value.ToString(CultureInfo.InvariantCulture).PadLeft(width));
            Print(label);
            if (open)
            {
                Line("");
                open = false;
            }
            else
            {
                open = true;
            }
        }

        if (open)
        {
            Line("");
        }
    }
}
