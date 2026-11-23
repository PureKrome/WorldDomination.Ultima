namespace WorldDomination.Ultima.One.Domain.Space;

internal sealed partial class SpaceFlightScene
{
    // 0fbc/0f62: the boxed panel over the current view, shared by the scan (14e5) and the Ace message (21fc).
    internal void DrawPanel()
    {
        ScanLine(31, 23, 287, 127, visible: false);
        int accent = _pixelsPerByte == 4 ? 2 : 1;
        ScanLine(34, 26, 284, 26, color: accent);
        ScanLine(34, 124, 284, 124, color: accent);
        ScanLine(34, 26, 34, 124, color: accent);
        ScanLine(284, 26, 284, 124, color: accent);
    }

    internal void DrawAcePanel() => DrawPanel();

    // 5bfc: the Ztats bar across rows 152-159 (accent fill, white edges). Nothing later clears those rows, so a view
    // redraw keeps it.
    internal void DrawDecorBar()
    {
        _decorBar = true;
        PaintDecorBar();
    }

    private void PaintDecorBar()
    {
        int accent = _pixelsPerByte == 4 ? 2 : 1;
        ScanLine(80, 153, 216, 158, color: accent);
        ScanLine(80, 159, 216, 159);
        ScanLine(80, 152, 216, 152);
    }

    private void ClearSurface()
    {
        Array.Clear(_surface);
        if (_decorBar)
        {
            PaintDecorBar();
        }
    }

    // 538f with color 0: clear an inclusive pixel rectangle (the Ztats screen clears (8,8)-(311,151)).
    internal void ClearRectangle(int x, int y, int endX, int endY) => ScanLine(x, y, endX, endY, visible: false);

    internal void DrawScan(SpaceSectorGrid grid)
    {
        DrawPanel();
        ScanLine(130, 44, 200, 44);
        ScanLine(130, 115, 200, 115);
        ScanLine(130, 44, 130, 115);
        ScanLine(200, 44, 200, 115);
        for (int x = 0; x < SpaceSectorGrid.Size; x++)
        {
            for (int y = 0; y < SpaceSectorGrid.Size; y++)
            {
                DrawScanCell(grid, (x, y), visible: true);
            }
        }
    }

    // 142b: threats obscure stations, and stations obscure the first feature.
    internal void DrawScanCell(SpaceSectorGrid grid, (int X, int Y) position, bool visible)
    {
        int x = 132 + 10 * position.X, y = 46 + 10 * position.Y;
        var sector = grid[position];
        if (!visible)
        {
            for (int row = 0; row < 9; row++)
            {
                ScanLine(x, y + row, x + 7, y + row, visible: false);
            }
        }
        else if (sector.Enemies != 0)
        {
            for (int i = 0; i < 2; i++)
            {
                ScanLine(x + i, y, x + i, y + 7);
                ScanLine(x + 5 + i, y, x + 5 + i, y + 7);
                ScanLine(x, y + 3 + i, x + 6, y + 3 + i);
            }
        }
        else
        {
            DrawPeacefulScanCell(sector, x, y);
        }
    }

    private void DrawPeacefulScanCell(SpaceSector sector, int x, int y)
    {
        if (sector.Station.X != 0)
        {
            for (int i = 3; i < 5; i++)
            {
                ScanLine(x + i, y, x + i, y + 7);
                ScanLine(x, y + i, x + 7, y + i);
            }
        }
        else if (sector.Hazard.X != 0)
        {
            for (int i = 0; i < 3; i++)
            {
                ScanLine(x + 3 - i, y + 1 + i, x + 3 + i, y + 1 + i);
                ScanLine(x + 3 - i, y + 6 - i, x + 3 + i, y + 6 - i);
            }
        }
        else
        {
            int accent = _pixelsPerByte == 4 ? 2 : 1;
            Pixel(x + 1, y + 1, White);
            Pixel(x + 3, y + 3, BeamColor);
            Pixel(x + 6, y + 2, accent);
            Pixel(x + 4, y + 5, White);
            Pixel(x + 2, y + 6, accent);
        }
    }

    private void ScanLine(int x, int y, int endX, int endY, bool visible = true, int? color = null)
    {
        int ink = visible ? color ?? White : 0;
        for (int row = y; row <= endY; row++)
        {
            for (int col = x; col <= endX; col++)
            {
                Pixel(col, row, ink);
            }
        }
    }
}
