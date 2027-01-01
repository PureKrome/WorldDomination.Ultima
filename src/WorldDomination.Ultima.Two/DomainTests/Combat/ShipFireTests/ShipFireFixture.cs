namespace WorldDomination.Ultima.Two.DomainTests.Combat.ShipFireTests;

internal static class ShipFireFixture
{
    internal static OverworldState StartWorld()
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        return fixture.Start();
    }

    internal static void Place(OverworldState state, int slot, byte x, byte y, byte tile, byte health)
    {
        state.Monsters[0, slot] = x;
        state.Monsters[1, slot] = y;
        state.Monsters[2, slot] = health;
        state.Monsters[3, slot] = tile;
        state.Monsters[4, slot] = state.Map.TileAt(x, y);
        state.Map.SetTile(x, y, tile);
    }
}
