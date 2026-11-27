namespace WorldDomination.Ultima.One.Domain.Saves;

/// <summary>
/// The remembered cells of one dungeon level (enhancements 6): keyed by the entrance on the overworld and the level, so it stays
/// correct across visits because the layout is fixed for a character (OUT 4761). Only cells drawn in a first-person view are set.
/// </summary>
public sealed class DungeonMap
{
    /// <summary>The cells per side: the 9 x 9 playable area plus the outer wall ring (OUT <c>DS:ad56</c>).</summary>
    public const int Size = 11;

    /// <summary>The first level of a dungeon.</summary>
    public const int FirstLevel = 1;

    /// <summary>The last level of a dungeon.</summary>
    public const int LastLevel = 10;

    private readonly DungeonMapFeature[] _cells = new DungeonMapFeature[Size * Size];

    internal DungeonMap(int entranceX, int entranceY, int level)
    {
        EntranceX = entranceX;
        EntranceY = entranceY;
        Level = level;
    }

    /// <summary>Gets the overworld x of the dungeon entrance.</summary>
    public int EntranceX { get; }

    /// <summary>Gets the overworld y of the dungeon entrance.</summary>
    public int EntranceY { get; }

    /// <summary>Gets the level, 1 to 10.</summary>
    public int Level { get; }

    /// <summary>Gets the number of cells that have been seen.</summary>
    public int SeenCount => _cells.Count(cell => cell != DungeonMapFeature.Unseen);

    /// <summary>Gets what is remembered at a cell; <see cref="DungeonMapFeature.Unseen"/> outside the grid.</summary>
    /// <param name="x">The column, 0 to 10.</param>
    /// <param name="y">The row, 0 to 10.</param>
    /// <returns>The feature.</returns>
    public DungeonMapFeature At(int x, int y) => InGrid(x, y) ? _cells[y * Size + x] : DungeonMapFeature.Unseen;

    internal static bool InGrid(int x, int y) => (uint)x < Size && (uint)y < Size;

    internal bool Matches(int entranceX, int entranceY, int level) =>
        EntranceX == entranceX && EntranceY == entranceY && Level == level;

    // A cell seen as a secret door and then as a door is a secret door found with I; it stays found for the rest of the visit. The game
    // generates the level again on every visit with its secret doors hidden, so a found one seen hidden again is hidden again (#183), and
    // so is a door from a map written before secret doors were stored (which held a found one as a door). Such maps held an unfound one
    // as a wall, so a wall never replaces a door. Nothing else changes a fixed cell, so otherwise the latest sighting wins.
    internal bool Mark(int x, int y, DungeonMapFeature feature)
    {
        if (!InGrid(x, y) || feature == DungeonMapFeature.Unseen)
        {
            return false;
        }

        var current = _cells[y * Size + x];
        var next = (current, feature) switch
        {
            (DungeonMapFeature.FoundSecretDoor, DungeonMapFeature.SecretDoor) => DungeonMapFeature.SecretDoor,
            (DungeonMapFeature.FoundSecretDoor, _) => DungeonMapFeature.FoundSecretDoor,
            (DungeonMapFeature.SecretDoor, DungeonMapFeature.Door) => DungeonMapFeature.FoundSecretDoor,
            (DungeonMapFeature.Door, DungeonMapFeature.Wall) => DungeonMapFeature.Door,
            _ => feature
        };
        if (next == current)
        {
            return false;
        }

        _cells[y * Size + x] = next;
        return true;
    }

    internal void Set(int x, int y, DungeonMapFeature feature) => _cells[y * Size + x] = feature;

    // The level was generated again (#187): each seen cell takes what the new grid holds there. A door where the map knew a secret door is that
    // secret door kept found (the keep level changes option); any other door stays a door. Cells never seen stay unseen.
    internal bool ResetSeen(Func<int, int, DungeonMapFeature> now)
    {
        bool changed = false;
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                var current = _cells[y * Size + x];
                if (current == DungeonMapFeature.Unseen)
                {
                    continue;
                }

                var feature = now(x, y);
                var next = feature == DungeonMapFeature.Door && current is DungeonMapFeature.SecretDoor or DungeonMapFeature.FoundSecretDoor
                    ? DungeonMapFeature.FoundSecretDoor
                    : feature;
                if (next != current)
                {
                    _cells[y * Size + x] = next;
                    changed = true;
                }
            }
        }

        return changed;
    }

    // The level was left or generated again: the game hides its secret doors again, so the found ones are hidden again (#183).
    internal bool HideFoundSecretDoors()
    {
        bool changed = false;
        for (int i = 0; i < _cells.Length; i++)
        {
            if (_cells[i] == DungeonMapFeature.FoundSecretDoor)
            {
                _cells[i] = DungeonMapFeature.SecretDoor;
                changed = true;
            }
        }

        return changed;
    }
}
