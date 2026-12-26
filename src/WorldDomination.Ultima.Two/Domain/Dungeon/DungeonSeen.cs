namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The cells of a tower or dungeon level that the first-person view shows from a viewpoint (<c>6144</c>, <see cref="DungeonSight"/>): the cell ahead at each depth, and the cells to its left
/// and right while the view is open (and, port only, either side of the cell the player stands in when that is a door, a secret door too). The view stops at a wall, at a door that is not the cell the player stands in, and at depth 7. The result is in level coordinates 0 to 15 (the aliasing of
/// <see cref="DungeonMap.CellAt"/> is applied), for the explored-cell memory of U2-H3.
/// </summary>
public static class DungeonSeen
{
    private const byte CoordinateMask = 0x3f;
    private const int LastWallDepth = 7;
    private const int LevelSide = 16;
    private const int RowShift = 4;

    /// <summary>The cells in sight, without repeats.</summary>
    /// <param name="map">The level map.</param>
    /// <param name="view">Level, position and facing.</param>
    public static IReadOnlyList<(int X, int Y)> Cells(DungeonMap map, DungeonViewpoint view)
    {
        ArgumentNullException.ThrowIfNull(map);
        var seen = new HashSet<(int X, int Y)>();
        int fx = view.FacingX;
        int fy = view.FacingY;
        for (int depth = 0; depth < LastWallDepth; depth++)
        {
            byte centreX = (byte)((view.X + (depth * fx)) & CoordinateMask);
            byte centreY = (byte)((view.Y + (depth * fy)) & CoordinateMask);
            seen.Add(Place(centreX, centreY));
            byte centre = map.CellAt(view.Level, centreX, centreY);
            if ((centre & DungeonCell.Solid) != 0)
            {
                // The player stands in this door (a secret door too): the cells either side of it are seen, though the view ahead of a secret door still stops.
                if (depth == 0)
                {
                    AddSides(seen, fx, fy, centreX, centreY);
                }

                bool passable = (centre & DungeonCell.Door) != 0 && (centre & DungeonCell.Hidden) == 0 && depth == 0;
                if (!passable)
                {
                    break;
                }

                continue;
            }

            AddSides(seen, fx, fy, centreX, centreY);
        }

        return [.. seen];
    }

    private static void AddSides(HashSet<(int X, int Y)> seen, int fx, int fy, byte centreX, byte centreY)
    {
        seen.Add(Place((byte)((centreX + fy) & CoordinateMask), (byte)((centreY - fx) & CoordinateMask)));
        seen.Add(Place((byte)((centreX - fy) & CoordinateMask), (byte)((centreY + fx) & CoordinateMask)));
    }

    /// <summary>Where a cell of the view is on the map: the level cell the renderer reads (<see cref="Locate"/>), except that the wall just past the east edge (x = 16) is its own place, column 16, because it is a different face from the west wall of the next row, which is the same cell of the data.</summary>
    public static (int X, int Y) Place(byte x, byte y) => x == LevelSide && y < LevelSide ? (LevelSide, y) : Locate(x, y);

    // The same byte arithmetic as DungeonMap.CellAt, turned back into a column and a row of the level.
    public static (int X, int Y) Locate(byte x, byte y)
    {
        byte low = (byte)((y << RowShift) + x + ((y >> RowShift) & 1));
        return (low % LevelSide, low / LevelSide);
    }
}
