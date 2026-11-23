using System.Text;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

// SPACE Z)tats (662f via 3d6d): header, two 13-row columns of dot-leader entries, paging and dismissal.
public sealed class SpaceStatsTests
{
    // 6586/656b: the name, dots out to thirteen columns, then the number in four columns with dot leaders.
    private static string Entry(int offset, int value) =>
        SpaceFlightFixture.Text(offset).PadRight(13, '.') + value.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4, '.');

    private static readonly SpaceTextCell[] Header =
    [
        new(13, 0, "►", SpaceTextColor.Accent),
        new(14, 0, SpaceFlightFixture.Text(SpaceTexts.Inventory), SpaceTextColor.Normal),
        new(25, 0, "◄", SpaceTextColor.Accent)
    ];

    [Fact]
    public void Cells_OwnedItemsAndStats_LayOutDotLeadersAndHighlightTheReadiedEntry()
    {
        // Arrange.
        byte[] record = Record();
        Text(record, 0, "Ace");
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
        var stats = new SpaceStats(record, SpaceFlightFixture.Assets(VideoAdapter.Cga));

        // Assert.
        stats.Cells.ShouldBe(
        [
            .. Header,
            new(2, 2, SpaceFlightFixture.Text(SpaceTexts.Player) + "Ace", SpaceTextColor.Plain),
            new(2, 3, SpaceFlightFixture.Text(SpaceTexts.Level) + "3" + SpaceFlightFixture.Text(SpaceTexts.Female) + "Elf Wizard", SpaceTextColor.Plain),
            new(2, 5, "Hit Points....123", SpaceTextColor.Normal),
            new(2, 6, "Agility........45", SpaceTextColor.Normal),
            new(2, 7, "Intelligence....9", SpaceTextColor.Normal),
            new(2, 8, Entry(SpaceTexts.Copper, 4), SpaceTextColor.Normal),
            new(2, 9, Entry(SpaceTexts.Silver, 3), SpaceTextColor.Normal),
            new(2, 10, Entry(SpaceTexts.Gold, 12), SpaceTextColor.Normal),
            new(2, 11, Entry(SpaceTexts.Vessels, 7), SpaceTextColor.Normal),
            new(2, 12, "Armor 1.........1", SpaceTextColor.Highlight),
            new(2, 13, "Weapon 2........3", SpaceTextColor.Normal),
            new(2, 14, "Red Gem.........1", SpaceTextColor.Normal)
        ]);
        stats.HasNextPage.ShouldBeFalse();
    }

    [Fact]
    public void Cells_MoreThanTwentySixEntries_WrapColumnsAndPageWithAMoreMarker()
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

        var stats = new SpaceStats(record, SpaceFlightFixture.Assets(VideoAdapter.Ega));

        // Act.
        var first = stats.Cells.Where(cell => cell.Row >= 5).ToList();
        bool more = stats.HasNextPage;
        stats.NextPage();
        var second = stats.Cells.Where(cell => cell.Row >= 5).ToList();

        // Assert.
        more.ShouldBeTrue();
        first.Count(cell => cell is { Column: 2, Row: <= 17 }).ShouldBe(13);
        first.Where(cell => cell.Column == 19).Select(cell => cell.Row).ShouldBe(Enumerable.Range(5, 13));
        first.Single(cell => cell.Row == 19 && cell.Column == 17).Text.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.More));
        first.Single(cell => cell.Row == 19 && cell.Column == 16).Text.ShouldBe("►");
        first.Single(cell => cell.Row == 19 && cell.Column == 23).Text.ShouldBe("◄");
        first.Single(cell => cell.Column == 19 && cell.Row == 5).Text.ShouldBe("Weapon 2........2");
        first.Single(cell => cell.Column == 19 && cell.Row == 17).Text.ShouldBe("Weapon 14......14");
        second.Count.ShouldBe(7 + 5 + 15 - 26);
        second.First().ShouldBe(new(2, 5, "Weapon 15......15", SpaceTextColor.Normal));
        second.ShouldAllBe(cell => cell.Column == 2);
        stats.HasNextPage.ShouldBeFalse();
    }

    [Fact]
    public void Cells_ZeroValuesAreSkippedAndWordsPrintUnsigned()
    {
        // Arrange.
        byte[] record = Record();
        Word(record, 0x16, -1);
        Word(record, 0x1c, 0);
        Word(record, 0x1e, 9999);

        // Act.
        var cells = new SpaceStats(record, SpaceFlightFixture.Assets(VideoAdapter.Cga)).Cells
            .Where(cell => cell.Row >= 5).Select(cell => cell.Text).ToList();

        // Assert.
        cells.ShouldBe(["Hit Points...65535", "Charisma.....9999"]);
    }

    [Fact]
    public void Name_PointerOutsideTheLayout_IsEmpty()
    {
        // Arrange.
        byte[] exe = SpaceFlightFixture.Executable();
        SpaceFlightFixture.Word(exe, 0x74d0 + 0x14a6, unchecked((short)0xffff));
        var assets = SpaceAssets.Load(VideoAdapter.Cga, (name, size) => name == "SPACE.EXE" ? exe : new byte[size]);

        // Act.
        string missing = assets.Name(0x14a6, 0);
        string present = assets.Name(0x14a6, 1);

        // Assert.
        missing.ShouldBeEmpty();
        present.ShouldBe("Elf");
    }

    [Fact]
    public void PollStats_FlightView_ShowsTheScreenOverAClearedViewUntilSpaceThenRedraws()
    {
        // Arrange.
        var visit = Start(Record());
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.CopyPixels(pixels);
        byte ship = pixels[90 * 320 + 260];

        // Act.
        SpaceFlightSessionTests.Poll(visit, (byte)'z');
        visit.CopyPixels(pixels);
        byte cleared = pixels[90 * 320 + 260];
        bool ignored = visit.PollStats(() => (byte)'x');
        bool stillShowing = visit.ShowingStats;
        bool readDuringStats = false;
        bool advanced = visit.BeginPoll(() =>
        {
            readDuringStats = true;
            return 0;
        });
        bool closed = visit.PollStats(() => (byte)' ');
        visit.CopyPixels(pixels);

        // Assert.
        ship.ShouldNotBe((byte)0);
        cleared.ShouldBe((byte)0);
        visit.Message.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.Ztats));
        ignored.ShouldBeFalse();
        stillShowing.ShouldBeTrue();
        advanced.ShouldBeFalse();
        readDuringStats.ShouldBeFalse();
        closed.ShouldBeTrue();
        visit.ShowingStats.ShouldBeFalse();
        pixels[90 * 320 + 260].ShouldBe(ship);
        visit.Fuel.ShouldBe((short)321);
    }

    [Fact]
    public void PollStats_ManyEntries_NextPageKeepsTheHeaderAndEnterClosesTheLast()
    {
        // Arrange.
        byte[] record = Record();
        for (int index = 1; index < 16; index++)
        {
            Word(record, 0x60 + 2 * index, 1);
        }

        for (int index = 1; index < 11; index++)
        {
            Word(record, 0x80 + 2 * index, 1);
        }

        for (int index = 1; index < 6; index++)
        {
            Word(record, 0x54 + 2 * index, 1);
        }

        var visit = Start(record);
        SpaceFlightSessionTests.Poll(visit, (byte)'Z');
        bool pageOneMore = visit.StatsCells.Any(cell => cell.Text == SpaceFlightFixture.Text(SpaceTexts.More));

        // Act.
        bool next = visit.PollStats(() => (byte)' ');
        var second = visit.StatsCells;
        bool secondMore = second.Any(cell => cell.Text == SpaceFlightFixture.Text(SpaceTexts.More));
        bool closed = visit.PollStats(() => (byte)'\r');

        // Assert.
        pageOneMore.ShouldBeTrue();
        next.ShouldBeTrue();
        second.Select(cell => cell.Text).ShouldContain(SpaceFlightFixture.Text(SpaceTexts.Inventory));
        secondMore.ShouldBeFalse();
        second.Count(cell => cell.Row >= 5).ShouldBe(30 - 26);
        closed.ShouldBeTrue();
        visit.ShowingStats.ShouldBeFalse();
    }

    [Fact]
    public void PollStats_FrontView_ReturnsToTheCockpit()
    {
        // Arrange.
        var visit = Start(Record());
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => (byte)'Z', () => { });

        // Act.
        bool showing = visit.ShowingStats;
        bool closed = visit.PollStats(() => (byte)' ');

        // Assert.
        showing.ShouldBeTrue();
        closed.ShouldBeTrue();
        visit.ShowingStats.ShouldBeFalse();
        visit.IsFrontView.ShouldBeTrue();
        visit.Message.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.Ztats));
    }

    [Theory]
    [InlineData(VideoAdapter.Cga, SpaceTextColor.Plain, 3)]
    [InlineData(VideoAdapter.Cga, SpaceTextColor.Accent, 2)]
    [InlineData(VideoAdapter.Cga, SpaceTextColor.Highlight, 1)]
    [InlineData(VideoAdapter.Cga, SpaceTextColor.Normal, 3)]
    [InlineData(VideoAdapter.Ega, SpaceTextColor.Plain, 15)]
    [InlineData(VideoAdapter.Ega, SpaceTextColor.Accent, 1)]
    [InlineData(VideoAdapter.Tandy, SpaceTextColor.Highlight, 12)]
    [InlineData(VideoAdapter.Tandy, SpaceTextColor.Normal, 11)]
    public void ColorIndex_FollowsThePerAdapterSlots(VideoAdapter adapter, SpaceTextColor color, int expected)
    {
        // Arrange.
        var visit = Start(Record(), adapter);

        // Act.
        int index = visit.ColorIndex(color);

        // Assert.
        index.ShouldBe(expected);
    }

    private static SpaceFlightSession Start(byte[] record, VideoAdapter adapter = VideoAdapter.Cga) =>
        SpaceFlightSession.Start(
            new(new(new(adapter, 4), new PlayerRecord(record))),
            () => SpaceFlightFixture.Assets(adapter),
            out _).ShouldNotBeNull();

    private static byte[] Record()
    {
        var bytes = new byte[PlayerRecord.Size];
        Word(bytes, 0x34, 39);
        Word(bytes, 0x36, 39);
        Word(bytes, 0xb0, 321);
        Word(bytes, 0xb2, 654);
        return bytes;
    }

    private static void Word(byte[] bytes, int offset, int value) =>
        SpaceFlightFixture.Word(bytes, offset, unchecked((short)value));

    private static void Text(byte[] bytes, int offset, string text) =>
        Encoding.ASCII.GetBytes(text, bytes.AsSpan(offset));
}
