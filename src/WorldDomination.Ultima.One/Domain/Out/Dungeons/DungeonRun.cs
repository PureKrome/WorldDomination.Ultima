namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed partial class DungeonRun
{
    private readonly (int X, int Y) _entrance;
    private readonly ushort _characterSeed;
    private readonly TimeProvider _clock;
    private readonly DungeonRandom _random;
    private readonly bool[] _usedTypes = new bool[TypesPerFloor];

    // The keep level changes option (#187): per level left during this visit, the cells the player changed from the generated layout that
    // are put back when the level is generated again. Only destroyed force fields and found secret doors are kept.
    private readonly Dictionary<int, List<(int X, int Y, DungeonCell Cell)>> _kept = [];

    internal int Level { get; private set; } = 1;
    internal (int X, int Y) Entrance => _entrance;
    internal (int X, int Y) Position { get; private set; } = (1, 1);
    internal OutDirection Facing { get; private set; } = OutDirection.South;
    internal DungeonLevel Grid { get; private set; }

    /// <summary>Requests an OUT play_sound (0476) id; the session gates it on the sound flag.</summary>
    internal Action<int> Sound { get; set; } = static _ => { };

    internal DungeonRun(
        (int X, int Y) entrance,
        ushort characterSeed,
        TimeProvider clock,
        DungeonRandom? random = null)
    {
        _entrance = entrance;
        _characterSeed = characterSeed;
        _clock = clock;
        _random = random ?? new DungeonRandom(0);
        Grid = Generate();
    }

    private DungeonLevel Generate()
    {
        var grid = new DungeonLevel(
            _entrance,
            _characterSeed,
            Level,
            DungeonRandom.ContentsSeed(_clock.GetLocalNow()),
            _random);
        Array.Clear(_usedTypes);
        for (int i = 0; i < InitialSpawns; i++)
        {
            Spawn(grid);
        }

        return grid;
    }

    // The cells of a level that differ from its generated layout in the two ways the option keeps: a force field destroyed (now open) and a
    // secret door found (now a door). The layout comes from its own seed (4761), so a fresh generator draws it without touching the game's.
    private List<(int X, int Y, DungeonCell Cell)> Changes(DungeonLevel grid, int level)
    {
        var layout = new DungeonLevel(_entrance, _characterSeed, level, 0);
        List<(int X, int Y, DungeonCell Cell)> changes = [];
        for (int x = 1; x < DungeonLevel.Border; x++)
        {
            for (int y = 1; y < DungeonLevel.Border; y++)
            {
                var (was, now) = (layout[x, y], grid[x, y]);
                if ((was == DungeonCell.Field && now == DungeonCell.Open) || (was == DungeonCell.SecretDoor && now == DungeonCell.Door))
                {
                    changes.Add((x, y, now));
                }
            }
        }

        return changes;
    }

    internal static (int X, int Y) Delta(OutDirection direction) => direction switch
    {
        OutDirection.West => (-1, 0),
        OutDirection.East => (1, 0),
        OutDirection.North => (0, -1),
        _ => (0, 1)
    };

    private DungeonCell Current => Grid.TerrainAt(Position);

    private (int X, int Y) Ahead(int distance = 1)
    {
        var (dx, dy) = Delta(Facing);
        return (Position.X + dx * distance, Position.Y + dy * distance);
    }

    internal bool Forward()
    {
        var target = Ahead();
        if (!Grid.IsFree(target) || (Grid.TerrainAt(target) == DungeonCell.Door && Current == DungeonCell.Door))
        {
            return false;
        }

        Position = target;
        return true;
    }

    internal void Turn((int X, int Y) direction) => Facing = direction switch
    {
        (-1, 0) => OutDirection.West,
        (1, 0) => OutDirection.East,
        (0, -1) => OutDirection.North,
        _ => OutDirection.South
    };

    internal bool Search()
    {
        var (dx, dy) = Delta(Facing);
        int x = Position.X + dx, y = Position.Y + dy;
        if (Current == DungeonCell.Door || Grid[x, y] != DungeonCell.SecretDoor)
        {
            return false;
        }

        Grid[x, y] = DungeonCell.Door;
        return true;
    }

    /// <summary>
    /// K)limb (4a..: generate_dungeon_level 4761 on every level change). With <paramref name="keepChanges"/> (the keep level changes option,
    /// #187, a gameplay change), the level left keeps its destroyed force fields and found secret doors for the rest of this visit, and a
    /// level visited before gets them back once generated; without it the kept changes are dropped, as DOS keeps none.
    /// </summary>
    internal DungeonCommandResult Climb(bool keepChanges = false)
    {
        var cell = Current;
        if (cell is not (DungeonCell.LadderDown or DungeonCell.LadderUp))
        {
            return DungeonCommandResult.NoLadder;
        }

        if (Facing is OutDirection.West or OutDirection.East)
        {
            return DungeonCommandResult.FaceLadder;
        }

        if (keepChanges)
        {
            _kept[Level] = Changes(Grid, Level);
        }
        else
        {
            _kept.Clear();
        }

        Level += cell == DungeonCell.LadderUp ? -1 : 1;
        if (Level == 0)
        {
            return DungeonCommandResult.Exited;
        }

        Grid = Generate();
        if (keepChanges && _kept.TryGetValue(Level, out var changes))
        {
            foreach (var (x, y, changed) in changes)
            {
                Grid[x, y] = changed;
            }
        }

        return cell == DungeonCell.LadderUp ? DungeonCommandResult.Ascended : DungeonCommandResult.Descended;
    }
}
