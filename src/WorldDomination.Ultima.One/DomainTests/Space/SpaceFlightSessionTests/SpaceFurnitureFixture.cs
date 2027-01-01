namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;

internal static class SpaceFurnitureFixture
{
    internal static SpaceFlightSession Start(short fuel, short shields)
    {
        var bytes = new byte[PlayerRecord.Size];
        SpaceFlightFixture.Word(bytes, 0x34, 39);
        SpaceFlightFixture.Word(bytes, 0x36, 39);
        SpaceFlightFixture.Word(bytes, 0xb0, fuel);
        SpaceFlightFixture.Word(bytes, 0xb2, shields);
        return SpaceFlightSession.Start(
            new(new(new(VideoAdapter.Cga, 4), new PlayerRecord(bytes))),
            () => SpaceFlightFixture.Assets(VideoAdapter.Cga),
            out _).ShouldNotBeNull();
    }
}
