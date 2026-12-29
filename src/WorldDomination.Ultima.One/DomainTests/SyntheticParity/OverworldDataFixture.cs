using WorldDomination.Ultima.One.Domain.Launcher;

namespace WorldDomination.Ultima.One.DomainTests.SyntheticParity;

/// <summary>Provides synthetic overworld map and tile data for parity checks.</summary>
internal static class OverworldDataFixture
{
    // docs/ultima1/formats.md: even x in high nibble, odd x in low nibble.
    private const int MapRowBytes = 84;
    private const int MapRows = 156;
    private const int MapTileCount = 52;
    private const int CgaTileBytes = 64;
    private const int EgaOrTandyTileBytes = 128;
    private const int EgaPlaneRowBytes = 2;

    /// <summary>Creates a fresh map with terrain and location markers near the west seam.</summary>
    internal static byte[] CreateMap()
    {
        var map = new byte[MapRowBytes * MapRows];
        map[0] = 0x56; // (0,0) landmark = tile 6; (1,0) town = tile 7.
        map[1] = 0x70; // (2,0) dungeon = tile 9.
        map[MapRowBytes] = 0x13; // (0,1) start on grass, (1,1) mountains.
        map[2 * MapRowBytes - 1] = 0x01; // (167,1) grass across the west seam.
        return map; // Other cells, including (0,2) south of start, are water.
    }

    // docs/ultima1/formats.md: adapter-specific pixel layouts and tile sizes.
    /// <summary>Creates fresh tile bytes with an adapter-specific pattern in tile zero's first row.</summary>
    internal static byte[] CreateMapTiles(VideoAdapter adapter)
    {
        switch (adapter)
        {
            case VideoAdapter.Cga:
                var cga = new byte[MapTileCount * CgaTileBytes];
                cga[0] = 0x6c; // First four pixels: 1, 2, 3, 0.
                return cga;
            case VideoAdapter.Ega:
                var ega = new byte[MapTileCount * EgaOrTandyTileBytes];
                // First four pixels: 1, 2, 4, 8 (one set bit from each plane).
                ega[0] = 0x80;
                ega[EgaPlaneRowBytes] = 0x40;
                ega[2 * EgaPlaneRowBytes] = 0x20;
                ega[3 * EgaPlaneRowBytes] = 0x10;
                return ega;
            case VideoAdapter.Tandy:
                var tandy = new byte[MapTileCount * EgaOrTandyTileBytes];
                tandy[0] = 0x1e; // First two pixels: 1, 14.
                return tandy;
            default:
                throw new ArgumentOutOfRangeException(nameof(adapter));
        }
    }
}
