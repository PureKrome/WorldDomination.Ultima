namespace WorldDomination.Ultima.Two.DomainTests.Commands.UnlockCommandTests;

internal static class UnlockFixture
{
    internal static CommandWorld Town(byte keys)
    {
        var world = new CommandWorld(map: 2).Terrain(0x08);
        world.Record[0x2f] = keys;
        return world;
    }
}
