using System.Text;
using WorldDomination.Ultima.One.Domain.Mondain;

namespace WorldDomination.Ultima.One.DomainTests;

/// <summary>Z)tats (478e) and its helpers 40e9, 461c, 4645, 468f, 46ca and 46e5.</summary>
public sealed class MondainStatsTests
{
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
        runs.Take(3).Select(run => (run.Column, run.Row, run.Text, run.Ink)).ShouldBe(
            [
                (14, 0, " Inventory ", MondainInk.Text),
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
        var entries = encounter.Stats!.Pages[0].Runs.Skip(3).ToList();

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
        var armour = runs.Single(run => run.Text.StartsWith("Leather armor"));
        armour.Ink.ShouldBe(MondainInk.Highlight);
        armour.Text.ShouldBe("Leather armor...1");
        runs.Any(run => run.Text.StartsWith("Chain mail")).ShouldBeFalse();
        runs.Single(run => run.Text.StartsWith("Magic Missile")).Ink.ShouldBe(MondainInk.Text);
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
        var cells = encounter.Stats!.Pages[0].Runs.Skip(3).Select(run => (run.Column, run.Row)).ToList();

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
        pages[0].Runs.TakeLast(1).Select(run => (run.Column, run.Row, run.Text)).ShouldBe([(17, 19, " More ")]);
        pages[0].Caps.ShouldBe([new(13, 0, true), new(25, 0, false), new(16, 19, true), new(23, 19, false)]);
        pages[0].Runs.Count(run => run.Row >= 5 && run.Row < 19).ShouldBe(26);
        pages[1].More.ShouldBeFalse();

        // 4645 erases the title band (3bf6) and the list area after Space, so the next page has no " More " title.
        pages[1].Caps.ShouldBe([new(13, 0, true), new(25, 0, false)]);
        pages[1].Runs.Select(run => run.Text).ShouldNotContain(" More ");
        pages[1].Runs[1].Text.ShouldBe("Player: Ada");
        pages[1].Runs.Skip(3).First().Row.ShouldBe(5);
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
        // Arrange. 21d4 sets DS:204e; the redraw runs in 21f9 after the screens and sets the glow back to its first frame.
        var encounter = Begin(Player());
        encounter.Refuse(MondainRefusal.Hyperjump);
        encounter.PollWithoutKey();
        encounter.PollWithoutKey();
        encounter.PollWithoutKey();
        int midCycle = encounter.DisplayTileAt(new(14, 4));

        // Act.
        encounter.Ztats();
        int duringScreens = encounter.DisplayTileAt(new(14, 4));
        encounter.ResumeAfterZtats();

        // Assert.
        midCycle.ShouldBe(8);
        duringScreens.ShouldBe(9); // The command's own poll advanced the cycle; no redraw yet.
        encounter.DisplayTileAt(new(14, 4)).ShouldBe(6);
    }

    private static MondainSession Begin(byte[] player)
    {
        var exe = MondainTests.Fixture(new(4, 4), new(7, 7), 800);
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
}
