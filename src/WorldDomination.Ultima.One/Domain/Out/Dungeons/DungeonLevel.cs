namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed class DungeonLevel
{
    private const int Size = 11;
    internal const int Border = Size - 1;
    internal const int Bottom = 10;
    internal const int Chest = 4, Coffin = 5, Empty = -1, Moved = 1000;
    private readonly DungeonCell[] _cells = new DungeonCell[Size * Size];
    private readonly int[] _items = new int[Size * Size];
    private readonly int[] _monsters = new int[Size * Size];
    private readonly int[] _hits = new int[Size * Size];

    internal DungeonCell this[int x, int y]
    {
        get => _cells[x * Size + y];
        set => _cells[x * Size + y] = value;
    }

    internal int ItemAt(int x, int y) => _items[x * Size + y];
    internal int ItemAt((int X, int Y) cell) => ItemAt(cell.X, cell.Y);
    internal void SetItem((int X, int Y) cell, int item) => _items[cell.X * Size + cell.Y] = item;
    internal int MonsterAt((int X, int Y) cell) => _monsters[cell.X * Size + cell.Y];
    internal void SetMonster((int X, int Y) cell, int type) => _monsters[cell.X * Size + cell.Y] = type;
    internal int HitsAt((int X, int Y) cell) => _hits[cell.X * Size + cell.Y];
    internal void SetHits((int X, int Y) cell, int hits) => _hits[cell.X * Size + cell.Y] = hits;
    internal DungeonCell TerrainAt((int X, int Y) cell) => this[cell.X, cell.Y];
    internal bool IsFree((int X, int Y) cell) => MonsterAt(cell) == Empty && !BlocksMovement(TerrainAt(cell));

    internal void ClearMoves()
    {
        for (int i = 0; i < _items.Length; i++)
        {
            if (_items[i] >= Moved)
            {
                _items[i] -= Moved;
            }
        }
    }

    internal DungeonLevel(
        DungeonData data,
        (int X, int Y) entrance,
        ushort characterSeed,
        int level,
        ushort contentsSeed,
        DungeonRandom? random = null)
    {
        var rng = random ?? new DungeonRandom(0);
        rng.Reseed(unchecked((ushort)(entrance.X * 5 + entrance.Y * 3 + level * 17 + characterSeed)));
        Array.Fill(_monsters, Empty);
        for (int i = 0; i < Size; i++)
        {
            this[i, 0] = this[0, i] = this[i, Border] = this[Border, i] = DungeonCell.Wall;
        }

        for (int x = 2; x < Border; x += 2)
        {
            for (int y = 1; y < Border; y++)
            {
                this[x, y] = (DungeonCell)(rng.Next(1, 4) - 1);
            }
        }

        PlaceBlocks(data, level, rng);
        rng.Reseed(contentsSeed);
        PlaceItems(level, rng);
        PlaceLadders(level);
    }

    private void PlaceBlocks(DungeonData data, int level, DungeonRandom rng)
    {
        for (int i = 0; i <= level * 2; i++)
        {
            var cell = rng.Next(1, 255) < 161 ? DungeonCell.Wall : DungeonCell.Field;
            int index = rng.Next(1, DungeonData.BlockCount) - 1;
            var (x, y) = data.Block(index);
            if ((level & 1) == 0)
            {
                (x, y) = (y, x);
            }

            this[x, y] = cell;
        }
    }

    private void PlaceItems(int level, DungeonRandom rng)
    {
        for (int i = 0; i <= level; i++)
        {
            int kind = rng.Next(1, 100);
            int x = rng.Next(10, 99) / 10;
            int y = rng.Next(10, 99) / 10;
            if (!BlocksMovement(this[x, y]))
            {
                _items[x * Size + y] = Chest + (kind & 1);
            }
        }
    }

    private void PlaceLadders(int level)
    {
        bool odd = (level & 1) != 0;
        this[1, 2] = DungeonCell.Open;
        this[3, 7] = odd ? DungeonCell.LadderDown : DungeonCell.LadderUp;
        this[7, 3] = level is 1 or Bottom ? DungeonCell.Open : odd ? DungeonCell.LadderUp : DungeonCell.LadderDown;
        if (level == 1)
        {
            this[1, 1] = DungeonCell.LadderUp;
        }
    }

    internal static bool StopsSight(DungeonCell cell) =>
        cell is DungeonCell.Wall or DungeonCell.SecretDoor or DungeonCell.Door;

    internal static bool BlocksMovement(DungeonCell cell) =>
        cell is DungeonCell.Wall or DungeonCell.SecretDoor or DungeonCell.Field;
}
