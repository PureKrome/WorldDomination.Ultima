namespace WorldDomination.Ultima.Two.DomainTests.Space.PlaneFlightTests;

internal static class PlaneFlightFixture
{
    internal const int BrassButton = 0xab;

    internal const byte PlaneAvatar = 0x26;

    internal const byte Grass = 0x08;

    internal const byte Mountain = 0x10;

    internal static OverworldState InPlane(byte map = 0, byte x = 20, byte y = 20, byte fill = Grass) => InPlane(new WorldFixture(), map, x, y, fill);

    internal static OverworldState InPlane(WorldFixture world, byte map = 0, byte x = 20, byte y = 20, byte fill = Grass)
    {
        world.AddMapSet(2, 0);
        if (map != 0)
        {
            world.AddMapSet(2, map, fill);
        }

        var state = world.Start(era: 2, map: map, x: x, y: y);
        if (map == 0)
        {
            Fill(state, fill);
        }

        state.AvatarTile = PlaneAvatar;
        state.PlayerBytes[BrassButton] = 1;
        state.RefreshView();
        return state;
    }

    internal static void Fill(OverworldState state, byte tile)
    {
        for (int i = 0; i < WorldMap.Size; i++)
        {
            state.Map.SetTile((byte)(i % WorldMap.Side), (byte)(i / WorldMap.Side), tile);
        }
    }
}
