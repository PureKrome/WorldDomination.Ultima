namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>
/// The DOS text screens that are only placed strings: the shop name banners (2f3b, 2ff6, 30c0, 31b1, 3240, 32f8)
/// and the landmark inscriptions (4ea2). Each text is ported verbatim with its column, row and data segment offset.
/// </summary>
internal static class OutBanners
{
    internal const int FirstRow = 4;

    internal readonly record struct Placed(int Column, int Row, string Text);

    // Index: town layout - 2 (ad42 - 2), 0..7. Layout 6 (index 4) has no pub; transport and magic skip some towns too.
    private static readonly Placed[][] Transport =
    [
        [
            new(10, 4, "Scooter's Super Duper"), // DS:0553.
            new(0xd, 5, "Transport, Inc.") // DS:0569.
        ],
        [],
        [],
        [new(9, 4, "Quality Transport Ltd.")], // DS:0579.
        [],
        [new(7, 4, "O.K. New and Used Transport")], // DS:0590.
        [],
        [
            new(8, 4, "Sly Sam's Transportation"), // DS:05ac.
            new(0xf, 5, "Specialists") // DS:05c5.
        ]
    ];

    private static readonly Placed[][] Armour =
    [
        [
            new(0xb, 4, "The Armour Shop of"), // DS:05d1.
            new(8, 5, "Lord Eldric D'Charbonneux") // DS:05e4.
        ],
        [new(0xf, 4, "Max's Armoury")], // DS:05fe.
        [new(0xd, 4, "The Iron Fist")], // DS:060c.
        [new(10, 4, "The Hammer -n- Anvil")], // DS:061a.
        [],
        [new(5, 4, "Defense Specialties Unlimited")], // DS:062f.
        [],
        [new(0xb, 4, "Custom Armor Works")] // DS:064d.
    ];

    private static readonly Placed[][] Weapon =
    [
        [
            new(0xb, 4, "The Weapon Shop of"), // DS:0660.
            new(8, 5, "Lord Eldric D'Charbonneux") // DS:05e4.
        ],
        [new(0xb, 4, "The Tempered Steel")], // DS:0673.
        [new(0xc, 4, "The Razor's Edge")], // DS:0686.
        [new(10, 4, "Cold Steel Creations")], // DS:0697.
        [new(0xc, 4, "The Bloody Blade")], // DS:06ac.
        [new(0xd, 4, "The Duelo Shop")], // DS:06bd.
        [new(0xc, 4, "Weaponry Supply")], // DS:06cc.
        [new(10, 4, "Cold Steel Creations")] // DS:0697.
    ];

    private static readonly Placed[][] Magic =
    [
        [new(9, 4, "Mad Chad's Magic Shoppe")], // DS:06dc.
        [new(0xc, 4, "Mystic Melinda's")], // DS:06f4.
        [new(0xd, 4, "Words of Power")], // DS:0705.
        [new(5, 4, "Psychic Sam's Magical Emporium")], // DS:0714.
        [],
        [],
        [],
        [new(0xb, 4, "The Unleashed Spell")] // DS:0733.
    ];

    private static readonly Placed[][] Food =
    [
        [new(5, 4, "Li'l Karelia's Finnish Grocery")], // DS:0747.
        [new(8, 4, "Adventurer's Supply Post")], // DS:0766.
        [],
        [new(0xd, 4, "The Brown Bag")], // DS:077f.
        [new(9, 4, "Fresh Food Marketplace")], // DS:078d.
        [new(0xb, 4, "Rations Unlimited")], // DS:07a4.
        [new(6, 4, "Fastest Freshest Food Market")], // DS:07b6.
        [new(8, 4, "Exploration Provisioners")] // DS:07d3.
    ];

    private static readonly Placed[][] Pub =
    [
        [new(0xe, 4, "Pub de Varg")], // DS:07ec.
        [new(0xb, 4, "Ye Olde Local Pub")], // DS:07f8.
        [new(0xd, 4, "Dr. Cat's Lair")], // DS:080a.
        [new(0xd, 4, "Teaser's House")], // DS:0819.
        [],
        [new(0xc, 4, "Mary's Midway")], // DS:0828.
        [new(10, 4, "Kurtstable's Korner")], // DS:0836.
        [new(0xb, 4, "Dav's House-o-Suds")] // DS:084a.
    ];

    // 4ea2, indexed by landmark (location - 41). Cases 4 to 6 share DS:0ac8, "The sign reads:".
    private static readonly Placed[][] Inscriptions =
    [
        [
            new(8, 8, "You feel a strong magic"), // DS:099e.
            new(0xc, 9, "surrounding you!") // DS:09b6.
        ],
        [
            new(10, 7, "You hear someone say,"), // DS:09c7.
            new(6, 9, " \"TURIS-SCIENTIA-MAGNOPERE\"") // DS:09dd.
        ],
        [
            new(0xd, 7, "A sign reads:"), // DS:09f9.
            new(8, 9, "\"FORTES FORTUNA ADIUVAT!\"") // DS:0a07.
        ],
        [
            new(0xd, 5, "On a pedestal,"), // DS:0a21.
            new(10, 6, "these words appear:"), // DS:0a30.
            new(8, 7, "\"MY NAME IS OZYMANDIAS,"), // DS:0a44.
            new(0xd, 8, "KING OF KINGS:"), // DS:0a5c.
            new(0xb, 9, "LOOK AT MY WORKS,"), // DS:0a6b.
            new(8, 10, "YE MIGHTY, AND DESPAIR!\""), // DS:0a7d.
            new(8, 0xc, "Nothing beside remains."), // DS:0a96.
            new(7, 0xd, "You feel a strange force!") // DS:0aae.
        ],
        [
            new(0xc, 6, "The sign reads:"), // DS:0ac8.
            new(0xc, 8, "\"ULTIMA THULE!\""), // DS:0ad8.
            new(7, 10, "The sky grows dark, and a"), // DS:0ae8.
            new(7, 0xb, "strong magic engulfs you!") // DS:0b02.
        ],
        [
            new(0xc, 7, "The sign reads:"), // DS:0ac8.
            new(0xb, 9, "\"OMNIA MUTANTUR!\"") // DS:0b1c.
        ],
        [
            new(0xc, 7, "The sign reads:"), // DS:0ac8.
            new(9, 9, "\"GO EAST TO GO EAST!\"") // DS:0b2e.
        ],
        [
            new(10, 7, "The grave is marked:"), // DS:0b44.
            new(0xe, 9, "\"VAE VICTIS\"") // DS:0b59.
        ]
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
    internal static List<string> ShopLines(byte counter, int layout)
    {
        var lines = Compose(Resolve(Shop(counter, layout)));
        while (lines.Count < ListRow(counter, layout) - FirstRow)
        {
            lines.Add("");
        }

        return lines;
    }

    internal static IEnumerable<(int Column, int Row, string Text)> Resolve(IEnumerable<Placed> items) =>
        items.Select(item => (item.Column, item.Row, item.Text));

    /// <summary>The 4ea2 inscription of a landmark (location - 41) as lines, starting at its first used row.</summary>
    internal static List<string> Inscription(int index)
    {
        var items = index is >= 0 and < 8 ? Inscriptions[index] : [];
        return items.Length == 0 ? [] : Compose(Resolve(items), items.Min(item => item.Row));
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
