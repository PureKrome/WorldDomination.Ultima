namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

internal static class SpaceSectorTravelFixture
{
    internal static short Read(OutTransfer transfer, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(transfer.Record.Bytes[offset..]);

    internal static void JumpWest(SpaceFlightSession visit)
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

    internal static void PollFront(SpaceFlightSession visit, byte key)
    {
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => key, NoFlush);
        if (visit.FrontPauseTicks != 0)
        {
            visit.FinishFrontPause(() => key, NoFlush);
        }
    }

    internal static byte UnexpectedKey() => throw new InvalidOperationException("The modal phase must not read commands.");

    internal static void NoFlush()
    {
    }

    internal static SpaceFlightSession Start(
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

    internal sealed class JumpClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddHours(3).AddMinutes(24).AddMilliseconds(480);
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
