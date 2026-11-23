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
        int startingEarth = frame[90 * 320 + 80];
        int fuelWhenSampled = -1;

        // Act.
        _ = visit.BeginPoll(() =>
        {
            fuelWhenSampled = visit.Fuel;
            return 3;
        });
        int fuelBeforeWait = visit.Fuel;
        _ = visit.FinishPoll();
        for (int i = 0; i < 179; i++)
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
        scene.DrawScenery(new((140, 70), (200, 100)), home: true);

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
        atTimeout.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.Pass));
        visit.PendingReturn.ShouldBeNull();
        visit.Fuel.ShouldBe((short)321);
    }

    [Fact]
    public void BeginPoll_MatchedEmptyBerth_ServicesAndSwitchesToParkedShip()
    {
        // Arrange.
        var visit = Start(Departure(VideoAdapter.Tandy), berth: true);
        Poll(visit, 3);

        // Act.
        for (int i = 0; i < 10; i++)
        {
            Poll(visit, 0);
        }

        (short fuel, short shields) replenished = (visit.Fuel, visit.Shields);
        Poll(visit, 3);
        bool refused = visit.MessageLines.Contains(SpaceFlightFixture.Text(SpaceTexts.PortUnavailable));
        Poll(visit, 1);
        bool chosen = visit.MessageLines.Contains(SpaceFlightFixture.Text(SpaceTexts.InThe) + SpaceFlightFixture.Text(0xe02) + SpaceFlightFixture.Text(SpaceTexts.ShipSuffix));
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
        berthView.ShouldBe(SpaceFlightFixture.Text(SpaceTexts.ViewLockedDock));
        visit.IsFrontView.ShouldBeFalse();
        visit.Fuel.ShouldBe((short)4995);
        visit.PendingReturn.ShouldBeNull();
    }

    [Fact]
    public void Start_NoShields_ReturnsWithoutOpeningFlightAssets()
    {
        // Arrange.
        var departure = Departure(VideoAdapter.Ega, shields: 0);

        // Act.
        var visit = SpaceFlightSession.Start(
            departure,
            () => throw new InvalidOperationException("The fatal return must not read files."),
            out var returned);

        // Assert.
        visit.ShouldBeNull();
        var transfer = returned.ShouldNotBeNull();
        BinaryPrimitives.ReadInt16LittleEndian(transfer.Record.Bytes[0x16..]).ShouldBe((short)0);
    }

    [Fact]
    public void Load_MinimumTablesAndPaddedBanks_AcceptsBlankScenery()
    {
        // Arrange.
        byte[] exe = SpaceFlightFixture.Executable();
        exe.AsSpan(0x74d0 + 0x22e, 19 * 18 * 2).Clear();
        exe.AsSpan(0x74d0 + 0x4da, 20 * 20 * 2).Clear();
        exe.AsSpan(0x74d0 + 0x7fa, 21 * 18 * 2).Clear();
        const int end = 0x74d0 + 0x26b0;

        // Act.
        var assets = SpaceAssets.Load(VideoAdapter.Cga, (name, size) =>
            name == "SPACE.EXE" ? exe[..end] : new byte[size + 1]);

        // Assert.
        assets.Ships.Length.ShouldBe(7296);
        assets.Fighters.Length.ShouldBe(3192);
        assets.Retraces(8).ShouldBe(1);
    }

    [Theory]
    [InlineData("SPACE.EXE")]
    [InlineData("CGASPACE.BIN")]
    [InlineData("CGAFIGHT.BIN")]
    public void Load_TruncatedFlightAsset_IdentifiesFile(string truncated)
    {
        // Arrange.
        byte[] exe = SpaceFlightFixture.Executable();

        // Act.
        var error = Record.Exception(() => SpaceAssets.Load(VideoAdapter.Cga, (name, size) =>
        {
            int length = name == truncated ? size - 1 : size;
            return name == "SPACE.EXE" ? exe[..length] : new byte[length];
        }));

        // Assert.
        error.ShouldBeOfType<InvalidDataException>().Message.ShouldStartWith(truncated + ":");
    }

    [Fact]
    public void Load_InvalidBerthLayout_RejectsOutOfRangePose()
    {
        // Arrange.
        byte[] exe = SpaceFlightFixture.Executable();
        SpaceFlightFixture.Word(exe, 0x74d0 + 0xb06, 100);

        // Act.
        var error = Record.Exception(() => SpaceAssets.Load(
            VideoAdapter.Cga,
            (name, size) => name == "SPACE.EXE" ? exe : new byte[size]));

        // Assert.
        error.ShouldBeOfType<InvalidDataException>();
    }

    internal static void Poll(SpaceFlightSession visit, byte key)
    {
        _ = visit.BeginPoll(() => key);
        _ = visit.FinishPoll();
    }

    private static SpaceFlightSession Start(OutSpaceDeparture departure, bool berth = false) =>
        SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(departure.Transfer.Handoff.Adapter, berth),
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
