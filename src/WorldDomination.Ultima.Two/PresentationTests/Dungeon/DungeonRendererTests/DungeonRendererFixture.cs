namespace WorldDomination.Ultima.Two.PresentationTests.Dungeon.DungeonRendererTests;

internal static class DungeonRendererFixture
{
    internal const int Origin = 16;

    // The player at (5, 5) on level 0 facing y - 1; the map is open except where a test puts something.
    internal static readonly DungeonViewpoint North = new(0, 5, 5, 0, -1);

    internal static CgaVideo Draw(DungeonMap map, byte[]? monsters = null, DungeonViewpoint? view = null, bool lit = true, CgaVideo? video = null)
    {
        video ??= new CgaVideo();
        new DungeonRenderer().Render(map, view ?? North, lit, monsters ?? new byte[DungeonRenderer.MonstersSize], video);
        return video;
    }

    internal static bool Lit(CgaVideo video, int x, int y) => video.PixelAt(x + Origin, y + Origin) == 3;

    internal static byte[] Memory(CgaVideo video) => video.Memory.ToArray();

    // The expected pixels below are read off the CS:620d tables and the listing (6594, 660c, 6684, 648d, 64e2, 653f, 66cb) by hand: x and y are view coordinates (the origin is added by Lit).
    internal static CgaVideo DrawOwnCell(byte cell)
    {
        var map = DungeonMap.Empty;
        map.SetCell(0, 5, 5, cell);
        return Draw(map);
    }
}
