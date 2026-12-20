namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>The map and monster blocks read for one map, held until the caller commits them (a map is read before any state changes).</summary>
/// <param name="Map">The 64 x 64 map.</param>
/// <param name="Monsters">The monster block.</param>
internal sealed record LoadedMaps(WorldMap Map, MonsterBlock Monsters);
