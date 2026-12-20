namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>The three file names one map uses: the map, its monsters and its talk block.</summary>
/// <param name="Map">The map file (<c>MAPX##</c> or <c>MAPG##</c>).</param>
/// <param name="Monsters">The monster file (<c>MONX##</c> or <c>MONG##</c>).</param>
/// <param name="Talk">The talk file (<c>TLKX##</c> or <c>TLKG##</c>).</param>
public sealed record MapFileSet(string Map, string Monsters, string Talk);
