namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The three cell bytes the renderer stores for the engine at the end of <c>6000</c> (<c>6029-6074</c>): <c>[14]</c> the player's own cell, <c>[15]</c> the cell ahead
/// (position plus facing) and <c>[16]</c> the cell behind (position minus facing), each the whole byte (terrain nibble and monster nibble), read with <c>68c0</c> and
/// the coordinates unmasked. They are written whether or not the scene is drawn. Readers: <c>D</c> <c>[14] and 0x20</c> (<c>3370</c>), <c>K</c> <c>[14] and 0x10</c> (<c>3812</c>),
/// the forward step <c>[15] and 0xf</c> or <c>[15] = 0x80</c> (<c>286d-2889</c>) and the step back <c>[16] and 0x8f</c> (<c>2983-2988</c>).
/// </summary>
/// <param name="Here">The cell the player stands in (<c>[14]</c>).</param>
/// <param name="Ahead">The cell ahead (<c>[15]</c>).</param>
/// <param name="Behind">The cell behind (<c>[16]</c>).</param>
public readonly record struct DungeonFlags(byte Here, byte Ahead, byte Behind)
{
    private const byte BehindBlockedMask = 0x8f;

    /// <summary>Reads the three cells (<c>6029-6074</c>).</summary>
    public static DungeonFlags Read(DungeonMap map, DungeonViewpoint view)
    {
        ArgumentNullException.ThrowIfNull(map);
        byte fx = (byte)view.FacingX;
        byte fy = (byte)view.FacingY;
        return new DungeonFlags(
            map.CellAt(view.Level, view.X, view.Y),
            map.CellAt(view.Level, (byte)(view.X + fx), (byte)(view.Y + fy)),
            map.CellAt(view.Level, (byte)(view.X - fx), (byte)(view.Y - fy)));
    }

    /// <summary>The cell ahead holds a monster or is exactly the plain wall <c>0x80</c>: the forward step refuses (<c>286d-2889</c>).</summary>
    public bool ForwardBlocked => (Ahead & DungeonCell.MonsterNibbleMask) != 0 || Ahead == DungeonCell.Solid;

    /// <summary>The cell behind holds a monster or has bit 7 or bits 0 to 3 set: the step back refuses (<c>2983-2988</c>).</summary>
    public bool BackwardBlocked => (Behind & BehindBlockedMask) != 0;

    /// <summary>The player's cell has bit 5 set: <c>D</c> goes down in a dungeon (<c>3370</c>).</summary>
    public bool HereHasLadderDown => (Here & DungeonCell.LadderDown) != 0;

    /// <summary>The player's cell has bit 4 set: <c>K</c> goes up in a dungeon (<c>3812</c>).</summary>
    public bool HereHasLadderUp => (Here & DungeonCell.LadderUp) != 0;
}
