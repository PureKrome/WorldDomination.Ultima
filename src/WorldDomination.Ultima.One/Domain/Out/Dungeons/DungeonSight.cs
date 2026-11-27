using WorldDomination.Ultima.One.Domain.Saves;

namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

/// <summary>
/// A read-only observer of the first-person view (enhancements 6): the cells <see cref="DungeonView"/> draws for the player's
/// position and facing, with the fixed feature each one shows. It mirrors the view's own reach (the cell stood on, the cells
/// ahead up to the first that stops sight or holds a visible monster, within <see cref="DungeonView.MaxDepth"/>, and the cells
/// beside the ones passed) and changes no game state, so the rules, the random stream and the timing are untouched (U1-12).
/// </summary>
internal static class DungeonSight
{
    /// <summary>The cells in view with their remembered feature, never chests, coffins or monsters.</summary>
    /// <param name="run">The dungeon as the view is about to draw it.</param>
    /// <returns>The distinct cells in view.</returns>
    internal static IReadOnlyList<(int X, int Y, DungeonMapFeature Feature)> Seen(DungeonRun run)
    {
        var grid = run.Grid;
        var (x, y) = run.Position;
        var (dx, dy) = DungeonRun.Delta(run.Facing);
        List<(int X, int Y)> cells = [(x, y)];
        bool doorway = grid[x, y] == DungeonCell.Door;
        if (grid[x, y] is DungeonCell.Wall or DungeonCell.SecretDoor
            || (doorway && DungeonLevel.StopsSight(grid[x + dx, y + dy])))
        {
            // The near-wall view: only the face of the solid cell ahead is drawn.
            cells.Add((x + dx, y + dy));
            return Describe(grid, cells);
        }

        int depth = 1;
        while (depth < DungeonView.MaxDepth && !DungeonView.StopsForwardSight(grid, (x + dx * depth, y + dy * depth)))
        {
            depth++;
        }

        for (int n = 1; n <= depth; n++)
        {
            int cx = x + dx * (n - 1), cy = y + dy * (n - 1);
            if (!doorway || n > 1)
            {
                cells.Add((cx + dy, cy - dx));
                cells.Add((cx - dy, cy + dx));
            }

            cells.Add((cx + dx, cy + dy));
        }

        var end = (X: x + dx * depth, Y: y + dy * depth);
        if (depth < DungeonView.MaxDepth && grid.TerrainAt(end) != DungeonCell.Door && DungeonView.IsVisibleMonster(grid.MonsterAt(end)))
        {
            cells.Add((end.X + dy, end.Y - dx));
            cells.Add((end.X - dy, end.Y + dx));
        }

        return Describe(grid, cells);
    }

    private static List<(int X, int Y, DungeonMapFeature Feature)> Describe(DungeonLevel grid, List<(int X, int Y)> cells)
    {
        List<(int X, int Y, DungeonMapFeature Feature)> seen = [];
        foreach (var cell in cells.Distinct())
        {
            if (DungeonMap.InGrid(cell.X, cell.Y))
            {
                seen.Add((cell.X, cell.Y, Feature(grid.TerrainAt(cell))));
            }
        }

        return seen;
    }

    // A secret door is remembered as one (the map shows it as a wall unless it reveals hidden things); once I finds it, the view sees a
    // door and the map makes it a found secret door. A force field is remembered as the view draws it (#187); items and monsters, which
    // change on every visit, are not.
    internal static DungeonMapFeature Feature(DungeonCell terrain) => terrain switch
    {
        DungeonCell.Wall => DungeonMapFeature.Wall,
        DungeonCell.SecretDoor => DungeonMapFeature.SecretDoor,
        DungeonCell.Door => DungeonMapFeature.Door,
        DungeonCell.LadderUp => DungeonMapFeature.LadderUp,
        DungeonCell.LadderDown => DungeonMapFeature.LadderDown,
        DungeonCell.Field => DungeonMapFeature.ForceField,
        _ => DungeonMapFeature.Open
    };
}
