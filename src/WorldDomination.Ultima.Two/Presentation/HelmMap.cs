using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Presentation;

/// <summary>
/// The map of the <c>V</c>iew command (<c>29d2-2b64</c>): every cell of the 64 x 64 map is a 4 x 4 pixel block with a few colour 3 pixels picked by its byte, plotted by
/// <c>4b76</c> from (16, 16). Evidence: docs/ultima2/exe/ULTIMAII-commands.md, "The helm's map".
/// </summary>
public static class HelmMap
{
    private const int CellPixels = 4;

    // [4bf] and [4c1].
    private const int Origin = 16;

    // The row table at CS:48dc has 160 entries. From map row 36 the original looks up code bytes as segments and writes into unrelated memory; the port stops at the table's end (D32).
    private const int Rows = 160;

    /// <summary>How many map rows fit on the screen.</summary>
    public const int VisibleRows = (Rows - Origin) / CellPixels;

    /// <summary>The first map row shown when the map is scrolled all the way down (the port's extra, U2-G4).</summary>
    public const int LastFirstRow = WorldMap.Side - VisibleRows;

    private static readonly (int X, int Y)[] Empty = [];
    private static readonly (int X, int Y)[] Dense = [(0, 0), (0, 1), (2, 1), (2, 0), (1, 1), (3, 0), (1, 0), (3, 1)];
    private static readonly (int X, int Y)[] Tile08 = [(1, 0), (3, 1)];
    private static readonly (int X, int Y)[] Tile0C = [(1, 1), (3, 0), (1, 0), (3, 1)];
    private static readonly (int X, int Y)[] Tile04 = [(1, 0), (3, 0)];
    private static readonly (int X, int Y)[] Tile70 = [(0, 0), (0, 1), (2, 0), (2, 1)];
    private static readonly (int X, int Y)[] Other = [(1, 0), (2, 0), (2, 1), (1, 1)];

    /// <summary>Clears the playfield (<c>4b4e</c>) and plots the map rows that fit, starting with <paramref name="firstRow"/>.</summary>
    /// <param name="video">The video memory.</param>
    /// <param name="map">The map.</param>
    /// <param name="firstRow">The map row at the top, 0 (the original's picture) to <see cref="LastFirstRow"/>.</param>
    public static void Draw(CgaVideo video, WorldMap map, int firstRow = 0)
    {
        ArgumentNullException.ThrowIfNull(video);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentOutOfRangeException.ThrowIfNegative(firstRow);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(firstRow, LastFirstRow);
        video.ClearPlayfield();
        for (int y = 0; y < VisibleRows; y++)
        {
            for (int x = 0; x < WorldMap.Side; x++)
            {
                foreach (var (dx, dy) in Pixels(map.TileAt((byte)x, (byte)(firstRow + y))))
                {
                    video.OrPixel(Origin + (x * CellPixels) + dx, Origin + (y * CellPixels) + dy);
                }
            }
        }
    }

    /// <summary>The left pixel of the explored-map overlay's first cell (U2-H3): the 64 columns of 4 pixels are centred on the screen.</summary>
    public const int OverlayOriginX = (CgaVideo.Width - (WorldMap.Side * CellPixels)) / 2;

    /// <summary>The top pixel of the overlay's first cell: row 0 is left for the title.</summary>
    public const int OverlayOriginY = CgaVideo.Height - (WorldMap.Side * OverlayRowPixels);

    /// <summary>The pixel rows of one cell in the overlay: the cell's pixels use only its top two rows (<see cref="Pixels"/>), so three rows keep the look and fit all 64 map rows on the screen.</summary>
    public const int OverlayRowPixels = 3;

    /// <summary>
    /// Draws the whole 64 x 64 map as the helm shows it, but only the cells <paramref name="explored"/> accepts, three pixel rows to a cell, and a solid block at the player (U2-H3).
    /// Clears the whole picture first.
    /// </summary>
    /// <param name="video">The video memory to draw into (not the game's own).</param>
    /// <param name="map">The map.</param>
    /// <param name="explored">Whether the cell at (x, y) is drawn.</param>
    /// <param name="player">The player's cell, or null when the player is not on this map.</param>
    public static void DrawExplored(CgaVideo video, WorldMap map, Func<int, int, bool> explored, (int X, int Y)? player)
    {
        ArgumentNullException.ThrowIfNull(video);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(explored);
        video.Clear();
        for (int y = 0; y < WorldMap.Side; y++)
        {
            for (int x = 0; x < WorldMap.Side; x++)
            {
                if (!explored(x, y))
                {
                    continue;
                }

                foreach (var (dx, dy) in Pixels(map.TileAt((byte)x, (byte)y)))
                {
                    video.OrPixel(OverlayOriginX + (x * CellPixels) + dx, OverlayOriginY + (y * OverlayRowPixels) + dy);
                }
            }
        }

        if (player is { } here)
        {
            for (int dy = 0; dy < OverlayRowPixels; dy++)
            {
                for (int dx = 0; dx < CellPixels; dx++)
                {
                    video.OrPixel(OverlayOriginX + (here.X * CellPixels) + dx, OverlayOriginY + (here.Y * OverlayRowPixels) + dy);
                }
            }
        }
    }

    /// <summary>Draws <paramref name="cells"/> cells of the helm pattern of <paramref name="tile"/> side by side from (<paramref name="x"/>, <paramref name="y"/>), for the map key (U2-H3).</summary>
    public static void DrawSwatch(CgaVideo video, byte tile, int x, int y, int cells)
    {
        ArgumentNullException.ThrowIfNull(video);
        for (int cell = 0; cell < cells; cell++)
        {
            foreach (var (dx, dy) in Pixels(tile))
            {
                video.OrPixel(x + (cell * CellPixels) + dx, y + dy);
            }
        }
    }

    // 2a05-2a26.
    private static (int X, int Y)[] Pixels(byte tile) => tile switch
    {
        0x00 => Empty,
        0x10 or >= 0x78 and < 0xf0 => Dense,
        0x08 => Tile08,
        0x0c => Tile0C,
        0x04 => Tile04,
        0x70 => Tile70,
        _ => Other
    };
}
