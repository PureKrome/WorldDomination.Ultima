namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The sub-map numbers (<c>[4a]</c>) a world map leads to; 0 is the era's world map itself and nothing sets a value above 5. The numbering is the one
/// <c>E</c> assigns (<c>3436</c> village, <c>346b</c> town, <c>34db</c> castle, <c>34ac</c> tower, <c>351c</c> dungeon; see docs/ultima2/exe/ULTIMAII-state.md, "Sub-map numbering").
/// </summary>
public enum SubMapKind : byte
{
    /// <summary>A village, entered from view value 5; text <c>-VILLAGE</c>; starts at (31, 62).</summary>
    Village = 1,

    /// <summary>A town, entered from view value 6; text <c>-TOWN</c>; starts at (31, 62).</summary>
    Town = 2,

    /// <summary>A castle, entered from view value 8; text <c>-CASTLE</c>; starts at (31, 62).</summary>
    Castle = 3,

    /// <summary>A tower, entered from view value 7; text <c>-TOWER</c>; starts at (5, 5) on level 0.</summary>
    Tower = 4,

    /// <summary>A dungeon, entered from view value 9; text <c>-DUNGEON</c>; starts at (5, 5) on level 0.</summary>
    Dungeon = 5
}
