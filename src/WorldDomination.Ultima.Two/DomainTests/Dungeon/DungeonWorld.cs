using WorldDomination.Ultima.Two.Domain.Dungeon;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Dungeon;

/// <summary>A started dungeon (map 5) of open cells with no monsters, the player at (5, 5) on a level, facing east, with 400 hit points and 400 food.</summary>
internal sealed class DungeonWorld
{
    public const int Food = PlayerOffsets.Food;
    public const int HitPoints = PlayerOffsets.HitPoints;

    public DungeonWorld(byte level = 0, byte map = 5)
    {
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, map, fill: 0);
        State = fixture.Start(2, map, 5, 5);
        State.DungeonLevel = level;
        State.FacingX = 1;
    }

    public OverworldState State { get; }

    public byte[] Record => State.PlayerBytes;

    public DungeonMap Cells => DungeonState.Cells(State);

    public DungeonWorld Cell(byte x, byte y, byte value, byte? level = null)
    {
        Cells.SetCell(level ?? State.DungeonLevel, x, y, value);
        return this;
    }

    public DungeonWorld Monster(int slot, byte x, byte y, byte kind, byte health = 0x40, byte? level = null)
    {
        byte floor = level ?? State.DungeonLevel;
        State.Monsters[0, slot] = x;
        State.Monsters[1, slot] = y;
        State.Monsters[2, slot] = health;
        State.Monsters[3, slot] = kind;
        State.Monsters[4, slot] = floor;
        return Cell(x, y, (byte)(Cells.CellAt(floor, x, y) | kind), floor);
    }

    /// <summary>
    /// The random bytes of one turn: two per empty slot for the spawn (both 0xff, so every try is for the walled cell (15, 15)), then <paramref name="bytes"/>,
    /// then 0xff for ever.
    /// </summary>
    public QueueRandom Random(params byte[] bytes)
    {
        for (byte level = 0; level < DungeonMap.LevelCount; level++)
        {
            Cells.SetCell(level, 15, 15, 0x80);
        }

        int empty = Enumerable.Range(1, MonsterBlock.SlotCount - 1).Count(slot => State.Monsters[3, slot] == 0);
        return new QueueRandom([.. Enumerable.Repeat((byte)0xff, 2 * empty), .. bytes]);
    }
}

/// <summary>Gives the queued bytes, then 0xff.</summary>
internal sealed class QueueRandom(params byte[] bytes) : IRandomByte
{
    private int _next;

    public int Calls => _next;

    public byte Next()
    {
        byte value = _next < bytes.Length ? bytes[_next] : (byte)0xff;
        _next++;
        return value;
    }
}
