namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

internal static class StepFixture
{
    // A tile byte whose view value is the given even value: (tile >> 1) and 0xfe.
    internal static byte TileFor(int view) => (byte)(view * 2);

    internal static OverworldState StartWithNorth(WorldFixture fixture, int northView, byte avatarOverride = 0)
    {
        var bytes = fixture.AddMapSet(2, 0);
        bytes[(19 * 64) + 20] = TileFor(northView);
        var state = fixture.Start();
        if (avatarOverride != 0)
        {
            state.AvatarTile = avatarOverride;
            state.RefreshView();
        }

        return state;
    }

    internal static OverworldState StartInSubMap(WorldFixture fixture, byte subMap, byte x, byte y)
    {
        fixture.AddMapSet(2, 0);
        fixture.AddMapSet(2, subMap);
        var state = fixture.Start();
        state.MapNumber = subMap;
        state.X = x;
        state.Y = y;
        state.ViewMode = OverworldState.SubMapViewMode;
        state.RefreshView();
        return state;
    }
}
