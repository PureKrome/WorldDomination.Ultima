namespace WorldDomination.Ultima.One.Domain.Out.Interiors;

internal sealed partial class InteriorVisit
{
    internal const string LayoutFileName = "TCD.BIN";
    private const int Width = 38, Height = 18, LayoutSize = Width * Height;
    private const int CastleLayouts = 2, TownLayouts = 8;
    internal const int LayoutFileSize = (CastleLayouts + TownLayouts) * LayoutSize;
    private const byte Floor = 1, LockedDoor = 0x0b, Player = 0x12, HiddenTile = 0x3f;
    private const int ActorTable = 0x31dc, ActorCount = 15, ActorSize = 8, EmptyActor = -1;
    private readonly (int Tile, int X, int Y, int Hits)[] _actors;
    private readonly byte[] _layout;
    private readonly byte[] _background;
    private readonly OutExecutable _executable;

    internal OutZone Zone { get; }
    internal (int X, int Y) Position { get; private set; }
    internal int LayoutIndex { get; }
    internal int CastleQuest { get; }
    internal string Name { get; }
    internal byte CounterTile => _layout[Offset(Position.X, Position.Y)];
    internal byte[] TransportTerrain { get; } = new byte[3];

    private InteriorVisit(
        OutExecutable executable,
        OutZone zone,
        int index,
        byte[] layout,
        (int Tile, int X, int Y, int Hits)[] actors,
        int location,
        string name)
    {
        _executable = executable;
        Zone = zone;
        LayoutIndex = index;
        CastleQuest = location - (OutExecutable.FirstCastle - 1);
        Name = name;
        _layout = layout;
        _actors = actors;
        Position = zone == OutZone.Castle ? (0, 9) : (19, 17);
        _background = Array.ConvertAll(layout, tile => tile < TownTileSet.Count ? tile : Floor);
    }

    internal static InteriorVisit? Create(
        OutExecutable executable,
        ReadOnlySpan<byte> layouts,
        int location,
        string name)
    {
        bool castle = location >= OutExecutable.FirstCastle;
        int index = castle ? (location - 1) % CastleLayouts : CastleLayouts + (location - 1) % TownLayouts;
        var layout = layouts.Slice(index * LayoutSize, LayoutSize).ToArray();
        if (castle)
        {
            // 4e03–4e3a: relock both cell doors even if the file had different tiles.
            int y = index == 0 ? 14 : 4;
            layout[Offset(31, y)] = LockedDoor;
            layout[Offset(35, y)] = LockedDoor;
        }

        var actors = new (int Tile, int X, int Y, int Hits)[ActorCount];
        for (int i = 0; i < actors.Length; i++)
        {
            int offset = ActorTable + (index * ActorCount + i) * ActorSize;
            int tile = executable.SignedWord(offset);
            int x = executable.SignedWord(offset + 2);
            int y = executable.SignedWord(offset + 4);
            if (tile != EmptyActor && (tile is < 0 or >= TownTileSet.Count || !Contains(x, y)))
            {
                return null;
            }

            actors[i] = (tile, x, y, executable.SignedWord(offset + 6));
        }

        return new(
            executable,
            castle ? OutZone.Castle : OutZone.Town,
            index,
            layout,
            actors,
            location,
            name);
    }

    internal OutMoveResult Move(int dx, int dy)
    {
        var (x, y) = (Position.X + dx, Position.Y + dy);
        if (!Contains(x, y))
        {
            return OutMoveResult.ExitedInterior;
        }

        int tile = _layout[Offset(x, y)];
        if (ActorAt(x, y) != EmptyActor || tile is not (Floor or HiddenTile or >= TownTileSet.Count))
        {
            return OutMoveResult.InteriorBlocked;
        }

        // 2ef5 paints floor at the old position; it does not rewrite the TCD cell.
        _background[Offset(Position.X, Position.Y)] = Floor;
        Position = (x, y);
        return OutMoveResult.Moved;
    }

    private int ActorAt(int x, int y)
    {
        // 2355 stops at the first matching nonzero tile (including -1).
        foreach (var actor in _actors)
        {
            if (actor.X == x && actor.Y == y && actor.Tile != 0)
            {
                return actor.Tile;
            }
        }

        return EmptyActor;
    }

    internal void Draw(Span<byte> pixels, TownTileSet tiles)
    {
        // 2231 draws the entire layout and player; 22b8 paints NPCs in slot order.
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                tiles.Draw(
                    pixels,
                    _background[Offset(x, y)],
                    x,
                    y);
            }
        }

        tiles.Draw(
            pixels,
            Player,
            Position.X,
            Position.Y);
        foreach (var actor in _actors)
        {
            if (actor.Tile != EmptyActor)
            {
                tiles.Draw(
                    pixels,
                    actor.Tile,
                    actor.X,
                    actor.Y);
            }
        }
    }

    private static int Offset(int x, int y) => x * Height + y;

    private static bool Contains(int x, int y) => (uint)x < Width && (uint)y < Height;
}
