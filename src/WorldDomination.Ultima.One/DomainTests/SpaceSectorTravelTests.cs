using System.Buffers.Binary;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Saves;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.DomainTests;

public sealed class SpaceSectorTravelTests
{
    [Fact]
    public void Grid_WordSeedAndDosDrawOrder_ProduceExpectedFeaturesAndBerths()
    {
        // Act.
        var grid = new SpaceSectorGrid(0);
        var wrappedSeed = new SpaceSectorGrid(16384);

        // Assert.
        var first = grid[(0, 0)];
        first.Enemies.ShouldBe(2);
        first.Station.ShouldBe((106, 51));
        first.Ships[0].ShouldBe(new SpaceStationShip(0, new(89, 52, SpaceHeading.Right), 1000, 1000));
        first.Ships[1].ShouldBe(new SpaceStationShip(2, new(124, 52, SpaceHeading.Left), 2500, 5000));
        first.Ships[2].ShouldBeNull();
        first.Ships[3].ShouldBeNull();
        wrappedSeed[(0, 0)].Hazard.ShouldBe((103, 54));
        wrappedSeed[(2, 3)].Station.ShouldBe((151, 88));
        grid[SpaceSectorGrid.Home].Hazard.ShouldBe((140, 70));
        grid[SpaceSectorGrid.Home].Station.ShouldBe((200, 100));
        grid[SpaceSectorGrid.Home].Enemies.ShouldBe(0);
    }

    [Fact]
    public void FinishFrontPoll_JumpRequiresFrontViewAndHundredFuel_ChargesOnlyAtCompletion()
    {
        // Arrange.
        var shortFuel = Start(99);
        var exactFuel = Start(100);
        SpaceFlightSessionTests.Poll(exactFuel, (byte)'H');

        // Act.
        string mapRejection = exactFuel.Message;
        SpaceFlightSessionTests.Poll(shortFuel, (byte)'V');
        PollFront(shortFuel, (byte)'H');
        SpaceFlightSessionTests.Poll(exactFuel, (byte)'V');
        PollFront(exactFuel, (byte)'H');
        for (int i = 0; i < 164; i++)
        {
            exactFuel.BeginFrontPoll();
            exactFuel.FinishFrontPoll(UnexpectedKey, NoFlush);
            if (exactFuel.Warping)
            {
                exactFuel.AdvanceWarp(SpaceWarp.Total, NoFlush);
            }
        }

        var before = (exactFuel.Fuel, exactFuel.SectorPosition);
        int flushes = 0;
        exactFuel.BeginFrontPoll();
        exactFuel.FinishFrontPoll(UnexpectedKey, () => flushes++);

        // Assert.
        mapRejection.ShouldBe(SpaceTexts.HyperJumpFrontNext);
        shortFuel.Message.ShouldBe(SpaceTexts.NotEnoughFuel);
        shortFuel.SectorPosition.ShouldBe((3, 3));
        shortFuel.Fuel.ShouldBe((short)99);
        before.ShouldBe(((short)100, (3, 3)));
        flushes.ShouldBe(1);
        exactFuel.Fuel.ShouldBe((short)0);
        exactFuel.SectorPosition.ShouldBe((2, 3));
        exactFuel.Speed.ShouldBe(1);
    }

    [Fact]
    public void PollScan_CurrentSectorBlinksAndAcknowledgementDoesNotSteer()
    {
        // Arrange.
        var visit = Start(321);
        var pixels = new byte[SpaceFlightSession.PixelCount];
        const int marker = 76 * 320 + 165;
        SpaceFlightSessionTests.Poll(visit, (byte)'I');

        // Act.
        visit.CopyPixels(pixels);
        byte on = pixels[marker];
        visit.BeginPoll(UnexpectedKey).ShouldBeFalse();
        visit.PollScan(() => 0, blinkElapsed: true);
        visit.CopyPixels(pixels);
        byte off = pixels[marker];
        visit.PollScan(() => 0, blinkElapsed: true);
        visit.CopyPixels(pixels);
        byte restored = pixels[marker];
        visit.PollScan(() => 3, blinkElapsed: false);

        // Assert.
        on.ShouldBe((byte)3);
        off.ShouldBe((byte)0);
        restored.ShouldBe(on);
        visit.ShowingScan.ShouldBeFalse();
        visit.IsFrontView.ShouldBeFalse();
        visit.Fuel.ShouldBe((short)321);
    }

    [Fact]
    public void BeginPoll_NonCenterStationWithoutParkedShips_ServicesWithoutSelection()
    {
        // Arrange.
        var visit = Start(321);
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        JumpWest(visit);
        PollFront(visit, (byte)'V');
        var pixels = new byte[SpaceFlightSession.PixelCount];
        visit.CopyPixels(pixels);

        // Act.
        SpaceFlightSessionTests.Poll(visit, 1);
        SpaceFlightSessionTests.Poll(visit, 3);
        for (int i = 0; i < 1; i++)
        {
            SpaceFlightSessionTests.Poll(visit, 0);
        }

        SpaceFlightSessionTests.Poll(visit, 4);
        SpaceFlightSessionTests.Poll(visit, 2);
        for (int i = 0; i < 80 && visit.Fuel < 1000; i++)
        {
            SpaceFlightSessionTests.Poll(visit, 0);
        }

        // Assert.
        pixels[91 * 320 + 178].ShouldBe((byte)3);
        pixels[100 * 320 + 200].ShouldBe((byte)0);
        visit.Message.ShouldBe(SpaceTexts.Docked);
        visit.Fuel.ShouldBe((short)1000);
        visit.Shields.ShouldBe((short)1000);
        visit.StatusCells.ShouldContain(new SpaceTextCell(36, 24, "   0", SpaceTextColor.Normal)); // 63f9 without a ship choice.
        SpaceFlightSessionTests.Poll(visit, 4);
        visit.Fuel.ShouldBe((short)995);
    }

    [Fact]
    public void Hyperjump_SeededEncounter_SpawnsAfterTheFirstOrdinaryStarUpdate()
    {
        // Arrange.
        var visit = Start(1000, seed: 1);
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        JumpWest(visit);

        // Act.
        var onArrival = visit.FighterPosition;
        visit.BeginFrontPoll();
        var beforeRetraces = visit.FighterPosition;
        visit.FinishFrontPoll(() => 0, NoFlush);
        var afterSpawn = visit.FighterPosition;
        PollFront(visit, 0);

        // Assert.
        onArrival.ShouldBe((0, 0));
        beforeRetraces.ShouldBe((0, 0));
        afterSpawn.ShouldBe((172, 71));
        visit.FighterPosition.ShouldBe((173, 70));
    }

    [Fact]
    public void Hyperjump_SeededEnemyAndWestwardLoop_PersistKillAndReturnThroughEarth()
    {
        // Arrange.
        var visit = Start(1000, seed: 1);
        var west = visit.Grid[(2, 3)];
        SpaceFlightSessionTests.Poll(visit, (byte)'V');
        JumpWest(visit);
        // A frame-6 fighter: the DOS frame-0 hit box is empty (top 5, bottom 4), so only grown frames can be hit.
        visit.EnterEncounter(west.Enemies, frame: 6);

        // Act.
        PollFront(visit, (byte)'F');
        int remaining = west.Enemies;
        for (int i = 0; i < 6; i++)
        {
            JumpWest(visit);
        }

        var home = visit.SectorPosition;
        PollFront(visit, (byte)'V');
        for (int i = 0; i < 185 && visit.PendingReturn is null; i++)
        {
            SpaceFlightSessionTests.Poll(visit, 0);
        }

        // Assert.
        remaining.ShouldBe(1);
        west.Enemies.ShouldBe(1);
        west.Ships.ShouldAllBe(ship => ship == null);
        home.ShouldBe((3, 3));
        var transfer = visit.PendingReturn.ShouldNotBeNull();
        Read(transfer, 0x26).ShouldBe((short)7000);
        Read(transfer, 0xa6).ShouldBe((short)21);
        Read(transfer, 0xb0).ShouldBe((short)290);
        Read(transfer, 0xb2).ShouldBe((short)654);
        Read(transfer, 0x34).ShouldBe((short)39);
    }

    private static short Read(OutTransfer transfer, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(transfer.Record.Bytes[offset..]);

    private static void JumpWest(SpaceFlightSession visit)
    {
        PollFront(visit, (byte)'H');
        for (int i = 0; i < 165; i++)
        {
            visit.BeginFrontPoll();
            visit.FinishFrontPoll(UnexpectedKey, NoFlush);
            if (visit.Warping)
            {
                visit.AdvanceWarp(SpaceWarp.Total, NoFlush);
            }
        }

        // 2192-2215: the completion text overwrites from column 10 of the row that held the title, dots and Lightspeed.
        string row = SpaceTexts.HyperJump + SpaceTexts.HyperJumpDots + SpaceTexts.Lightspeed;
        visit.Message.ShouldBe(row[..9] + SpaceTexts.HyperJumpDone);
    }

    private static void PollFront(SpaceFlightSession visit, byte key)
    {
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => key, NoFlush);
        if (visit.FrontPauseTicks != 0)
        {
            visit.FinishFrontPause(() => key, NoFlush);
        }
    }

    private static byte UnexpectedKey() => throw new InvalidOperationException("The modal phase must not read commands.");

    private static void NoFlush()
    {
    }

    private static SpaceFlightSession Start(
        short fuel,
        short seed = 0)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x24, 500);
        SpaceFlightFixture.Word(bytes, 0x26, 6900);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x2e, 4);
        SpaceFlightFixture.Word(bytes, 0x32, seed);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0xa6, 20);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, 654);
        var departure = new OutSpaceDeparture(new(new(VideoAdapter.Cga, 4), new PlayerRecord(bytes)));
        return SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(VideoAdapter.Cga),
            out _,
            new JumpClock()).ShouldNotBeNull();
    }

    private sealed class JumpClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddHours(3).AddMinutes(24).AddMilliseconds(480);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
