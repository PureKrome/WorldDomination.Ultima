namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

internal static class SpaceMessageFixture
{
    internal static string Countdown => string.Concat(Enumerable.Range(1, 10).Reverse().Select(n => n + (n == 1 ? string.Empty : SpaceTexts.CountdownDots)));

    internal static void FrontPoll(SpaceFlightSession visit, byte key)
    {
        visit.BeginFrontPoll();
        visit.FinishFrontPoll(() => key, () => { });
    }

    internal static SpaceFlightSession Start(FlightSetup setup, SpaceLiftOff? liftOff = null) =>
        SpaceFlightSession.Start(
            setup.Departure,
            () => SpaceFlightFixture.Assets(setup.Departure.Transfer.Handoff.Adapter),
            out _,
            liftOff: liftOff).ShouldNotBeNull();

    internal static FlightSetup Departure(short fuel = 321, short shields = 654, short coins = 500)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x16, 123);
        SpaceFlightFixture.Word(bytes, 0x24, coins);
        SpaceFlightFixture.Word(bytes, 0x28, 99);
        SpaceFlightFixture.Word(bytes, 0x2e, 4);
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0x36, 39);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        return new(new(new(new(VideoAdapter.Tandy, 4), new PlayerRecord(bytes))), bytes);
    }

    internal sealed record FlightSetup(OutSpaceDeparture Departure, byte[] Record);
}
