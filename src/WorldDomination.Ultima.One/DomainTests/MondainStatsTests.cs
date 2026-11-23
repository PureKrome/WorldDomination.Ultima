using System.Text;
using WorldDomination.Ultima.One.Domain.Mondain;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>Z)tats (478e) and its helpers 40e9, 461c, 4645, 468f, 46ca and 46e5.</summary>
public sealed class MondainStatsTests
{
    private const int Data = MondainTests.Data;

    [Fact]
    public void Ztats_PrintsTheCommandAndKeepsTheScreensForOneCommand()
    {
        // Arrange.
        var encounter = Begin(Player());

        // Act.
        var action = encounter.Ztats();
        var screens = encounter.Stats;
        string echo = encounter.Messages[0];
        encounter.Pass();

        // Assert.
        action.ShouldBe(MondainAction.Ztats);
        echo.ShouldBe("Ztats");
        screens.ShouldNotBeNull().Pages.Count.ShouldBe(1);
        encounter.Stats.ShouldBeNull();
    }

    [Fact]
    public void Pages_Header_ShowsTitleNameLevelSexRaceAndClass()
    {
        // Arrange.
        var encounter = Begin(Player());

        // Act.
        encounter.Ztats();
        var runs = encounter.Stats!.Pages[0].Runs;

        // Assert. 478e: title brackets at columns 13 and 25, then the two bright lines at (2,2) and (2,3).
        runs.Take(5).Select(run => (run.Column, run.Row, run.Text, run.Ink)).ShouldBe(
            [
                (13, 0, "►", MondainInk.Text),
                (14, 0, " Inventory ", MondainInk.Text),
                (25, 0, "◄", MondainInk.Text),
                (2, 2, "Player: Ada", MondainInk.Bright),
                (2, 3, "A Level 2 Female Elf Wizard", MondainInk.Bright)
            ]);
    }

    [Fact]
    public void Pages_Entries_AreDotLeadersWithDotPaddedNumbers()
    {
        // Arrange.
        var encounter = Begin(Player());

        // Act.
        encounter.Ztats();
        var entries = encounter.Stats!.Pages[0].Runs.Skip(5).ToList();

        // Assert. Zero stats are skipped; names pad to 13 with dots and numbers to 4 (46e5, 461c, 46ca).
        entries.Take(3).Select(run => (run.Column, run.Row, run.Text)).ShouldBe(
            [
                (2, 5, "Hit Points....100"),
                (2, 6, "Strength.......30"),
                (2, 7, "Agility........99")
            ]);
    }

    [Fact]
    public void Pages_Coins_SplitIntoCopperSilverAndGold()
    {
        // Arrange. 1234 copper is 12 gold crowns, 3 silver pieces and 4 copper pence (0x207c).
        var encounter = Begin(Player());

        // Act.
        encounter.Ztats();
        var texts = encounter.Stats!.Pages[0].Runs.Select(run => run.Text).ToList();

        // Assert.
        texts.ShouldContain("Copper pence....4");
        texts.ShouldContain("Silver pieces...3");
        texts.ShouldContain("Gold crowns....12");
        texts.ShouldContain("Enemy vessels...3");
    }

    [Fact]
    public void Pages_ReadiedItem_IsHighlightedAndOnlyOwnedItemsAppear()
    {
        // Arrange.
        var encounter = Begin(Player());

        // Act.
        encounter.Ztats();
        var runs = encounter.Stats!.Pages[0].Runs;

        // Assert.
        var armour = runs.Single(run => run.Text.StartsWith("Leather"));
        armour.Ink.ShouldBe(MondainInk.Highlight);
        armour.Text.ShouldBe("Leather.........1");
        runs.Any(run => run.Text.StartsWith("Chain")).ShouldBeFalse();
        runs.Single(run => run.Text.StartsWith("Missile")).Ink.ShouldBe(MondainInk.Text);
    }

    [Fact]
    public void Pages_Cells_FillTwoColumnsOfThirteenRows()
    {
        // Arrange.
        byte[] player = Player();
        for (int spell = 1; spell <= 10; spell++)
        {
            MondainTests.Word(player, 0x80 + spell * 2, 1);
        }

        var encounter = Begin(player);

        // Act.
        encounter.Ztats();
        var cells = encounter.Stats!.Pages[0].Runs.Skip(5).Select(run => (run.Column, run.Row)).ToList();

        // Assert. 468f: entry n sits at column 2 or 21 (n > 12) and row 5 + n % 13.
        cells[0].ShouldBe((2, 5));
        cells[12].ShouldBe((2, 17));
        cells[13].ShouldBe((21, 5));
        cells[14].ShouldBe((21, 6));
    }

    [Fact]
    public void Pages_MoreThanTwentySixEntries_BreakWithTheMoreTitle()
    {
        // Arrange. Fifteen weapons and ten spells push the list past 26 rows.
        byte[] player = Player();
        for (int weapon = 1; weapon <= 15; weapon++)
        {
            MondainTests.Word(player, 0x60 + weapon * 2, 1);
        }

        for (int spell = 1; spell <= 10; spell++)
        {
            MondainTests.Word(player, 0x80 + spell * 2, 1);
        }

        var encounter = Begin(player);

        // Act.
        encounter.Ztats();
        var pages = encounter.Stats!.Pages;

        // Assert. 46e5 calls 4645 on the 27th entry, then restarts the counter; the header stays.
        pages.Count.ShouldBe(2);
        pages[0].More.ShouldBeTrue();
        pages[0].Runs.TakeLast(3).Select(run => (run.Column, run.Row, run.Text)).ShouldBe(
            [(16, 19, "►"), (17, 19, " More "), (23, 19, "◄")]);
        pages[0].Runs.Count(run => run.Row >= 5 && run.Row < 19).ShouldBe(26);
        pages[1].More.ShouldBeFalse();
        pages[1].Runs[3].Text.ShouldBe("Player: Ada");
        pages[1].Runs.Skip(5).First().Row.ShouldBe(5);
    }

    [Fact]
    public void Pages_NegativeWord_PrintsAsUnsigned()
    {
        // Arrange. 390f prints an unsigned word.
        byte[] player = Player();
        MondainTests.Word(player, 0x1a, -1);
        var encounter = Begin(player);

        // Act.
        encounter.Ztats();

        // Assert.
        encounter.Stats!.Pages[0].Runs.Select(run => run.Text).ShouldContain("Agility......65535");
    }

    [Fact]
    public void Ztats_RestartsTheGemGlow()
    {
        // Arrange. The redraw after Z (DS:204e) sets the glow back to its first frame.
        var encounter = Begin(Player());
        encounter.Refuse(MondainRefusal.Hyperjump);
        encounter.PollWithoutKey();
        encounter.PollWithoutKey();
        encounter.PollWithoutKey();
        int midCycle = encounter.DisplayTileAt(new(14, 4));

        // Act.
        encounter.Ztats();

        // Assert.
        midCycle.ShouldBe(8);
        encounter.DisplayTileAt(new(14, 4)).ShouldBe(6);
    }

    private static MondainSession Begin(byte[] player)
    {
        byte[] exe = MondainTests.Executable(new(4, 4), new(7, 7), 800);
        Place(exe);
        return MondainTests.Start(exe, player);
    }

    private static byte[] Player()
    {
        byte[] player = MondainTests.Player(100, 800);
        Encoding.ASCII.GetBytes("Ada").CopyTo(player, 0);
        MondainTests.Word(player, 0x10, 1);
        MondainTests.Word(player, 0x12, 2);
        MondainTests.Word(player, 0x14, 1);
        MondainTests.Word(player, 0x24, 1234);
        MondainTests.Word(player, 0x26, 1999);
        MondainTests.Word(player, 0xa6, 3);
        MondainTests.Word(player, 0x54 + 2, 1);
        MondainTests.Word(player, 0x2e, 1);
        MondainTests.Word(player, 0x80 + 3 * 2, 2);
        return player;
    }

    private static void Place(byte[] exe)
    {
        (int Offset, string Text)[] strings =
        [
            (0x1f56, " More "), (0x1f5d, "Ztats"), (0x1f63, " Inventory "), (0x1f6f, "Player: "), (0x1f78, "A Level "),
            (0x1f81, " Male "), (0x1f88, " Female "), (0x1f91, "Copper pence."), (0x1f9f, "Silver pieces"),
            (0x1fad, "Gold crowns.."), (0x1fbb, "Enemy vessels"), (0xa82, "Press Space to continue: "),
            (0x1100, "Dwarf"), (0x1110, "Elf"), (0x1120, "Wizard"), (0x1130, "Hit Points"), (0x1140, "Strength"),
            (0x1150, "Agility"), (0x1160, "Leather"), (0x1170, "Chain"), (0x1180, "Missile"), (0x1190, "Dagger")
        ];
        foreach (var (offset, text) in strings)
        {
            Encoding.ASCII.GetBytes(text).CopyTo(exe, Data + offset);
        }

        (int Table, int Index, int Target)[] pointers =
        [
            (0xe30, 0, 0x1100), (0xe30, 1, 0x1110), (0xe54, 2, 0x1120), (0xe9e, 0, 0x1130), (0xe9e, 1, 0x1140),
            (0xe9e, 2, 0x1150), (0xf5c, 1, 0x1160), (0xf5c, 2, 0x1170), (0xf04, 3, 0x1180), (0xd72, 1, 0x1190)
        ];
        foreach (var (table, index, target) in pointers)
        {
            MondainTests.Word(exe, Data + table + index * 2, target);
        }

        // Weapons 2-15, spells 1-10 and the rest reuse one name so the long lists have text.
        for (int weapon = 2; weapon <= 15; weapon++)
        {
            MondainTests.Word(exe, Data + 0xd72 + weapon * 2, 0x1190);
        }

        for (int spell = 1; spell <= 10; spell++)
        {
            if (spell != 3)
            {
                MondainTests.Word(exe, Data + 0xf04 + spell * 2, 0x1180);
            }
        }
    }
}
