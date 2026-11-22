namespace WorldDomination.Ultima.One.Domain.Out.Dungeons;

internal sealed class DungeonLevel
{
    private const int Size = 11, Border = Size - 1;
    internal const int Bottom = 10;
    private readonly DungeonCell[] _cells = new DungeonCell[Size * Size];
    private readonly byte[] _items = new byte[Size * Size];

    internal DungeonCell this[int x, int y]
    {
        get => _cells[x * Size + y];
        set => _cells[x * Size + y] = value;
    }

    internal int ItemAt(int x, int y) => _items[x * Size + y];

    internal DungeonLevel(
        DungeonData data,
        (int X, int Y) entrance,
        ushort characterSeed,
        int level,
        ushort contentsSeed)
    {
        var rng = new DungeonRandom(unchecked((ushort)(entrance.X * 5 + entrance.Y * 3 + level * 17 + characterSeed)));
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
        PlaceItems(level, new DungeonRandom(contentsSeed));
        PlaceLadders(level);
    }

    private void PlaceBlocks(DungeonData data, int level, DungeonRandom rng)
    {
        for (int i = 0; i <= level * 2; i++)
        {
            var cell = rng.Next(1, 255) < 161 ? DungeonCell.Wall : DungeonCell.Field;
            int index = rng.Next(1, DungeonData.BlockCount) - 1;
            if (index < 0)
            {
                // OUT reads the preceding words here; the resulting write is outside the level.
                continue;
            }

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
            if (this[x, y] is not (DungeonCell.Wall or DungeonCell.SecretDoor or DungeonCell.Field))
            {
                _items[x * Size + y] = (byte)(4 + (kind & 1));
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
}
