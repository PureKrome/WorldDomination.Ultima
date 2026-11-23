using WorldDomination.Ultima.One.Domain.Out.Dungeons;
using WorldDomination.Ultima.One.Domain.Out.Interiors;

namespace WorldDomination.Ultima.One.Domain.Out;

/// <summary>OUT 1000:622c, the pub (counter tile 0x3d), with 5ec9's seduction and tips and 32f8's name banner.</summary>
internal sealed class OutTavern(OutRecord record, DungeonRandom random, OutDialogue dialogue)
{
    internal const byte Counter = 0x3d;
    private const int WisdomAttribute = 5, MinimumWisdom = 5, TipChance = 0x4b;
    private const string Nothing = OutText.NoneLower, Ale = "ale"; // DS:0220 and DS:113f.
    private const string HeaderText = "Thou had best know"; // DS:0dcc.
    private const string Wench = "wench.", Lecher = "lecher."; // DS:0e7a and DS:0e81.

    // 5ec9 cases 1..7 (case 0 is the seduction, case 8 the Mondain story): column, row and text.
    private static readonly (int Column, int Row, string Text)[][] Tips =
    [
        [
            (10, 8, "about space travel!"), // DS:0e1a.
            (10, 9, "Thou must destroy at"), // DS:0e2e.
            (9, 10, "least 20 enemy vessels"), // DS:0e43.
            (0xb, 0xb, "to become an ace!") // DS:0e5a.
        ],
        [(0xb, 8, "to watch the ")], // DS:0e6c.
        [
            (5, 8, " that the princess will give"), // DS:0e89.
            (5, 9, " great reward to the one who"), // DS:0ea6.
            (5, 10, "rescues her, and an extra gift"), // DS:0ec3.
            (10, 0xb, "to an 8th level ace!") // DS:0ee2.
        ],
        [(7, 8, "thou must go back in time.")], // DS:0ef7.
        [
            (10, 8, "thou should destroy"), // DS:0f12.
            (0xd, 9, "the evil gem!") // DS:0f26.
        ],
        [
            (5, 8, "   that many lakes and ponds"), // DS:0f34.
            (5, 9, "  have strong magical powers!") // DS:0f51.
        ],
        [(10, 8, "this is a great game!")] // DS:0f6f.
    ];

    private static readonly (int Column, int Row, string Text)[] Seduced =
    [
        (9, 8, "Thou hast been seduced!"), // DS:0ddf.
        (0xb, 10, "After a long night,"), // DS:0df7.
        (0xd, 0xb, "thou art back.") // DS:0e0b.
    ];

    private static readonly (int Column, int Row, string Text)[] StoryFirst =
    [
        (5, 8, "   that over 1000 years ago,"), // DS:0f85.
        (5, 9, "Mondain the Wizard created an"), // DS:0fa2.
        (5, 10, " evil gem.  With this gem, he"), // DS:0fc0.
        (5, 0xb, "   is immortal and cannot be"), // DS:0fde.
        (0xf, 0xc, "defeated.") // DS:0ffb.
    ];

    private static readonly (int Column, int Row, string Text)[] StorySecond =
    [
        (5, 7, "The quest of --Ultima-- is to"), // DS:1005.
        (5, 8, " traverse the lands in search"), // DS:1023.
        (8, 9, "of a time machine.  Upon"), // DS:1041.
        (5, 10, " finding such a device, thou"), // DS:105a.
        (5, 0xb, "should go back in time to the"), // DS:1077.
        (5, 0xc, " days before Mondain created"), // DS:1095.
        (5, 0xd, "the evil gem and destroy him!") // DS:10b2.
    ];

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
            // No sound: the shared refusal sound is played by 5ea4, which the tavern does not use. DS:10d0, DS:10e0 and DS:10f9.
            return dialogue.TavernScreen(
                Nothing,
                Lines(visit, [(0xc, 7, "Thou art broke!"), (8, 10, "Come back when thou hast"), (10, 11, "some money to spend.")]),
                () => Nothing);
        }

        record.TransactCoins(-1);
        visit.Drinks++;
        // DS:110e and DS:1128.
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
                items[0] = (column, row, text + (record.IsFemale ? Lecher : Wench));
            }

            return dialogue.TavernScreen(Ale, Lines(visit, Header(items)), () => Ale);
        }

        // The story waits for a key on each page and 5ec9 skips its final 2141.
        return dialogue.TavernScreen(
            Ale,
            Lines(visit, Header(Texts(StoryFirst))),
            () => dialogue.TavernScreen(Ale, Lines(visit, Texts(StorySecond)), () => Ale));
    }

    private static List<(int Column, int Row, string Text)> Header(List<(int Column, int Row, string Text)> items)
    {
        items.Insert(0, (0xb, 7, HeaderText));
        return items;
    }

    private static List<(int Column, int Row, string Text)> Texts((int Column, int Row, string Text)[] items) =>
        [.. items];

    // Each text sits at its column and row under the 32f8 pub banner, so rows are padded with blanks.
    private static List<string> Lines(InteriorVisit visit, IEnumerable<(int Column, int Row, string Text)> items) =>
        OutBanners.Compose([.. OutBanners.Resolve(OutBanners.Shop(Counter, visit.LayoutIndex)), .. items]);
}
