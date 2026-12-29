using WorldDomination.Ultima.Two.Domain.Idle;
using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.Presentation.Idle;

/// <summary>
/// Draws the map view from <see cref="MapViewCells"/>, with each animated tile in the rotation it was last drawn in (<c>4aad</c>, <c>4a74</c>). It may run on every frame: the
/// picture only changes when the cells do. Evidence: docs/ultima2/exe/ULTIMAII-idle.md.
/// </summary>
public static class MapViewDrawer
{
    /// <summary>Draws every cell that holds a picture; a cell with nothing drawn yet is left alone.</summary>
    public static void Draw(CgaVideo video, TileSet tiles, MapViewCells cells)
    {
        ArgumentNullException.ThrowIfNull(video);
        ArgumentNullException.ThrowIfNull(tiles);
        ArgumentNullException.ThrowIfNull(cells);
        Span<byte> rotated = stackalloc byte[TileSet.PixelBytes];
        for (int i = 0; i < MapViewCells.Count; i++)
        {
            byte value = cells.Value(i);
            if (value == MapViewCells.NotDrawn)
            {
                continue;
            }

            // A view value is a byte offset into the word table at DS:05b0 (4ac7), so half of it is the bitmap number.
            var bitmap = tiles.Bitmap(value >> 1);
            int split = cells.TopRow(i) * TileSet.RowBytes;
            bitmap[split..].CopyTo(rotated);
            bitmap[..split].CopyTo(rotated[(TileSet.PixelBytes - split)..]);
            video.DrawTile(i % OverworldState.ViewColumns * TileSet.Side, i / OverworldState.ViewColumns * TileSet.Side, rotated);
        }
    }
}
