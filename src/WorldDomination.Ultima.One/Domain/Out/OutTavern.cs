using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Out.Interiors;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>OUT 1000:622c, the pub (counter tile 0x3d), with 5ec9's seduction and tips and 32f8's name banner.</summary>
internal sealed class OutTavern(OutRecord record, DungeonRandom random, OutExecutable executable, OutDialogue dialogue)
{
    internal const byte Counter = 0x3d;
    private const int BannerRow = 4, WisdomAttribute = 5, MinimumWisdom = 5, TipChance = 0x4b;
    private const string Nothing = "nothing", Ale = "ale";

    // 32f8 draws the name at row 4, column 14/11/13/13/-/12/10/11 for the town layouts 2..9 (layout 6 has no pub).
    private static readonly (int Layout, int Column, int Text)[] Banners =
    [
        (2, 0xe, 0x7ec), (3, 0xb, 0x7f8), (4, 0xd, 0x80a), (5, 0xd, 0x819), (7, 0xc, 0x828), (8, 10, 0x836), (9, 0xb, 0x84a)
    ];

    // 5ec9 cases 1..7 (case 0 is the seduction, case 8 the Mondain story): column, row, text offset.
    private static readonly (int Column, int Row, int Text)[][] Tips =
    [
        [(10, 8, 0xe1a), (10, 9, 0xe2e), (9, 10, 0xe43), (0xb, 0xb, 0xe5a)],
        [(0xb, 8, 0xe6c)],
        [(5, 8, 0xe89), (5, 9, 0xea6), (5, 10, 0xec3), (10, 0xb, 0xee2)],
        [(7, 8, 0xef7)],
        [(10, 8, 0xf12), (0xd, 9, 0xf26)],
        [(5, 8, 0xf34), (5, 9, 0xf51)],
        [(10, 8, 0xf6f)]
    ];

    private static readonly (int Column, int Row, int Text)[] Seduced = [(9, 8, 0xddf), (0xb, 10, 0xdf7), (0xd, 0xb, 0xe0b)];

    private static readonly (int Column, int Row, int Text)[] StoryFirst =
        [(5, 8, 0xf85), (5, 9, 0xfa2), (5, 10, 0xfc0), (5, 0xb, 0xfde), (0xf, 0xc, 0xffb)];

    private static readonly (int Column, int Row, int Text)[] StorySecond =
    [
        (5, 7, 0x1005), (5, 8, 0x1023), (8, 9, 0x1041), (5, 10, 0x105a), (5, 0xb, 0x1077), (5, 0xc, 0x1095), (5, 0xd, 0x10b2)
    ];

    private const int HeaderText = 0xdcc, Wench = 0xe7a, Lecher = 0xe81;

    internal string? Transact(InteriorVisit visit, bool selling)
    {
        if (selling)
        {
            // 622c's non-'B' branch: DS:1143 and DS:115b on rows 8 and 9, then DS:0220 on the command line.
            return dialogue.TavernScreen(
                Nothing,
                Lines(visit, [(8, 8, "We have plenty of booze"), (0x11, 9, "already!")]),
                () => Nothing);
        }

        if (record.Coins == 0)
        {
            // No sound: the shared refusal sound is played by 5ea4, which the tavern does not use.
            return dialogue.TavernScreen(
                Nothing,
                Lines(visit, [(0xc, 7, "Thou art broke!"), (8, 10, "Come back when thou hast"), (10, 11, "some money to spend.")]),
                () => Nothing);
        }

        record.TransactCoins(-1);
        visit.Drinks++;
        return dialogue.TavernScreen(
            Ale,
            Lines(visit, [(8, 7, "The tavern keeper sayeth:"), (9, 10, "Here, have a cold one!")]),
            () => AfterDrink(visit));
    }

    private string? AfterDrink(InteriorVisit visit)
    {
        if (record.Stamina / 4 < visit.Drinks && visit.CourtierAdjacent())
        {
            return dialogue.TavernScreen(Ale, Lines(visit, Texts(Seduced)), () =>
            {
                // 5ec9(0) is followed by half the coins, one point less Wisdom (never to 4) and no RNG draw.
                record.TransactCoins(record.Coins / 2 - record.Coins);
                record.AddAttribute(WisdomAttribute, -1);
                if (record.Wisdom == MinimumWisdom - 1)
                {
                    record.AddAttribute(WisdomAttribute, 1);
                }

                return Tip(visit);
            });
        }

        return Tip(visit);
    }

    // random_range(1,0xff) below 75, then random_range(11,89)/10 picks tip 1..8.
    private string? Tip(InteriorVisit visit)
    {
        if (random.Next(1, 0xff) >= TipChance)
        {
            return Ale;
        }

        int tip = random.Next(0xb, 0x59) / 10;
        if (tip != 8)
        {
            var items = Texts(Tips[tip - 1]);
            if (tip == 2)
            {
                // The sex word continues on the same row (DS:3a8c of zero is male: "wench.").
                var (column, row, text) = items[0];
                items[0] = (column, row, text + executable.TextAt(record.IsFemale ? Lecher : Wench));
            }

            return dialogue.TavernScreen(Ale, Lines(visit, Header(items)), () => Ale);
        }

        // The story waits for a key on each page and 5ec9 skips its final 2141.
        return dialogue.TavernScreen(
            Ale,
            Lines(visit, Header(Texts(StoryFirst))),
            () => dialogue.TavernScreen(Ale, Lines(visit, Texts(StorySecond)), () => Ale));
    }

    private List<(int Column, int Row, string Text)> Header(List<(int Column, int Row, string Text)> items)
    {
        items.Insert(0, (0xb, 7, executable.TextAt(HeaderText)));
        return items;
    }

    private List<(int Column, int Row, string Text)> Texts((int Column, int Row, int Text)[] items) =>
        [.. items.Select(item => (item.Column, item.Row, executable.TextAt(item.Text)))];

    // The window is rows 4.. of the frame; each text sits at its column and row, so rows are padded with blanks.
    private List<string> Lines(InteriorVisit visit, IEnumerable<(int Column, int Row, string Text)> items)
    {
        var rows = new SortedDictionary<int, string>();
        foreach (var (layout, column, text) in Banners)
        {
            if (layout == visit.LayoutIndex)
            {
                rows[BannerRow] = new string(' ', column) + executable.TextAt(text);
            }
        }

        foreach (var (column, row, text) in items)
        {
            string line = rows.TryGetValue(row, out string? existing) ? existing : "";
            rows[row] = line.Length == 0 ? new string(' ', column) + text : line + text;
        }

        int last = rows.Count == 0 ? BannerRow - 1 : rows.Keys.Max();
        return [.. Enumerable.Range(BannerRow, last - BannerRow + 1).Select(row => rows.GetValueOrDefault(row, ""))];
    }
}
