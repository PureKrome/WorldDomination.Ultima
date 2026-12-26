namespace WorldDomination.Ultima.Shared.Presentation;

/// <summary>The way the player's arrow on a dungeon map points; north is up.</summary>
public enum MapFacing
{
    /// <summary>Up the grid.</summary>
    North,

    /// <summary>Down the grid.</summary>
    South,

    /// <summary>Left.</summary>
    West,

    /// <summary>Right.</summary>
    East
}

/// <summary>
/// The look of the dungeon maps both games draw (host-only, an enhancement, not DOS behaviour): a blue open cell, a grey wall, a brown door with an open centre, a green ladder with a
/// triangle and a yellow arrow for the player. It was Ultima I's own map art and moved here so Ultima II's F3 map is drawn the same way. All art is drawn on a 16 x 16 cell in pixel
/// strokes; a smaller <c>cell</c> scales the same strokes (rounding to whole pixels, keeping at least one), and 16 draws exactly the original pixels.
/// </summary>
public static class DungeonMapArt
{
    /// <summary>The 0xRRGGBB colour of open floor.</summary>
    public const int FloorColor = 0x000066;

    /// <summary>The 0xRRGGBB colour of a wall.</summary>
    public const int WallColor = 0xaaaaaa;

    /// <summary>The 0xRRGGBB colour of a door.</summary>
    public const int DoorColor = 0xaa5500;

    /// <summary>The 0xRRGGBB colour of a ladder.</summary>
    public const int LadderColor = 0x55ff55;

    /// <summary>The 0xRRGGBB colour of the player's arrow.</summary>
    public const int PlayerColor = 0xffff55;

    /// <summary>The side in pixels of the cell the art is designed on.</summary>
    public const int DesignCell = 16;

    private const int Gap = 1;

    /// <summary>Fills a rectangle of pixels.</summary>
    /// <param name="x">The left column.</param>
    /// <param name="y">The top row.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="color">The 0xRRGGBB colour.</param>
    public delegate void FillRect(int x, int y, int width, int height, int color);

    /// <summary>Draws an open floor cell.</summary>
    /// <param name="fill">The fill primitive.</param>
    /// <param name="x">The cell's left pixel.</param>
    /// <param name="y">The cell's top pixel.</param>
    /// <param name="cell">The cell's side in pixels.</param>
    public static void DrawOpen(FillRect fill, int x, int y, int cell) => Part(fill, x, y, cell, Gap, Gap, DesignCell - (2 * Gap), DesignCell - (2 * Gap), FloorColor);

    /// <summary>Draws a wall cell.</summary>
    /// <param name="fill">The fill primitive.</param>
    /// <param name="x">The cell's left pixel.</param>
    /// <param name="y">The cell's top pixel.</param>
    /// <param name="cell">The cell's side in pixels.</param>
    public static void DrawWall(FillRect fill, int x, int y, int cell) => Part(fill, x, y, cell, Gap, Gap, DesignCell - (2 * Gap), DesignCell - (2 * Gap), WallColor);

    /// <summary>Draws a door cell: a brown square with an open centre.</summary>
    /// <param name="fill">The fill primitive.</param>
    /// <param name="x">The cell's left pixel.</param>
    /// <param name="y">The cell's top pixel.</param>
    /// <param name="cell">The cell's side in pixels.</param>
    public static void DrawDoor(FillRect fill, int x, int y, int cell)
    {
        Part(fill, x, y, cell, Gap, Gap, DesignCell - (2 * Gap), DesignCell - (2 * Gap), DoorColor);
        Part(fill, x, y, cell, 5, 5, DesignCell - 10, DesignCell - 10, FloorColor);
    }

    /// <summary>Draws a ladder (two rails and three rungs) on open floor, with a small triangle at its top for up and at its foot for down; both when it goes both ways.</summary>
    /// <param name="fill">The fill primitive.</param>
    /// <param name="x">The cell's left pixel.</param>
    /// <param name="y">The cell's top pixel.</param>
    /// <param name="cell">The cell's side in pixels.</param>
    /// <param name="up">Whether the ladder goes up.</param>
    /// <param name="down">Whether the ladder goes down.</param>
    public static void DrawLadder(FillRect fill, int x, int y, int cell, bool up, bool down)
    {
        DrawOpen(fill, x, y, cell);
        Part(fill, x, y, cell, 4, 4, 2, 8, LadderColor);
        Part(fill, x, y, cell, 10, 4, 2, 8, LadderColor);
        foreach (int rung in new[] { 5, 8, 11 })
        {
            Part(fill, x, y, cell, 6, rung, 4, 1, LadderColor);
        }

        for (int i = 0; i < 3; i++)
        {
            if (up)
            {
                Part(fill, x, y, cell, 8 - (i + 1), 1 + i, 2 * (i + 1), 1, LadderColor);
            }

            if (down)
            {
                Part(fill, x, y, cell, 8 - (i + 1), 14 - i, 2 * (i + 1), 1, LadderColor);
            }
        }
    }

    /// <summary>Draws the player's arrow, a filled triangle that points the way the player faces.</summary>
    /// <param name="fill">The fill primitive.</param>
    /// <param name="x">The cell's left pixel.</param>
    /// <param name="y">The cell's top pixel.</param>
    /// <param name="cell">The cell's side in pixels.</param>
    /// <param name="facing">The direction.</param>
    public static void DrawPlayer(FillRect fill, int x, int y, int cell, MapFacing facing)
    {
        const int half = 5;
        for (int i = 0; i <= 2 * half; i++)
        {
            int span = (i / 2) + 1;
            switch (facing)
            {
                case MapFacing.North:
                    Part(fill, x, y, cell, 8 - span, 3 + i, 2 * span, 1, PlayerColor);
                    break;
                case MapFacing.South:
                    Part(fill, x, y, cell, 8 - span, 13 - i, 2 * span, 1, PlayerColor);
                    break;
                case MapFacing.West:
                    Part(fill, x, y, cell, 3 + i, 8 - span, 1, 2 * span, PlayerColor);
                    break;
                default:
                    Part(fill, x, y, cell, 13 - i, 8 - span, 1, 2 * span, PlayerColor);
                    break;
            }
        }
    }

    // One stroke given in the 16 x 16 design grid, scaled to the cell and rounded to whole pixels, at least one pixel each way.
    private static void Part(FillRect fill, int x, int y, int cell, int left, int top, int width, int height, int color)
    {
        int l = Scale(left, cell), t = Scale(top, cell);
        fill(x + l, y + t, Math.Max(1, Scale(left + width, cell) - l), Math.Max(1, Scale(top + height, cell) - t), color);
    }

    private static int Scale(int value, int cell) => ((value * cell) + (DesignCell / 2)) / DesignCell;
}
