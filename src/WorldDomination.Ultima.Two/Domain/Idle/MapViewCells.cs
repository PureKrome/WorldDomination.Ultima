using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Domain.Idle;

/// <summary>
/// What the map view shows: for each of the 20 x 10 cells the value drawn last (the screen cache <c>[372]</c>) and the row its bitmap was rotated to at that moment. A rotation is
/// not seen until the cell is drawn again, so the picture cannot be worked out from the map and <see cref="TileAnimation"/> alone. Evidence: docs/ultima2/exe/ULTIMAII-idle.md.
/// </summary>
public sealed class MapViewCells
{
    /// <summary>The cells of the view.</summary>
    public const int Count = OverworldState.ViewColumns * OverworldState.ViewRows;

    /// <summary>The value of a cell nothing was drawn in since the last <see cref="Reset"/>.</summary>
    public const byte NotDrawn = 0xff;

    // [2df], the player's cell (9, 5), is stored after the comparison (5b8f, 5c67), so it never carries the skip bit.
    private const int PlayerCell = 0x2df - 0x272;

    private readonly byte[] _values = new byte[Count];
    private readonly byte[] _topRows = new byte[Count];

    /// <summary>Starts with nothing drawn, as <c>0850-0862</c> does before the first view.</summary>
    public MapViewCells() => Reset();

    /// <summary>
    /// Fills the cache with <c>0xff</c>, so the next <see cref="Redraw(OverworldState, TileAnimation, bool)"/> draws every cell. The original does it at the world start
    /// (<c>0850-0862</c>), on each change to graphics mode (<c>4a5e-4a6f</c>), on leaving a tower or dungeon (<c>3851-3862</c>), at the touchdown (<c>3964-3972</c>) and after the helm's map (<c>43d7-43ed</c>).
    /// </summary>
    public void Reset()
    {
        Array.Fill(_values, NotDrawn);
        Array.Clear(_topRows);
    }

    /// <summary>The value drawn in a cell, or <see cref="NotDrawn"/>.</summary>
    /// <param name="index">Row x 20 + column.</param>
    public byte Value(int index) => _values[index];

    /// <summary>The bitmap row at the top of a cell's picture, 0 to 15.</summary>
    /// <param name="index">Row x 20 + column.</param>
    public int TopRow(int index) => _topRows[index];

    /// <summary>Draws the view of <paramref name="world"/> as its last <see cref="OverworldState.RefreshView"/> left it; see the other overload.</summary>
    public int Redraw(OverworldState world, TileAnimation animation, bool freezeWater = false)
    {
        ArgumentNullException.ThrowIfNull(world);
        Span<byte> view = stackalloc byte[Count];
        for (int i = 0; i < Count; i++)
        {
            view[i] = world.ViewCell(i % OverworldState.ViewColumns, i / OverworldState.ViewColumns);
        }

        return Redraw(view, animation, freezeWater);
    }

    /// <summary>
    /// The drawing half of <c>5ab1</c> (<c>5b33-5b4d</c>, <c>5c0b-5c25</c>, then <c>4aad</c>): a cell that shows its value already is skipped, but the force field is drawn every
    /// time and so is water unless <paramref name="freezeWater"/> is set. A drawn cell takes the rotation of this moment.
    /// </summary>
    /// <param name="view">The 200 view values, row by row.</param>
    /// <param name="animation">The rotation of the animated tiles.</param>
    /// <param name="freezeWater">The flag <c>[54e]</c> = <c>0xff</c>, which only the plane's flight sets (<c>3a5a</c>, cleared at <c>3acd</c> and <c>3b69</c>).</param>
    /// <returns>The cells drawn, which is what the time of a redraw depends on (<see cref="IdleTiming"/>).</returns>
    public int Redraw(ReadOnlySpan<byte> view, TileAnimation animation, bool freezeWater = false)
    {
        ArgumentNullException.ThrowIfNull(animation);
        ArgumentOutOfRangeException.ThrowIfNotEqual(view.Length, Count);
        int drawn = 0;
        for (int i = 0; i < Count; i++)
        {
            byte value = view[i];
            bool animated = value == TileAnimation.FieldView || (value == TileAnimation.WaterView && !freezeWater);
            if (value == _values[i] && !animated && i != PlayerCell)
            {
                continue;
            }

            _values[i] = value;
            _topRows[i] = (byte)animation.TopRow(value);
            drawn++;
        }

        return drawn;
    }
}
