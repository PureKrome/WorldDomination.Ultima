using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Out;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// Draws one 320 x 200 frame of the game from a <see cref="FrameScene"/> into <see cref="Buffer"/>: the indexed
/// pixels first, then the text and the furniture (borders, notches, caps, cursors, boxes) on top, in the order the
/// host drew them with GDI before #155. It uses no windowing library; glyphs come from an <see cref="IGlyphSource"/>.
/// </summary>
public sealed partial class FrameComposer
{
    private const int OutBorder = 8;
    private const int OutCursorColumns = 8;
    private readonly IGlyphSource _glyphs;
    private readonly byte[] _outPixels = new byte[OutSession.ViewWidth * OutSession.ViewHeight];

    /// <summary>Initializes a new instance of the <see cref="FrameComposer"/> class.</summary>
    /// <param name="glyphs">The 8 x 8 text masks.</param>
    public FrameComposer(IGlyphSource glyphs)
    {
        _glyphs = glyphs ?? throw new ArgumentNullException(nameof(glyphs));
    }

    /// <summary>Gets the frame that <see cref="Compose"/> draws into.</summary>
    public PixelBuffer Buffer { get; } = new();

    /// <summary>Composes the scene into <see cref="Buffer"/>.</summary>
    /// <param name="scene">What to draw.</param>
    public void Compose(FrameScene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var palette = scene.Session.Palette;
        var rgb = Buffer.Pixels;
        var gen = scene.Gen;
        if (gen is null)
        {
            var indices = scene.Session.Pixels;
            for (int i = 0; i < indices.Length; i++)
            {
                rgb[i] = palette[indices[i]];
            }
        }
        else if (scene.ShowsSpaceView)
        {
            DrawSpacePixels(scene, palette);
        }
        else if (scene.Out is { PendingMondainDeparture: not null })
        {
            DrawMondainPixels(scene, palette);
        }
        else if (scene.Out is { } overworld)
        {
            // OUT view starts at (8, 8) in the shared 320 x 200 frame.
            Buffer.Clear(palette[0]);

            // GEN 3ad7 drew the whole frame before it launched OUT; OUT clears only the view and the message area.
            PaintGenBorder(gen, palette);
            overworld.DrawView(_outPixels);
            for (int y = 0; y < OutSession.ViewHeight; y++)
            {
                for (int x = 0; x < OutSession.ViewWidth; x++)
                {
                    rgb[(y + OutBorder) * PixelBuffer.Width + x + OutBorder] = palette[_outPixels[y * OutSession.ViewWidth + x]];
                }
            }
        }
        else if (gen is { Screen: GenScreen.OutHandoff } && scene.GenText is not null)
        {
            // GEN 1000:1643 clears the screen, then 1000:3ad7 draws the loading frame.
            Buffer.Clear(palette[0]);
            PaintGenBorder(gen, palette);
        }
        else
        {
            Buffer.Clear(palette[0]);
        }

        DrawTextLayer(scene, palette);
        if (scene.ShowsSpaceLiftOffOverOut)
        {
            DrawSpaceLiftOffText(scene, palette);
        }
    }

    private void DrawTextLayer(FrameScene scene, ReadOnlySpan<int> palette)
    {
        var gen = scene.Gen;
        if (scene.ShowsSpaceView)
        {
            DrawSpaceText(scene, palette);
        }
        else if (scene.Out?.PendingMondainDeparture is not null)
        {
            DrawMondainText(scene, palette);
        }
        else if (gen is { Screen: GenScreen.OutHandoff } && scene.Out is null && scene.GenText is { } loadingText)
        {
            foreach (var line in loadingText.Lines(gen))
            {
                Text(line, palette[line.Color]);
            }
        }
        else if (gen is not null && scene.GenText is { } genText)
        {
            if (scene.Out is { } outSession)
            {
                DrawOutText(scene, gen, outSession, palette);
            }
            else
            {
                DrawGenScreen(scene, gen, genText, palette);
            }
        }
        else
        {
            foreach (var line in scene.Session.Text)
            {
                Text(line, palette[line.Color]);
            }
        }
    }

    // 05b2: the GEN screens' own border ends at row 199, so it takes the 048a notches at the bottom too.
    private void DrawGenScreen(FrameScene scene, GenSession gen, GenText genText, ReadOnlySpan<int> palette)
    {
        const int bottom = 193;
        int border = palette[gen.Adapter == VideoAdapter.Cga ? 2 : 1];
        int edge = palette[^1];
        Buffer.FillRect(0, 0, 320, 7, border);
        Buffer.FillRect(0, 7, 7, bottom - 7, border);
        Buffer.FillRect(313, 7, 7, bottom - 7, border);
        Buffer.FillRect(0, bottom, 320, 7, border);
        Buffer.DrawRect(7, 7, 305, bottom - 8, edge);
        GenFrame.DrawNotches(Buffer, palette[0]);
        foreach (var line in genText.Lines(gen))
        {
            Text(line, palette[line.Color]);
        }

        foreach (var cap in genText.Caps(gen))
        {
            GenFrame.DrawCap(Buffer, cap, border, edge);
        }

        if (scene.GenEcho)
        {
            Text(genText.ConfirmEcho, palette[genText.ConfirmEcho.Color]);
        }
        else if (genText.CursorCell(gen) is { } cell && scene.GenCursorShape is >= 0 and < GenCursor.BlankShape)
        {
            DrawGenCursor(cell, GenCursor.Rows(scene.GenCursorShape), palette);
        }
    }

    // 41d5: the shape's set bits in the prompt colour on the 8 x 8 cell at the text cursor. DOS also paints the clear bits in
    // colour 0; the cell holds no text at a prompt, so only the set bits are drawn.
    private void DrawGenCursor(GenCursorCell cell, ReadOnlySpan<byte> rows, ReadOnlySpan<int> palette)
    {
        int ink = palette[cell.Color];
        for (int y = 0; y < PixelBuffer.CellSize; y++)
        {
            for (int x = 0; x < PixelBuffer.CellSize; x++)
            {
                if ((rows[y] >> x & 1) != 0)
                {
                    Buffer.SetPixel(cell.Column * PixelBuffer.CellSize + x, cell.Row * PixelBuffer.CellSize + y, ink);
                }
            }
        }
    }

    // 3ad7 in the adapter's frame (DS:2042) and bright (DS:2040) colours.
    private void PaintGenBorder(GenSession gen, ReadOnlySpan<int> palette) => GenBorder.Paint(
        Buffer.Pixels,
        palette[gen.Adapter == VideoAdapter.Cga ? 2 : 1],
        palette[^1],
        palette[0]);

    private void DrawOutText(FrameScene scene, GenSession gen, OutSession outSession, ReadOnlySpan<int> palette)
    {
        // OUT colour roles (b2ae): text DS:3a76, the warning DS:3a74 and the plain white DS:3a70.
        bool cga = gen.Adapter == VideoAdapter.Cga;
        int normal = palette[cga ? 3 : 0xb], warning = palette[cga ? 1 : 0xc];

        // add3 and ac0a keep four message rows; row 24 is the line being typed.
        var rows = outSession.MessageRows;
        for (int i = 0; i < rows.Count; i++)
        {
            Text(new(1, 21 + i, rows[i], 0), normal);
        }

        // bdfb: the DS:26c6.. labels at column 31 and the four-wide values at column 36; bc8f and bcfa draw
        // hit points and food below 100 in the warning colour.
        var values = outSession.StatusValues; // bc8f, bcfa, bd65 and bdb0 redraw at fixed points of an attack.
        for (int i = 0; i < values.Count; i++)
        {
            Text(new(31, 21 + i, outSession.StatusLabels[i], 0), normal);
            Text(new(36, 21 + i, $"{values[i],4}", 0), i < 2 && values[i] < 100 ? warning : normal);
        }

        if (outSession.DungeonLevelLabel is { } level && outSession.DungeonFacingLabel is { } facing
            && !outSession.HidesDungeonLabels)
        {
            Text(new(16, 0, level, 0), normal);
            Text(new(17, 19, facing, 0), normal);
        }

        if (outSession.InteractionCells.Count > 0)
        {
            // bfe6 and b9e2 clear the view and place text; colours follow DS:3a70, 3a74 and 3a76 (b2ae).
            ClearOutBox(outSession, palette[0], palette[cga ? 2 : 1]);
            foreach (var cell in outSession.InteractionCells)
            {
                int rgb = cell.Color switch
                {
                    OutTextColor.Readied => palette[cga ? 1 : 0xc],
                    OutTextColor.Normal => palette[cga ? 3 : 0xb],
                    _ => palette[^1]
                };
                if (cell.Text is "►" or "◄")
                {
                    // a3ea and a48c: the caps are pixels, not text.
                    DrawOutCap(gen, palette, new(cell.Column, cell.Row, cell.Text == "►"));
                }
                else
                {
                    Text(new(cell.Column, cell.Row, cell.Text, 0), rgb);
                }
            }
        }
        else if (outSession.IsInteracting && outSession.InteractionLines.Count > 0)
        {
            ClearOutBox(outSession, palette[0], palette[cga ? 2 : 1]);
            DrawOutInteraction(outSession.InteractionLines, normal);
        }

        DrawOutFurniture(scene, palette, outSession);
    }

    // Clears the box area for an OUT interaction. The view behind stays visible except for the full-view boxes.
    private void ClearOutBox(OutSession session, int background, int frame)
    {
        if (session.InteractionFramesBox)
        {
            // 21c2: a074(0x1f,0x17,0x11f,0x7f,0) clears x 31 to 287 and y 23 to 127, inclusive.
            Buffer.FillRect(31, 23, 257, 105, background);

            // 2168: a88b and a869 draw a 1-pixel frame at x 34 to 284 and y 26 to 124, in DS:3a72.
            Buffer.DrawRect(34, 26, 250, 98, frame);
        }
        else if (session.InteractionClearsWindow)
        {
            // 5e4f: a074(0x27,0x30,0x118,0x78,0) clears x 39 to 280 and y 48 to 120, inclusive.
            Buffer.FillRect(39, 48, 242, 73, background);
        }
        else
        {
            Buffer.FillRect(9, 9, OutSession.ViewWidth - 2, OutSession.ViewHeight - 2, background);
        }
    }

    private void DrawOutInteraction(IReadOnlyList<string> lines, int foreground)
    {
        const int rows = 14;
        for (int i = 0; i < lines.Count; i++)
        {
            Text(new(2 + 19 * (i / rows), 4 + i % rows, lines[i], 0), foreground);
        }
    }

    // The caps and the cursor are drawn over the finished frame, after the text.
    private void DrawOutFurniture(FrameScene scene, ReadOnlySpan<int> palette, OutSession session)
    {
        foreach (var cap in session.Caps)
        {
            DrawOutCap(scene.Gen, palette, cap);
        }

        if (session.CursorCell is var (column, row))
        {
            DrawOutCursor(scene, palette, session, column, row);
        }
    }

    // a3ea and a48c: character 0x10 or 0x11 in DS:3a72, two lines in DS:3a70 and the edge in DS:3a72.
    private void DrawOutCap(GenSession? gen, ReadOnlySpan<int> palette, OutCap cap)
    {
        bool cga = gen?.Adapter == VideoAdapter.Cga;
        int frame = palette[cga ? 2 : 1], bright = palette[^1];
        var roles = OutCaps.Pixels(cap.Right);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                if (roles[y * 8 + x] != OutCapRole.Background)
                {
                    Buffer.SetPixel(cap.Column * 8 + x, cap.Row * 8 + y, roles[y * 8 + x] == OutCapRole.Frame ? frame : bright);
                }
            }
        }
    }

    // c655: 8x8 pixels from the DS:3a24 shape of the current phase, set bits in DS:3a76 and the rest in colour 0.
    private void DrawOutCursor(FrameScene scene, ReadOnlySpan<int> palette, OutSession session, int column, int row)
    {
        bool cga = scene.Gen?.Adapter == VideoAdapter.Cga;
        int ink = palette[cga ? 3 : 0xb], paper = palette[0];
        var shape = session.CursorRows(scene.OutCursorPhase);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < OutCursorColumns; x++)
            {
                Buffer.SetPixel(column * 8 + x, row * 8 + y, (shape[y] >> x & 1) != 0 ? ink : paper);
            }
        }
    }

    private void Text(ScreenText line, int rgb) => Buffer.DrawText(_glyphs, line, rgb);
}
