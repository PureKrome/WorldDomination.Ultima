using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SpaceFlightSessionTests
{
    [Theory]
    [InlineData(VideoAdapter.Cga, 3)]
    [InlineData(VideoAdapter.Ega, 15)]
    [InlineData(VideoAdapter.Tandy, 15)]
    public void BeginPoll_ThrustThenCoast_LandsOnlyWhenSceneOverlaps(VideoAdapter adapter, int white)
    {
        // Arrange.
        var departure = Departure(adapter);
        var visit = Start(departure);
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
    public void BeginPoll_ThrustExpires_ErasesOldExhaustWithoutLeavingPixels()
    {
        // Arrange.
        var visit = Start(Departure(VideoAdapter.Cga));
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
    public void DrawShip_EgaOverColorWithClearReadPlane_XorsAllPlanesWithoutReportingOverlap()
    {
        // Arrange.
        const int x = 140, y = 70;
        var scene = new SpaceFlightScene(SpaceFlightFixture.Assets(VideoAdapter.Ega));
        var frame = new byte[SpaceFlightSession.PixelCount];
        // The star sprite at (138, 67) lights (140, 70) with its second slot (EGA colour 14).
        scene.DrawScenery(new((138, 67), (200, 100)), home: true);

        // Act.
        bool first = scene.DrawShip(0, SpaceHeading.Left, x, y);
        scene.CopyPixels(frame);
        int combined = frame[y * 320 + x];
        bool second = scene.DrawShip(0, SpaceHeading.Left, x, y);
        scene.CopyPixels(frame);

        // Assert.
        first.ShouldBeFalse();
        combined.ShouldBe(1);
        second.ShouldBeTrue();
        frame[y * 320 + x].ShouldBe((byte)14);
    }

    [Fact]
    public void FinishPoll_EmptyKeyboard_SuppliesPassOnlyOnPoll1500()
    {
        // Arrange.
        var visit = Start(Departure(VideoAdapter.Cga));

        // Act.
        for (int i = 0; i < 1499; i++)
        {
            Poll(visit, 0);
        }

        string beforeTimeout = visit.Message;
        Poll(visit, 0);
        string atTimeout = visit.Message;
        Poll(visit, 0x1b);

        // Assert.
        beforeTimeout.ShouldBeEmpty();
        atTimeout.ShouldBe(SpaceTexts.Pass);
        visit.PendingReturn.ShouldBeNull();
        visit.Fuel.ShouldBe((short)321);
    }

    [Fact]
    public void BeginPoll_MatchedEmptyBerth_ServicesAndSwitchesToParkedShip()
    {
        // Arrange.
        var visit = Start(Departure(VideoAdapter.Tandy));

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
    public void StatusCells_FatalDocking_ShowsHpAndFoodInTheShieldAndFuelSlots()
    {
        // Arrange. A ship type below 4 cannot dock: 0f25 zeroes HP and food and 62d8/6343 print them in red.
        var departure = Departure(VideoAdapter.Tandy);
        var record = departure.Transfer.Record.Bytes.ToArray();
        SpaceFlightFixture.Word(record, 0x2e, 3);
        var visit = Start(new(new(departure.Transfer.Handoff, new PlayerRecord(record))));
        var before = visit.StatusCells;

        // Act.
        FlyToBerth(visit);
        var after = visit.StatusCells;

        // Assert.
        before.Single(c => c is { Column: 36, Row: 21 }).ShouldBe(new(36, 21, " 654", SpaceTextColor.Normal));
        visit.PendingReturn.ShouldNotBeNull();
        visit.FatalReadout.ShouldBe(new(new("   0", true), new("   0", true)));
        after.Single(c => c is { Column: 36, Row: 21 }).ShouldBe(new(36, 21, "   0", SpaceTextColor.Highlight));
        after.Single(c => c is { Column: 36, Row: 22 }).ShouldBe(new(36, 22, "   0", SpaceTextColor.Highlight));
        after.Count(c => c.Row is 21 or 22).ShouldBe(4);
    }

    [Fact]
    public void Start_NoShields_BuildsTheCockpitWithHpAndFoodThenReturns()
    {
        // Arrange. 3bde-3bf6: redraw_view, show_fuel, show_shields, then fatal_return prints HP and food.
        var departure = Departure(VideoAdapter.Ega, shields: 0);

        // Act.
        var visit = SpaceFlightSession.Start(departure, () => SpaceFlightFixture.Assets(VideoAdapter.Ega), out var returned);

        // Assert.
        var transfer = returned.ShouldNotBeNull();
        visit.PendingReturn.ShouldBeSameAs(transfer);
        BinaryPrimitives.ReadInt16LittleEndian(transfer.Record.Bytes[0x16..]).ShouldBe((short)0);
        visit.FatalReadout.ShouldBe(new(new("   0", true), new("   0", true)));
        visit.StatusCells.Single(c => c is { Column: 36, Row: 22 }).Color.ShouldBe(SpaceTextColor.Highlight);
    }


    [Fact]
    public void Load_PaddedBanks_ReadsOnlyTheBankLength()
    {
        // Arrange and act.
        var assets = SpaceAssets.Load(VideoAdapter.Cga, (_, size) => new byte[size + 1]);

        // Assert.
        assets.Ships.Length.ShouldBe(7296);
        assets.Fighters.Length.ShouldBe(3192);
    }

    [Theory]
    [InlineData("CGASPACE.BIN")]
    [InlineData("CGAFIGHT.BIN")]
    public void Load_TruncatedFlightAsset_IdentifiesFile(string truncated)
    {
        // Act.
        var error = Record.Exception(() => SpaceAssets.Load(
            VideoAdapter.Cga,
            (name, size) => new byte[name == truncated ? size - 1 : size]));

        // Assert.
        error.ShouldBeOfType<InvalidDataException>().Message.ShouldStartWith(truncated + ":");
    }

    // The shuttle arrives at (260, 90) facing left. Its berth on the station's left side (DS:0aee and DS:0b06 offsets from the
    // home station at (200, 100)) is (218, 101) facing left: dive eleven rows, stop, turn left and fly in until docked.
    internal static void FlyToBerth(SpaceFlightSession visit)
    {
        Poll(visit, 1);
        Poll(visit, 3);
        for (int i = 0; i < 10; i++)
        {
            Poll(visit, 0);
        }

        Poll(visit, 4);
        Poll(visit, 2);
        Poll(visit, 3);
        for (int guard = 0; visit.PollTicks == SpaceFlightSession.TimerTicksPerPoll && guard < 100; guard++)
        {
            Poll(visit, 0);
        }
    }

    internal static void Poll(SpaceFlightSession visit, byte key)
    {
        _ = visit.BeginPoll(() => key);
        _ = visit.FinishPoll();
    }

    private static SpaceFlightSession Start(OutSpaceDeparture departure) =>
        SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(departure.Transfer.Handoff.Adapter),
            out _).ShouldNotBeNull();

    private static OutSpaceDeparture Departure(VideoAdapter adapter, short shields = 654)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x24, 500);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x2e, 4);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0x36, 39);
        SpaceFlightFixture.Word(bytes, 0xb0, 321);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        return new(new(new(adapter, 4), new PlayerRecord(bytes)));
    }
}
