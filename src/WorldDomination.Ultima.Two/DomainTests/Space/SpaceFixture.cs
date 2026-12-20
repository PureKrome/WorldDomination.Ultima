using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Talk;
using WorldDomination.Ultima.Two.DomainTests.Overworld;
using WorldDomination.Ultima.Two.DomainTests.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Space;

/// <summary>A started world with a rocket under the player: armour REFLECT, fuel, and the record bytes the flight reads, all editable.</summary>
internal sealed class SpaceFixture
{
    public const int Fuel = 0xaf;
    public const int Armour = 0x2c;
    public const int StrangeCoin = 0xad;

    public SpaceFixture(byte fuel = 0x10, byte armour = 5)
    {
        World = new WorldFixture();
        World.AddMapSet(2, 0);
        State = World.Start(era: 2, map: 0, x: 10, y: 12);
        State.AvatarTile = 0x28;
        Record[Fuel] = fuel;
        Record[Armour] = armour;
    }

    public WorldFixture World { get; }

    public OverworldState State { get; }

    public byte[] Record => State.PlayerBytes;

    /// <summary>Adds the three files of a planet map (the <c>G</c> family) filled with <paramref name="fill"/>.</summary>
    public byte[] AddPlanet(byte destination, byte fill = 0x08)
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Planet, destination, 0);
        byte[] map = World.AddMap(names.Map, fill);
        World.AddMonsters(names.Monsters);
        return map;
    }

    public static IRandomByte Random(params byte[] values) => new FixedRandom(values);
}
