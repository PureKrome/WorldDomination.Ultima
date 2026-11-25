using System.Drawing.Imaging;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Application;

// SPACE text overlay: the four-row message area with its prompt markers, the Shld/Fuel readouts, the blinking cursor
// and the Ztats frame-title caps (5b4c, 5c82, 5662, 5704, 6ad8, 0682, 06fb, 63ae).
internal sealed partial class LauncherWindow
{
    private const int SpaceMessageRowsAbovePrompt = 3, SpaceMessageFirstRow = 21, SpaceMessageLogRows = 4, SpaceLogColumns = 30;
    private static readonly IReadOnlyList<(int X, int Y, SpaceTextColor Color)> SpaceGlyphRight = SpaceGlyph.Pixels(pointRight: true);
    private static readonly IReadOnlyList<(int X, int Y, SpaceTextColor Color)> SpaceGlyphLeft = SpaceGlyph.Pixels(pointRight: false);

    // 5b4c: the four-row text log at the bottom of the screen, text rows 21-24, with the ► prompt marker in column 0.
    private void DrawSpaceLog(
        Graphics graphics,
        IReadOnlyList<string> lines,
        IReadOnlyList<bool> markers,
        ReadOnlySpan<int> palette,
        VideoAdapter adapter,
        int rows)
    {
        int normal = palette[SpacePalette.Index(adapter, SpaceTextColor.Normal)];
        for (int i = 0; i < rows; i++)
        {
            DrawText(graphics, new(1, SpaceMessageFirstRow + i, lines[i], 0), normal);
            if (markers[i])
            {
                DrawSpaceGlyph(graphics, new(0, SpaceMessageFirstRow + i, PointRight: true), palette, adapter);
            }
        }
    }

    // 5662 and 5704: the character in the accent colour with its slanted edges in white.
    private static void DrawSpaceGlyph(Graphics graphics, SpaceGlyphCell cell, ReadOnlySpan<int> palette, VideoAdapter adapter)
    {
        foreach (var (x, y, color) in cell.PointRight ? SpaceGlyphRight : SpaceGlyphLeft)
        {
            using var brush = new SolidBrush(ToColor(palette[SpacePalette.Index(adapter, color)]));
            graphics.FillRectangle(brush, cell.Column * 8 + x, cell.Row * 8 + y, 1, 1);
        }
    }

    // 6ad8: the 8 x 8 cursor block, one byte per row with the least significant bit leftmost.
    private static void DrawSpaceCursor(Graphics graphics, SpaceCursorBlock cursor, int rgb)
    {
        using var brush = new SolidBrush(ToColor(rgb));
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if ((cursor.Rows[y] >> x & 1) != 0)
                {
                    graphics.FillRectangle(brush, cursor.Column * 8 + x, cursor.Row * 8 + y, 1, 1);
                }
            }
        }
    }

    // 3ade, 0682, 06fb, 63ae, 63f9: the Shld and Fuel labels and readouts, the experience after the first kill and the
    // coins after the first paid docking.
    private void DrawSpaceStatus(Graphics graphics, SpaceFlightSession space, ReadOnlySpan<int> palette)
    {
        foreach (var cell in space.StatusCells)
        {
            DrawText(graphics, new(cell.Column, cell.Row, cell.Text, 0), palette[space.ColorIndex(cell.Color)]);
        }
    }

    private void DrawSpaceText(Graphics graphics, ReadOnlySpan<int> palette)
    {
        if (_out?.PendingSpaceDeparture is not { } departure)
        {
            return;
        }

        var adapter = departure.Transfer.Handoff.Adapter;
        int normal = palette[SpacePalette.Index(adapter, SpaceTextColor.Normal)];
        if (_space is { } space)
        {
            DrawSpaceStatus(graphics, space, palette);
            int rows = space.ShowingStats ? SpaceMessageRowsAbovePrompt : SpaceMessageLogRows;
            if (space.ShowingStats)
            {
                foreach (var cell in space.StatsCells)
                {
                    DrawText(graphics, new(cell.Column, cell.Row, cell.Text, 0), palette[space.ColorIndex(cell.Color)]);
                }

                foreach (var glyph in space.StatsGlyphs)
                {
                    DrawSpaceGlyph(graphics, glyph, palette, adapter);
                }

                var (column, row, prompt) = space.StatsPrompt;
                DrawText(graphics, new(column, row, prompt, 0), normal);
            }
            else if (space.ShowingAce)
            {
                foreach (var (column, row, text) in space.AcePanelText)
                {
                    DrawText(graphics, new(column, row, text, 0), normal);
                }
            }
            else if (space.ShowingScan)
            {
                var (titleColumn, titleRow, title) = space.ScanTitle;
                DrawText(graphics, new(titleColumn, titleRow, title, 0), normal);

                // Host prompt: the DOS scan waits for a key without printing anything.
                DrawText(graphics, new(1, 17, "Press a key to return.", 0), normal);
            }
            else
            {
                DrawSpaceHostHud(graphics, space, normal);
            }

            DrawSpaceLog(graphics, space.MessageLines, space.PromptMarkers, palette, adapter, rows);
            if (space.Cursor is { } cursor)
            {
                DrawSpaceCursor(graphics, cursor, normal);
            }
        }
        else if (_spaceLoadError is { } error)
        {
            DrawText(graphics, new(1, 1, "Could not load SPACE flight assets.", 0), normal);
            DrawText(graphics, new(1, 3, error, 0), normal);
        }
    }

    // 3a4e, 5b4c, 5c82: the countdown writes glyph cells on OUT's bottom rows, and each print_line scrolls the log window
    // (text rows 21-24, columns 0-29) up one text row and clears row 24. The first drawn frame is OUT's, so the four log
    // rows of pixels are captured then; SpaceLiftOff.BackgroundRows says which captured row each screen row now shows.
    private unsafe void DrawSpaceLiftOffText(Graphics graphics, ReadOnlySpan<int> palette)
    {
        if (_spaceLiftOff is not { } liftOff || _out?.PendingSpaceDeparture is not { } departure)
        {
            return;
        }

        const int width = SpaceLogColumns * 8, height = SpaceMessageLogRows * 8;
        var bounds = new Rectangle(0, SpaceMessageFirstRow * 8, width, height);
        var data = _frame.LockBits(bounds, ImageLockMode.ReadWrite, _frame.PixelFormat);
        try
        {
            int stride = data.Stride / sizeof(int);
            var screen = new Span<int>((void*)data.Scan0, stride * (height - 1) + width);
            if (_spaceLiftOffBand is null)
            {
                _spaceLiftOffBand = new int[width * height];
                for (int y = 0; y < height; y++)
                {
                    screen.Slice(y * stride, width).CopyTo(_spaceLiftOffBand.AsSpan(y * width, width));
                }
            }

            for (int row = 0; row < SpaceMessageLogRows; row++)
            {
                int source = liftOff.BackgroundRows[row];
                for (int y = 0; y < 8; y++)
                {
                    var target = screen.Slice((row * 8 + y) * stride, width);
                    if (source < 0)
                    {
                        target.Fill(palette[0]);
                    }
                    else
                    {
                        _spaceLiftOffBand.AsSpan((source * 8 + y) * width, width).CopyTo(target);
                    }
                }
            }
        }
        finally
        {
            _frame.UnlockBits(data);
        }

        DrawSpaceLog(graphics, liftOff.Lines, [false, false, false, false], palette, departure.Transfer.Handoff.Adapter, SpaceMessageLogRows);
    }

    // Host-only help and status lines with no DOS counterpart (row 19 is left free for the Ztats bar).
    private void DrawSpaceHostHud(Graphics graphics, SpaceFlightSession space, int rgb)
    {
        string controls = space.IsFrontView ? "Arrows  1-8  F: fire  H: jump  I: scan"
            : "Arrows: steer  V: view  I: scan";
        DrawText(graphics, new(1, 18, controls, 0), rgb);
        var (x, y) = space.SectorPosition;
        string position = $"({x},{y})";
        DrawText(
            graphics,
            new(1, 20, space.IsFrontView ? $"Speed {space.Speed}   Vessels {space.VesselsDestroyed}   {position}" : position, 0),
            rgb);
    }
}
