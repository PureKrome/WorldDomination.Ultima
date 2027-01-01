using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceStatsFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class PollStatsTests
{
    [Fact]
    public void PollStats_GivenTheFlightView_ShouldShowTheScreenOverAClearedViewUntilSpaceThenRedraw()
    {
        // Arrange.
        var visit = Start(Record());
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.CopyPixels(pixels);
        byte ship = pixels[90 * 320 + 260];

        // Act.
        SpaceFlightSessionFixture.Poll(visit, (byte)'z');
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
        visit.Message.ShouldBe(SpaceTexts.Ztats);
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
    public void PollStats_GivenManyEntries_ShouldKeepTheHeaderOnTheNextPageAndCloseTheLastOnEnter()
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
        SpaceFlightSessionFixture.Poll(visit, (byte)'Z');
        bool pageOneMore = visit.StatsCells.Any(cell => cell.Text == SpaceTexts.More);

        // Act.
        bool next = visit.PollStats(() => (byte)' ');
        var second = visit.StatsCells;
        bool secondMore = second.Any(cell => cell.Text == SpaceTexts.More);
        bool closed = visit.PollStats(() => (byte)'\r');

        // Assert.
        pageOneMore.ShouldBeTrue();
        next.ShouldBeTrue();
        second.Select(cell => cell.Text).ShouldContain(SpaceTexts.Inventory);
        secondMore.ShouldBeFalse();
        second.Count(cell => cell.Row >= 5).ShouldBe(30 - 26);
        closed.ShouldBeTrue();
        visit.ShowingStats.ShouldBeFalse();
    }

    [Fact]
    public void PollStats_GivenTheFrontView_ShouldReturnToTheCockpit()
    {
        // Arrange.
        var visit = Start(Record());
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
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
        visit.Message.ShouldBe(SpaceTexts.Ztats);
    }
}
