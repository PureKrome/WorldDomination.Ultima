namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed partial class DungeonRun
{
    private readonly DungeonData _data;
    private readonly (int X, int Y) _entrance;
    private readonly ushort _characterSeed;
    private readonly TimeProvider _clock;
    private readonly DungeonRandom _random;
    private readonly bool[] _usedTypes = new bool[TypesPerFloor];

    internal int Level { get; private set; } = 1;
    internal (int X, int Y) Position { get; private set; } = (1, 1);
    internal OutDirection Facing { get; private set; } = OutDirection.South;
    internal DungeonLevel Grid { get; private set; }

    /// <summary>Requests an OUT play_sound (0476) id; the session gates it on the sound flag.</summary>
    internal Action<int> Sound { get; set; } = static _ => { };

    internal DungeonRun(
        DungeonData data,
        (int X, int Y) entrance,
        ushort characterSeed,
        TimeProvider clock,
        DungeonRandom? random = null)
    {
        _data = data;
        _entrance = entrance;
        _characterSeed = characterSeed;
        _clock = clock;
        _random = random ?? new DungeonRandom(0);
        Grid = Generate();
    }

    private DungeonLevel Generate()
    {
        var grid = new DungeonLevel(
            _data,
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

    internal DungeonCommandResult Climb()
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

        Level += cell == DungeonCell.LadderUp ? -1 : 1;
        if (Level == 0)
        {
            return DungeonCommandResult.Exited;
        }

        Grid = Generate();
        return cell == DungeonCell.LadderUp ? DungeonCommandResult.Ascended : DungeonCommandResult.Descended;
    }
}
