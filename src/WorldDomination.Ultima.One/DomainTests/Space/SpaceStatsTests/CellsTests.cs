using WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceStatsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceStatsTests;

public sealed class CellsTests
{
    [Fact]
    public void Cells_GivenOwnedItemsAndStats_ShouldLayOutDotLeadersAndHighlightTheReadiedEntry()
    {
        // Arrange.
        byte[] record = Record();
        SpaceStatsFixture.Text(record, 0, "Ace");
        Word(record, 0x10, 1);
        Word(record, 0x12, 2);
        Word(record, 0x14, 1);
        Word(record, 0x16, 123);
        Word(record, 0x1a, 45);
        Word(record, 0x22, 9);
        Word(record, 0x24, 1234);
        Word(record, 0x26, 2500);
        Word(record, 0xa6, 7);
        Word(record, 0x2e, 1);
        Word(record, 0x56, 1);
        Word(record, 0x64, 3);
        Word(record, 0x4c, 1);

        // Act.
        var stats = new SpaceStats(record);

        // Assert.
        stats.Cells.ShouldBe(
        [
            .. Header,
            new(2, 2, SpaceTexts.Player + "Ace", SpaceTextColor.Plain),
            new(2, 3, SpaceTexts.Level + "3" + SpaceTexts.Female + "Elf Wizard", SpaceTextColor.Plain),
            new(2, 5, "Hit Points....123", SpaceTextColor.Normal),
            new(2, 6, "Agility........45", SpaceTextColor.Normal),
            new(2, 7, "Intelligence....9", SpaceTextColor.Normal),
            new(2, 8, Entry(SpaceTexts.Copper, 4), SpaceTextColor.Normal),
            new(2, 9, Entry(SpaceTexts.Silver, 3), SpaceTextColor.Normal),
            new(2, 10, Entry(SpaceTexts.Gold, 12), SpaceTextColor.Normal),
            new(2, 11, Entry(SpaceTexts.Vessels, 7), SpaceTextColor.Normal),
            new(2, 12, Entry("Leather armor", 1), SpaceTextColor.Highlight),
            new(2, 13, Entry("Mace", 3), SpaceTextColor.Normal),
            new(2, 14, "Red Gem.........1", SpaceTextColor.Normal)
        ]);
        stats.HasNextPage.ShouldBeFalse();
    }

    [Fact]
    public void Cells_GivenMoreThanTwentySixEntries_ShouldWrapColumnsAndPageWithAMoreMarker()
    {
        // Arrange.
        byte[] record = Record();
        for (int index = 0; index < 7; index++)
        {
            Word(record, 0x16 + 2 * index, (short)(index + 1));
        }

        for (int index = 1; index < 16; index++)
        {
            Word(record, 0x60 + 2 * index, (short)index);
        }

        for (int index = 1; index < 6; index++)
        {
            Word(record, 0x54 + 2 * index, 1);
        }

        var stats = new SpaceStats(record);

        // Act.
        var first = stats.Cells.Where(cell => cell.Row >= 5).ToList();
        bool more = stats.HasNextPage;
        var glyphs = stats.Glyphs;
        stats.NextPage();
        var second = stats.Cells.Where(cell => cell.Row >= 5).ToList();

        // Assert.
        more.ShouldBeTrue();
        first.Count(cell => cell is { Column: 2, Row: <= 17 }).ShouldBe(13);
        first.Where(cell => cell.Column == 19).Select(cell => cell.Row).ShouldBe(Enumerable.Range(5, 13));
        first.Single(cell => cell.Row == 19 && cell.Column == 17).Text.ShouldBe(SpaceTexts.More);
        glyphs.ShouldBe([new(13, 0, true), new(25, 0, false), new(16, 19, true), new(23, 19, false)]);
        first.Single(cell => cell.Column == 19 && cell.Row == 5).Text.ShouldBe(Entry("Mace", 2));
        first.Single(cell => cell.Column == 19 && cell.Row == 17).Text.ShouldBe(Entry("Phazor", 14));
        second.Count.ShouldBe(7 + 5 + 15 - 26);
        second.First().ShouldBe(new(2, 5, Entry("Blaster", 15), SpaceTextColor.Normal));
        second.ShouldAllBe(cell => cell.Column == 2);
        stats.HasNextPage.ShouldBeFalse();
    }

    [Fact]
    public void Cells_GivenZeroValuesAndWords_ShouldSkipZeroValuesAndPrintWordsUnsigned()
    {
        // Arrange.
        byte[] record = Record();
        Word(record, 0x16, -1);
        Word(record, 0x1c, 0);
        Word(record, 0x1e, 9999);

        // Act.
        var cells = new SpaceStats(record).Cells
            .Where(cell => cell.Row >= 5).Select(cell => cell.Text).ToList();

        // Assert.
        cells.ShouldBe(["Hit Points...65535", "Charisma.....9999"]);
    }
}
