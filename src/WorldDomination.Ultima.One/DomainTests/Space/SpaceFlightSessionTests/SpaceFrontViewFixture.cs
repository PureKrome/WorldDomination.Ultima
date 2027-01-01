namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

internal static class SpaceFrontViewFixture
{
    internal static void FrontPoll(SpaceFlightSession visit, byte key)
    {
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => key, IgnoreFlush);
    }

    internal static void IgnoreFlush()
    {
    }

    internal static SpaceFlightSession Start(
        short seed = 0,
        short kills = 19,
        short fuel = 321,
        short shields = 654)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x26, 6000);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x32, seed);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0xa6, kills);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        var departure = new OutSpaceDeparture(new(new(VideoAdapter.Cga, 4), new PlayerRecord(bytes)));
        var visit = SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(VideoAdapter.Cga),
            out _,
            new MidnightClock()).ShouldNotBeNull();
        SpaceFlightSessionFixture.Poll(visit, (byte)'V');
        return visit;
    }

    internal static short Read(OutTransfer transfer, int offset) =>
        BinaryPrimitives.ReadInt16LittleEndian(transfer.Record.Bytes[offset..]);

    internal sealed class MidnightClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
