namespace WorldDomination.Ultima.Two.PresentationTests.Idle.MapViewDrawerTests;

internal static class MapViewDrawerFixture
{
    internal const byte Grass = 4;

    internal const int WaterCell = 21;

    internal static MapViewCells Cells(TileAnimation animation, byte value)
    {
        var view = new byte[MapViewCells.Count];
        Array.Fill(view, Grass);
        view[WaterCell] = value;
        var cells = new MapViewCells();
        cells.Redraw(view, animation);
        return cells;
    }

    internal static TileSet Tiles()
    {
        var pixels = new byte[TileSet.Count * TileSet.PixelBytes];
        for (int i = 0; i < pixels.Length; i++)
        {
            int row = i % TileSet.PixelBytes / TileSet.RowBytes;
            pixels[i] = i / TileSet.PixelBytes == Grass >> 1 ? (byte)0x55 : (byte)((row & 3) << 6);
        }

        return TileSet.FromPixels(pixels);
    }
}
