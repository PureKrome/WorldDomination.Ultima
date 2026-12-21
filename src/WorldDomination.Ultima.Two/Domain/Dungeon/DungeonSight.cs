namespace WorldDomination.Ultima.Two.Domain.Dungeon;

/// <summary>
/// The cells along the line of sight, sampled by <c>6078</c> for depths 0 (the player's cell) to 7: the terrain nibble to the left, ahead and to the right, and the monster
/// number ahead. Left of the facing <c>(fx, fy)</c> is <c>(fy, -fx)</c>. Each sample position is masked with <c>0x3f</c> before the step is added, in bytes.
/// </summary>
public sealed class DungeonSight
{
    /// <summary>The number of depths sampled, 8.</summary>
    public const int Depths = 8;

    private const byte CoordinateMask = 0x3f;

    private DungeonSight()
    {
    }

    /// <summary>The terrain nibbles to the left (<c>DS:048f</c>).</summary>
    public byte[] Left { get; } = new byte[Depths];

    /// <summary>The terrain nibbles ahead (<c>DS:0497</c>).</summary>
    public byte[] Center { get; } = new byte[Depths];

    /// <summary>The terrain nibbles to the right (<c>DS:049f</c>).</summary>
    public byte[] Right { get; } = new byte[Depths];

    /// <summary>The monster number (0 to 7) ahead (<c>DS:04af</c>).</summary>
    public byte[] Monster { get; } = new byte[Depths];

    /// <summary>Samples the map (<c>6078</c>).</summary>
    public static DungeonSight Sample(DungeonMap map, DungeonViewpoint view)
    {
        ArgumentNullException.ThrowIfNull(map);
        var sight = new DungeonSight();
        byte fx = (byte)view.FacingX;
        byte fy = (byte)view.FacingY;
        byte leftX = (byte)(view.X + fy);
        byte leftY = (byte)(view.Y - fx);
        byte centerX = view.X;
        byte centerY = view.Y;
        byte rightX = (byte)(view.X - fy);
        byte rightY = (byte)(view.Y + fx);
        for (int i = 0; i < Depths; i++)
        {
            byte x = (byte)(leftX & CoordinateMask);
            byte y = (byte)(leftY & CoordinateMask);
            leftX = (byte)(x + fx);
            leftY = (byte)(y + fy);
            sight.Left[i] = (byte)(map.CellAt(view.Level, x, y) & DungeonCell.TerrainMask);

            x = (byte)(centerX & CoordinateMask);
            y = (byte)(centerY & CoordinateMask);
            centerX = (byte)(x + fx);
            centerY = (byte)(y + fy);
            byte cell = map.CellAt(view.Level, x, y);
            sight.Center[i] = (byte)(cell & DungeonCell.TerrainMask);
            sight.Monster[i] = (byte)(cell & DungeonCell.MonsterKindMask);

            x = (byte)(rightX & CoordinateMask);
            y = (byte)(rightY & CoordinateMask);
            rightX = (byte)(x + fx);
            rightY = (byte)(y + fy);
            sight.Right[i] = (byte)(map.CellAt(view.Level, x, y) & DungeonCell.TerrainMask);
        }

        return sight;
    }
}
