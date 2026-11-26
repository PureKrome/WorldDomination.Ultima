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

    // A found secret door stays found, even though the level is generated again on the next visit with the door hidden. A cell seen
    // both as a secret door and as a door is a secret door that was found (I turns it into a door). Maps written before secret doors
    // were stored hold a found one as a door and an unfound one as a wall, so a wall never replaces a door. Nothing else changes a
    // fixed cell, so otherwise the latest sighting wins.
    internal bool Mark(int x, int y, DungeonMapFeature feature)
    {
        if (!InGrid(x, y) || feature == DungeonMapFeature.Unseen)
        {
            return false;
        }

        var current = _cells[y * Size + x];
        var next = (current, feature) switch
        {
            (DungeonMapFeature.FoundSecretDoor, _) => DungeonMapFeature.FoundSecretDoor,
            (DungeonMapFeature.SecretDoor, DungeonMapFeature.Door) or (DungeonMapFeature.Door, DungeonMapFeature.SecretDoor) => DungeonMapFeature.FoundSecretDoor,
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
}
