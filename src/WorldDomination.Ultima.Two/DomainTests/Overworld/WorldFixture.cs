using WorldDomination.Ultima.Two.Domain.Overworld;
using WorldDomination.Ultima.Two.Domain.Saves;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

/// <summary>Builds small synthetic worlds: a store with map, monster, talk and player files, and a started <see cref="OverworldState"/>.</summary>
internal sealed class WorldFixture
{
    public InMemoryGameFileStore Store { get; } = new();

    public byte[] Player { get; } = new byte[PlayerRecord.FileSize];

    /// <summary>Adds a map file (0x1080 bytes: the map plus a 0x80 tail starting with 0x1a) whose cells default to <paramref name="fill"/>.</summary>
    public byte[] AddMap(string name, byte fill = 0x08)
    {
        var bytes = new byte[WorldMap.Size + 0x80];
        Array.Fill(bytes, fill, 0, WorldMap.Size);
        bytes[WorldMap.Size] = 0x1a;
        Store.Add(name, bytes);
        return bytes;
    }

    public void AddMonsters(string name) => Store.Add(name, new byte[MonsterBlock.Size + 0x80]);

    public void AddTalk(string name, byte first = 0) => Store.Add(name, [first, .. new byte[MonsterBlock.Size + 0x7f]]);

    /// <summary>Adds the three files of a map and the player file.</summary>
    public byte[] AddMapSet(byte era, byte map, byte fill = 0x08)
    {
        var names = MapFileNames.ForLoad(MapFileFamily.Era, era, map);
        var bytes = AddMap(names.Map, fill);
        AddMonsters(names.Monsters);
        AddTalk(names.Talk);
        return bytes;
    }

    public OverworldState Start(byte era = 2, byte map = 0, byte x = 20, byte y = 20)
    {
        Player[PlayerOffsets.Era] = era;
        Player[PlayerOffsets.Map] = map;
        Player[PlayerOffsets.SavedX] = x;
        Player[PlayerOffsets.SavedY] = y;
        Player[0] = (byte)'A';
        Player[PlayerOffsets.Food] = 0x04;
        Player[PlayerOffsets.HitPoints] = 0x04;
        Store.Add(MapFileNames.Player, [.. Player]);
        PlayerRecord.TryRead(Player, out var record);
        var fault = OverworldState.TryStart(record!, Store, out var state);
        fault.ShouldBeNull();
        return state!;
    }
}
