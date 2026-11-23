using System.Globalization;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The OUT Z)tats screen (<c>bfe6</c>) and the Ready menu title and rows (<c>b9e2</c>, <c>ba63</c>) as text cells.
/// The texts are ported verbatim from OUT.EXE with their data segment offsets.
/// </summary>
internal static class OutStatsPage
{
    internal const int PageSize = 26, Rows = 13, NameWidth = 13, ValueWidth = 4;
    internal const int LeftColumn = 2, RightColumn = 21, FirstRow = 5;

    private const string Ztats = "Ztats"; // DS:3969.
    private const string Inventory = " Inventory "; // DS:396f.
    private const string PlayerLabel = "Player: "; // DS:397b.
    private const string LevelLabel = "A Level "; // DS:3984.
    private const string Male = " Male "; // DS:398d.
    private const string Female = " Female "; // DS:3994.
    private const string Copper = "Copper pence."; // DS:399d.
    private const string Silver = "Silver pieces"; // DS:39ab.
    private const string Gold = "Gold crowns.."; // DS:39b9.
    private const string Enemy = "Enemy vessels"; // DS:39c7.
    private const string More = " More "; // DS:3962.
    private const string Ready = " Ready "; // DS:267e.
    private const string Separator = ") "; // DS:2686.
    private const int RaceNames = 0x283c, ClassNames = 0x2860, StatNames = 0x28aa, StatCount = 7;

    internal readonly record struct Entry(string Text, bool Readied);

    /// <summary>The command line text <c>bfe6</c> prints first, and the message after the last page.</summary>
    internal const string Title = Ztats;

    /// <summary>The title, player and level lines that stay on every page (<c>bfe6</c> up to the first entry).</summary>
    internal static List<OutTextCell> Header(OutRecord record, OutExecutable executable)
    {
        var cells = Ornamented(13, 0, Inventory, 25);
        cells.Add(new(2, 2, PlayerLabel + record.Name, OutTextColor.Plain));
        string race = (uint)record.Race < 4 ? executable.TextAt(executable.Word(RaceNames, record.Race)) : "";
        string role = (uint)record.Class < 4 ? executable.TextAt(executable.Word(ClassNames, record.Class)) : "";
        string level = (record.Experience / 1000 + 1).ToString(CultureInfo.InvariantCulture);
        string sex = record.IsFemale ? Female : Male;
        cells.Add(new(2, 3, LevelLabel + level + sex + race + " " + role, OutTextColor.Plain));
        return cells;
    }

    /// <summary>The entries in the order <c>cmd_ztats</c> prints them; zero values are skipped.</summary>
    internal static List<Entry> Entries(OutRecord record, OutItemNames names, OutExecutable executable)
    {
        var entries = new List<Entry>();
        for (int stat = 0; stat < StatCount; stat++)
        {
            Add(entries, executable.TextAt(executable.Word(StatNames, stat)), record.Attribute(stat), false);
        }

        // The coin lines are fixed 13-character strings (Copper pence., Silver pieces, Gold crowns..).
        int coins = record.Coins;
        Add(entries, Copper, coins % 10, false);
        Add(entries, Silver, coins % 100 / 10, false);
        Add(entries, Gold, coins / 100, false);
        Add(entries, Enemy, record.VesselsDestroyed, false);
        foreach (var kind in new[] { OutItemKind.Armour, OutItemKind.Weapon, OutItemKind.Spell, OutItemKind.Vehicle, OutItemKind.Gem })
        {
            int ready = kind == OutItemKind.Gem ? -1 : record.Inventory.Readied(kind);
            for (int index = kind == OutItemKind.Gem ? 0 : 1; index < OutInventory.Count(kind); index++)
            {
                Add(entries, names.Get(kind, index), record.Inventory.Owned(kind, index), index == ready);
            }
        }

        return entries;
    }

    /// <summary>One page: the header, up to 26 entries in two 13-row columns and the More marker when entries remain.</summary>
    internal static List<OutTextCell> Page(
        IReadOnlyList<OutTextCell> header,
        IReadOnlyList<Entry> entries,
        int page)
    {
        var cells = new List<OutTextCell>(header);
        var shown = entries.Skip(page * PageSize).Take(PageSize).ToList();
        for (int i = 0; i < shown.Count; i++)
        {
            // bee7: indices above 12 start the second column.
            cells.Add(new(
                i > Rows - 1 ? RightColumn : LeftColumn,
                i % Rows + FirstRow,
                shown[i].Text,
                shown[i].Readied ? OutTextColor.Readied : OutTextColor.Normal));
        }

        if ((page + 1) * PageSize < entries.Count)
        {
            // be9d: the title glyphs at (16,19) and (23,19) around the More text.
            cells.AddRange(Ornamented(16, 19, More, 23));
        }

        return cells;
    }

    /// <summary>b9e2 and ba63: the " Ready " title and the rows (letter, separator, name) centred on row 10.</summary>
    internal static List<OutTextCell> ReadyMenu(IReadOnlyList<(int Index, string Name)> items)
    {
        var cells = Ornamented(16, 0, Ready, 24);
        for (int i = 0; i < items.Count; i++)
        {
            string row = (char)('a' + items[i].Index) + Separator + items[i].Name;
            cells.Add(new(15, 10 - items.Count / 2 + i, row, OutTextColor.Normal));
        }

        return cells;
    }

    /// <summary>bf22 and be74: the name, dots out to 13 columns, and the value in four columns padded with dots.</summary>
    internal static string Line(string name, int value) =>
        name + new string('.', Math.Max(0, NameWidth - name.Length))
        + unchecked((ushort)value).ToString(CultureInfo.InvariantCulture).PadLeft(ValueWidth, '.');

    // a3ea and a48c draw the left and right ornaments (characters 0x10 and 0x11); the host draws triangles.
    private static List<OutTextCell> Ornamented(int column, int row, string text, int closing) =>
    [
        new(column, row, "►", OutTextColor.Plain),
        new(column + 1, row, text, OutTextColor.Plain),
        new(closing, row, "◄", OutTextColor.Plain)
    ];

    private static void Add(List<Entry> entries, string name, int value, bool readied)
    {
        if (value != 0)
        {
            entries.Add(new(Line(name, value), readied));
        }
    }
}
