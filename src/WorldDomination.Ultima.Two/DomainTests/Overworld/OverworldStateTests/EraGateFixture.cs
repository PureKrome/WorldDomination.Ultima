namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

internal static class EraGateFixture
{
    internal static OverworldState StartOnGate(WorldFixture fixture, byte era, byte position)
    {
        var bytes = fixture.AddMapSet(era, 0);
        byte newEra = EraGate.DestinationEra(position, era);
        fixture.AddMapSet(newEra, 0, 0x04);
        fixture.Player[PlayerOffsets.GatePosition] = position;
        bytes[(19 * 64) + 20] = EraGate.GateTile;
        return fixture.Start(era: era);
    }
}
