namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

internal static class SpaceFlightSessionFixture
{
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

    internal static SpaceFlightSession Start(OutSpaceDeparture departure) =>
        SpaceFlightSession.Start(
            departure,
            () => SpaceFlightFixture.Assets(departure.Transfer.Handoff.Adapter),
            out _).ShouldNotBeNull();

    internal static OutSpaceDeparture Departure(VideoAdapter adapter, short shields = 654)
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
