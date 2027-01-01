namespace WorldDomination.Ultima.Two.DomainTests.Combat.PlayerAttackTests;

internal static class CombatFixture
{
    internal const int X = 0;

    internal const int Y = 1;

    internal const int Health = 2;

    internal const int Tile = 3;

    internal const int Under = 4;

    internal const int Mode = 5;

    internal static OverworldState StartWorld(WorldFixture fixture)
    {
        fixture.AddMapSet(2, 0);
        fixture.Player[0x1c] = 0x00;
        fixture.Player[PlayerOffsets.HitPoints] = 0x04;
        return fixture.Start();
    }

    internal static OverworldState StartTown(WorldFixture fixture)
    {
        fixture.AddMapSet(2, 0);
        fixture.AddMapSet(2, 2);
        var state = fixture.Start();
        state.MapNumber = 2;
        state.X = 20;
        state.Y = 20;
        return state;
    }

    internal static void Place(OverworldState state, int slot, byte x, byte y, byte tile, byte health, byte mode = 0)
    {
        state.Monsters[X, slot] = x;
        state.Monsters[Y, slot] = y;
        state.Monsters[Tile, slot] = tile;
        state.Monsters[Health, slot] = health;
        state.Monsters[Under, slot] = state.Map.TileAt(x, y);
        state.Monsters[Mode, slot] = mode;
        state.Map.SetTile(x, y, tile);
    }

    internal static OverworldState KillOne(byte tile, params byte[] randoms)
    {
        var state = StartWorld(new WorldFixture());
        state.PlayerBytes[0x16] = 0x50;
        state.PlayerBytes[0x15] = 0x10;
        Place(state, 5, 21, 20, tile, 0x03);
        PlayerAttack.Attack(state, Direction.East, new FixedRandom([0, .. randoms]));
        return state;
    }
}
