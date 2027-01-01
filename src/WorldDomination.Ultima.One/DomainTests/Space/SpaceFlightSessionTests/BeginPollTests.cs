using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceFlightSessionFixture;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceSectorTravelFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

public sealed class BeginPollTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, 3)]
    [InlineData(VideoAdapter.Ega, 15)]
    [InlineData(VideoAdapter.Tandy, 15)]
    public void BeginPoll_GivenThrustThenCoast_ShouldLandOnlyWhenTheSceneOverlaps(VideoAdapter adapter, int white)
    {
        // Arrange.
        var departure = Departure(adapter);
        var visit = SpaceFlightSessionFixture.Start(departure);
        var frame = new byte[SpaceFlightSession.PixelCount];
        visit.CopyPixels(frame);
        int startingShip = frame[90 * 320 + 260];
        int startingEarth = frame[90 * 320 + 75];
        int fuelWhenSampled = -1;

        // Act.
        _ = visit.BeginPoll(() =>
        {
            fuelWhenSampled = visit.Fuel;
            return 3;
        });
        int fuelBeforeWait = visit.Fuel;
        _ = visit.FinishPoll();
        for (int i = 0; i < 183; i++)
        {
            Poll(visit, 0);
        }

        bool prematurelyLanded = visit.PendingReturn is not null;
        bool readAfterLanding = false;
        _ = visit.BeginPoll(() =>
        {
            readAfterLanding = true;
            return 4;
        });

        // Assert.
        startingShip.ShouldBe(white);
        startingEarth.ShouldBe(1);
        fuelWhenSampled.ShouldBe(321);
        fuelBeforeWait.ShouldBe(321);
        prematurelyLanded.ShouldBeFalse();
        readAfterLanding.ShouldBeFalse();
        var transfer = visit.PendingReturn.ShouldNotBeNull();
        transfer.Handoff.ShouldBe(departure.Transfer.Handoff);
        var expected = departure.Transfer.Record.Bytes.ToArray();
        SpaceFlightFixture.Word(expected, 0xb0, 316);
        transfer.Record.Bytes.ToArray().ShouldBe(expected);
    }

    [Fact]
    public void BeginPoll_GivenTheThrustExpires_ShouldEraseTheOldExhaustWithoutLeavingPixels()
    {
        // Arrange.
        var visit = SpaceFlightSessionFixture.Start(Departure(VideoAdapter.Cga));
        var frame = new byte[SpaceFlightSession.PixelCount];
        Poll(visit, 3);

        // Act.
        Poll(visit, 0);
        visit.CopyPixels(frame);
        int initialPlume = frame[94 * 320 + 278];
        Poll(visit, 0);
        visit.CopyPixels(frame);
        int erasedPlume = frame[94 * 320 + 278];
        for (int i = 0; i < 8; i++)
        {
            Poll(visit, 0);
        }

        visit.CopyPixels(frame);

        // Assert.
        initialPlume.ShouldBe(2);
        erasedPlume.ShouldBe(0);
        frame[94 * 320 + 270].ShouldBe((byte)0);
        frame[94 * 320 + 269].ShouldBe((byte)0);
        frame[90 * 320 + 250].ShouldBe((byte)3);
    }

    [Fact]
    public void BeginPoll_GivenAMatchedEmptyBerth_ShouldServiceAndSwitchToTheParkedShip()
    {
        // Arrange.
        var visit = SpaceFlightSessionFixture.Start(Departure(VideoAdapter.Tandy));

        // Act.
        FlyToBerth(visit);
        (short fuel, short shields) replenished = (visit.Fuel, visit.Shields);
        Poll(visit, 3);
        bool refused = visit.MessageLines.Contains(SpaceTexts.PortUnavailable);
        Poll(visit, 1);
        bool chosen = visit.MessageLines.Contains(SpaceTexts.InThe + SpaceTexts.BerthSides[0] + SpaceTexts.ShipSuffix);
        (short fuel, short shields) switched = (visit.Fuel, visit.Shields);
        Poll(visit, (byte)'V');
        string berthView = visit.Message;
        Poll(visit, 4);
        Poll(visit, 0);

        // Assert.
        replenished.ShouldBe(((short)1000, (short)1000));
        refused.ShouldBeTrue();
        chosen.ShouldBeTrue();
        switched.ShouldBe(((short)5000, (short)1000));
        berthView.ShouldBe(SpaceTexts.ViewLockedDock);
        visit.IsFrontView.ShouldBeFalse();
        visit.Fuel.ShouldBe((short)4995);
        visit.PendingReturn.ShouldBeNull();
    }

    [Fact]
    public void BeginPoll_GivenNoKey_ShouldDrawTheCursorFramesInTurnAndBlankThemOnAKeyThenRestartAtOne()
    {
        // Arrange.
        var visit = SpaceFurnitureFixture.Start(654, 321);
        var frames = new List<string>();

        // Act.
        for (int i = 0; i < 5; i++)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
            frames.Add(Convert.ToHexString([.. visit.Cursor!.Rows]));
        }

        SpaceFlightSessionFixture.Poll(visit, (byte)'N');
        var afterKey = visit.Cursor;
        SpaceFlightSessionFixture.Poll(visit, 0);

        // Assert.
        frames.ShouldBe([
            "663C186666183C66",
            "3C1866242466183C",
            "1866243C3C246618",
            "6624181818183C66",
            "663C186666183C66"]);
        afterKey.ShouldBeNull();
        Convert.ToHexString([.. visit.Cursor!.Rows]).ShouldBe("3C1866242466183C");
        visit.Cursor.Row.ShouldBe(24);
        visit.Cursor.Column.ShouldBe(1);
    }

    [Fact]
    public void BeginPoll_GivenAKeyLoop_ShouldMarkTheLastRowAndScrollTheMarkerWithTheCommandText()
    {
        // Arrange.
        var visit = SpaceFurnitureFixture.Start(654, 321);

        // Act.
        _ = visit.BeginPoll(() => 0);
        var waiting = visit.PromptMarkers.ToArray();
        _ = visit.FinishPoll();
        SpaceFlightSessionFixture.Poll(visit, (byte)'N');

        // Assert.
        waiting.ShouldBe([false, false, false, true]);
        visit.PromptMarkers.ShouldBe([false, false, true, false]);
    }

    [Fact]
    public void BeginPoll_GivenANonCenterStationWithoutParkedShips_ShouldServiceWithoutSelection()
    {
        // Arrange.
        var visit = SpaceSectorTravelFixture.Start(321);
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
        JumpWest(visit);
        PollFront(visit, (byte)'V');
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.CopyPixels(pixels);

        // Act.
        SpaceFlightSessionFixture.Poll(visit, 1);
        SpaceFlightSessionFixture.Poll(visit, 3);
        for (int i = 0; i < 1; i++)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        SpaceFlightSessionFixture.Poll(visit, 4);
        SpaceFlightSessionFixture.Poll(visit, 2);
        for (int i = 0; i < 80 && visit.Fuel < 1000; i++)
        {
            SpaceFlightSessionFixture.Poll(visit, 0);
        }

        // Assert.
        pixels[91 * 320 + 178].ShouldBe((byte)3);
        pixels[100 * 320 + 200].ShouldBe((byte)0);
        visit.Message.ShouldBe(SpaceTexts.Docked);
        visit.Fuel.ShouldBe((short)1000);
        visit.Shields.ShouldBe((short)1000);
        visit.StatusCells.ShouldContain(new SpaceTextCell(36, 24, "   0", SpaceTextColor.Normal)); // 63f9 without a ship choice.
        SpaceFlightSessionFixture.Poll(visit, 4);
        visit.Fuel.ShouldBe((short)995);
    }
}
