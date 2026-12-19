namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// A step direction. The main loop compares the key with the four direction codes at <c>DS:026e-0271</c> (north, south, east, west; initial
/// <c>0e 19 05 17</c>, which the arrow-key table at <c>CS:4f09</c> also produces) and then moves <c>[1]</c> or <c>[0]</c> (<c>094f-09d5</c>).
/// </summary>
public enum Direction
{
    /// <summary>Key <c>[26e]</c>: <c>DEC [1]</c>, the tile is <c>[15]</c>.</summary>
    North,

    /// <summary>Key <c>[26f]</c>: <c>INC [1]</c>, the tile is <c>[16]</c>.</summary>
    South,

    /// <summary>Key <c>[270]</c>: <c>INC [0]</c>, the tile is <c>[17]</c>.</summary>
    East,

    /// <summary>Key <c>[271]</c>: <c>DEC [0]</c>, the tile is <c>[18]</c>.</summary>
    West
}
