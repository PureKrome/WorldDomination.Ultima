namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The DOS text screens that are only placed strings: the shop name banners (2f3b, 2ff6, 30c0, 31b1, 3240, 32f8)
/// and the landmark inscriptions (4ea2). Every text is read from OUT.EXE at runtime; the tables hold only the
/// column, row and data segment offset of each string.
/// </summary>
internal static class OutBanners
{
    internal const int FirstRow = 4;

    internal readonly record struct Placed(int Column, int Row, int Text);

    // Index: town layout - 2 (ad42 - 2), 0..7. Layout 6 (index 4) has no pub; transport and magic skip some towns too.
    private static readonly Placed[][] Transport =
    [
        [new(10, 4, 0x553), new(0xd, 5, 0x569)], [], [], [new(9, 4, 0x579)], [], [new(7, 4, 0x590)], [],
        [new(8, 4, 0x5ac), new(0xf, 5, 0x5c5)]
    ];

    private static readonly Placed[][] Armour =
    [
        [new(0xb, 4, 0x5d1), new(8, 5, 0x5e4)], [new(0xf, 4, 0x5fe)], [new(0xd, 4, 0x60c)], [new(10, 4, 0x61a)], [],
        [new(5, 4, 0x62f)], [], [new(0xb, 4, 0x64d)]
    ];

    private static readonly Placed[][] Weapon =
    [
        [new(0xb, 4, 0x660), new(8, 5, 0x5e4)], [new(0xb, 4, 0x673)], [new(0xc, 4, 0x686)], [new(10, 4, 0x697)],
        [new(0xc, 4, 0x6ac)], [new(0xd, 4, 0x6bd)], [new(0xc, 4, 0x6cc)], [new(10, 4, 0x697)]
    ];

    private static readonly Placed[][] Magic =
    [
        [new(9, 4, 0x6dc)], [new(0xc, 4, 0x6f4)], [new(0xd, 4, 0x705)], [new(5, 4, 0x714)], [], [], [], [new(0xb, 4, 0x733)]
    ];

    private static readonly Placed[][] Food =
    [
        [new(5, 4, 0x747)], [new(8, 4, 0x766)], [], [new(0xd, 4, 0x77f)], [new(9, 4, 0x78d)], [new(0xb, 4, 0x7a4)],
        [new(6, 4, 0x7b6)], [new(8, 4, 0x7d3)]
    ];

    private static readonly Placed[][] Pub =
    [
        [new(0xe, 4, 0x7ec)], [new(0xb, 4, 0x7f8)], [new(0xd, 4, 0x80a)], [new(0xd, 4, 0x819)], [],
        [new(0xc, 4, 0x828)], [new(10, 4, 0x836)], [new(0xb, 4, 0x84a)]
    ];

    // 4ea2, indexed by landmark (location - 41). Cases 4 to 6 share DS:0ac8, "The sign reads:".
    private static readonly Placed[][] Inscriptions =
    [
        [new(8, 8, 0x99e), new(0xc, 9, 0x9b6)],
        [new(10, 7, 0x9c7), new(6, 9, 0x9dd)],
        [new(0xd, 7, 0x9f9), new(8, 9, 0xa07)],
        [
            new(0xd, 5, 0xa21), new(10, 6, 0xa30), new(8, 7, 0xa44), new(0xd, 8, 0xa5c), new(0xb, 9, 0xa6b),
            new(8, 10, 0xa7d), new(8, 0xc, 0xa96), new(7, 0xd, 0xaae)
        ],
        [new(0xc, 6, 0xac8), new(0xc, 8, 0xad8), new(7, 10, 0xae8), new(7, 0xb, 0xb02)],
        [new(0xc, 7, 0xac8), new(0xb, 9, 0xb1c)],
        [new(0xc, 7, 0xac8), new(9, 9, 0xb2e)],
        [new(10, 7, 0xb44), new(0xe, 9, 0xb59)]
    ];

    /// <summary>The placed name strings of the shop at a counter tile (0x36 to 0x3e) in a town layout (2 to 9).</summary>
    internal static Placed[] Shop(byte counter, int layout)
    {
        var table = counter switch
        {
            0x36 or 0x37 => Armour,
            0x38 or 0x39 => Food,
            0x3a or 0x3b => Weapon,
            0x3c => Magic,
            OutTavern.Counter => Pub,
            _ => Transport
        };
        return layout is >= 2 and <= 9 ? table[layout - 2] : [];
    }

    /// <summary>
    /// The row where the shop's list or text begins, the value each banner function returns: 7 for the two-line
    /// names (the first transport, armour and weapon town and the last transport town), otherwise 6.
    /// </summary>
    internal static int ListRow(byte counter, int layout) => counter switch
    {
        0x36 or 0x37 or 0x3a or 0x3b => layout == 2 ? 7 : 6,
        0x3e => layout is 2 or 9 ? 7 : 6,
        _ => 6
    };

    /// <summary>The shop banner as screen lines, padded with blank rows up to where the list begins.</summary>
    internal static List<string> ShopLines(OutExecutable executable, byte counter, int layout)
    {
        var lines = Compose(Resolve(executable, Shop(counter, layout)));
        while (lines.Count < ListRow(counter, layout) - FirstRow)
        {
            lines.Add("");
        }

        return lines;
    }

    internal static IEnumerable<(int Column, int Row, string Text)> Resolve(OutExecutable executable, IEnumerable<Placed> items) =>
        items.Select(item => (item.Column, item.Row, executable.TextAt(item.Text)));

    /// <summary>The 4ea2 inscription of a landmark (location - 41) as lines, starting at its first used row.</summary>
    internal static List<string> Inscription(OutExecutable executable, int index)
    {
        var items = index is >= 0 and < 8 ? Inscriptions[index] : [];
        return items.Length == 0 ? [] : Compose(Resolve(executable, items), items.Min(item => item.Row));
    }

    /// <summary>Lays the strings out one line per row, with the column as leading spaces, from a first row.</summary>
    internal static List<string> Compose(IEnumerable<(int Column, int Row, string Text)> items, int firstRow = FirstRow)
    {
        var rows = new SortedDictionary<int, string>();
        foreach (var (column, row, text) in items)
        {
            rows[row] = rows.TryGetValue(row, out string? existing) ? existing + text : new string(' ', column) + text;
        }

        int last = rows.Count == 0 ? firstRow - 1 : rows.Keys.Max();
        return [.. Enumerable.Range(firstRow, Math.Max(0, last - firstRow + 1)).Select(row => rows.GetValueOrDefault(row, ""))];
    }
}
