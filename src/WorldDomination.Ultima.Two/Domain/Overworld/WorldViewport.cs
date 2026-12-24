namespace WorldDomination.Ultima.Two.Domain.Overworld;

/// <summary>
/// The cells of the 64 x 64 world map that the 20 x 10 map view shows around the player (<c>5ab1-5c6d</c>, see <see cref="OverworldState.RefreshView"/>): the view starts 9 columns and 5 rows
/// before the player and, on the world map, wraps around the edges. Used to keep which cells have been seen (U2-H3).
/// </summary>
public static class WorldViewport
{
    private const byte WrapMask = 0x3f;

    /// <summary>The map cells in the view of a player at (<paramref name="x"/>, <paramref name="y"/>); a cell outside the map is left out when the view does not wrap.</summary>
    /// <param name="x">The player x.</param>
    /// <param name="y">The player y.</param>
    /// <param name="wrap">Whether the view wraps (the world map, <see cref="OverworldState.WrapViewMode"/>).</param>
    public static IEnumerable<(int X, int Y)> Cells(byte x, byte y, bool wrap)
    {
        byte left = (byte)(x - OverworldState.ViewLeftOffset);
        byte top = (byte)(y - OverworldState.ViewTopOffset);
        for (int row = 0; row < OverworldState.ViewRows; row++)
        {
            for (int column = 0; column < OverworldState.ViewColumns; column++)
            {
                byte cellX = (byte)(left + column);
                byte cellY = (byte)(top + row);
                if (wrap)
                {
                    yield return (cellX & WrapMask, cellY & WrapMask);
                }
                else if (cellX < WorldMap.Side && cellY < WorldMap.Side)
                {
                    yield return (cellX, cellY);
                }
            }
        }
    }
}
