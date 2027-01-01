namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

internal static class SpaceSoundFixture
{
    internal const int Crunch = 0, Error = 1, Hit = 2, Beam = 8, Star = 9;

    internal static SpaceFlightSession Start(short sound, short fuel = 321, short shields = 654) =>
        SpaceFlightSession.Start(
            Departure(sound, fuel, shields),
            () => SpaceFlightFixture.Assets(VideoAdapter.Cga),
            out _,
            new MidnightClock()).ShouldNotBeNull();

    internal static OutSpaceDeparture Departure(short sound, short fuel = 321, short shields = 654)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x26, 6000);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0x38, sound);
        SpaceFlightFixture.Word(bytes, 0xa6, 19);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        return new(new(new(VideoAdapter.Cga, 4), new PlayerRecord(bytes)));
    }

    internal static int Loops8(byte register) => register == 0 ? 256 : register;

    internal sealed class MidnightClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
