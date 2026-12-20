using WorldDomination.Ultima.Two.Domain.Bugs;
using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.DomainTests.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Talk;

/// <summary>A sub-map with a counter and a shopkeeper in front of the player, or a person next to the player; the player record is edited in place.</summary>
internal sealed class TalkFixture
{
    public const byte CounterTile = 0x7c;
    public const byte ShopkeeperTile = 0x68;

    public OverworldState State { get; }

    public byte[] Record => State.PlayerBytes;

    public byte[] Map { get; }

    public TalkFixture(byte map, byte x, byte y)
    {
        var fixture = new WorldFixture();
        Map = fixture.AddMapSet(2, map);
        State = fixture.Start(era: 2, map: map, x: x, y: y);
        SetGold(0x99, 0x99);
    }

    /// <summary>Puts a counter east of the player and a shopkeeper behind it.</summary>
    public TalkFixture WithShopEast()
    {
        Map[(State.Y * WorldMap.Side) + State.X + 1] = CounterTile;
        Map[(State.Y * WorldMap.Side) + State.X + 2] = ShopkeeperTile;
        State.Map = WorldMap.TryCreate(Map, out var map) ? map! : throw new InvalidOperationException();
        return this;
    }

    public void SetGold(byte high, byte low)
    {
        Record[0x22] = high;
        Record[0x23] = low;
    }

    public (byte High, byte Low) Gold => (Record[0x22], Record[0x23]);

    /// <summary>Sets slot 1 to a person east of the player.</summary>
    public void PersonEast(byte tile, byte objectByte = 0)
    {
        State.Monsters[3, 1] = tile;
        State.Monsters[0, 1] = (byte)(State.X + 1);
        State.Monsters[1, 1] = State.Y;
        State.Monsters[5, 1] = objectByte;
    }

    public void SetAttributes(byte charisma, byte intelligence)
    {
        Record[0x18] = charisma;
        Record[0x1a] = intelligence;
    }

    public TalkSession Talk(OriginalBugs? bugs = null) => TalkSession.Start(State, Direction.East, new FixedRandom(), bugs);

    /// <summary>Answers each key in turn.</summary>
    public static void Type(TalkSession session, string keys)
    {
        foreach (char key in keys)
        {
            session.Answer((byte)key);
        }
    }
}

/// <summary>A random source that returns the given bytes in turn, then 0.</summary>
internal sealed class FixedRandom(params byte[] values) : IRandomByte
{
    private int _next;

    public int Calls => _next;

    public byte Next() => _next < values.Length ? values[_next++] : (byte)(_next++ * 0);
}
