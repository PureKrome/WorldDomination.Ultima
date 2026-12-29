namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The bits of a tower or dungeon cell byte as the first-person renderer reads them (<c>6144</c>, <c>6078</c>). The high nibble is the terrain and the low nibble the monster
/// number; the renderer uses the monster number <c>and 7</c> only. Evidence: docs/ultima2/exe/ULTIMAII-dungeon-render.md.
/// </summary>
public static class DungeonCell
{
    /// <summary>Bit 7: a solid cell (a wall or a door). The view stops at it.</summary>
    public const byte Solid = 0x80;

    /// <summary>Bit 6: with <see cref="Solid"/> a door the view can pass only from the cell the player stands in.</summary>
    public const byte Door = 0x40;

    /// <summary>Bit 6 of an open cell (the same bit as <see cref="Door"/>, read in an open cell): a marker drawn on the floor (<c>66cb</c>), unless bit 4 is also set.</summary>
    public const byte Marker = 0x40;

    /// <summary>Bit 5: with <see cref="Solid"/> and <see cref="Door"/> a hidden door (it is drawn as a plain wall); in an open cell a ladder down (<c>D</c>, <c>3370</c>).</summary>
    public const byte Hidden = 0x20;

    /// <summary>Bit 4: in an open cell a ladder up (<c>K</c>, <c>3812</c>).</summary>
    public const byte LadderUp = 0x10;

    /// <summary>Bit 5 of an open cell (the same bit as <see cref="Hidden"/>, read in an open cell): a ladder down.</summary>
    public const byte LadderDown = 0x20;

    /// <summary>The terrain nibble.</summary>
    public const byte TerrainMask = 0xf0;

    /// <summary>The monster number nibble, as the engine reads it.</summary>
    public const byte MonsterNibbleMask = 0x0f;

    /// <summary>The monster number as the renderer reads it (<c>6109</c>: <c>and 7</c>).</summary>
    public const byte MonsterKindMask = 0x07;
}
