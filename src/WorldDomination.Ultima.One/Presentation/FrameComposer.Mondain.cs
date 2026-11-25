using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;

namespace WorldDomination.Ultima.One.Presentation;

// MONDAIN: the arena and its furniture: the 3ad7 border, title bands (3bf6, 3c46, 41cf), cap glyphs (33f3, 3495), the
// cursor (4b3e), the dialogs and the text over them.
public sealed partial class FrameComposer
{
    private static ReadOnlySpan<int> MondainPalette(FrameScene scene, ReadOnlySpan<int> palette) =>
        scene.MondainFlashing && scene.Mondain is { } encounter ? encounter.FlashPalette(scene.MondainAdapter) : palette;

    private void DrawMondainCursor(FrameScene scene, ReadOnlySpan<int> palette, MondainSession encounter)
    {
        if (scene.MondainCursorCell() is not var (column, row))
        {
            return;
        }

        bool[] shape = encounter.CursorShape(scene.MondainCursorPhase);
        int ink = palette[MondainColours.Text(scene.MondainAdapter)];
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                Buffer.SetPixel(column * 8 + x, row * 8 + y, shape[y * 8 + x] ? ink : palette[0]);
            }
        }
    }

    // 3c46 and 3bf6: the title bands cut into the border.
    private void DrawMondainBand(VideoAdapter adapter, ReadOnlySpan<int> palette, bool top)
    {
        int frame = palette[MondainColours.Frame(adapter)], line = palette[MondainColours.Bright(adapter)];
        if (top)
        {
            MondainFrame.EraseTopBand(Buffer.Pixels, frame, line);
        }
        else
        {
            MondainFrame.EraseBottomBand(Buffer.Pixels, frame, line);
        }
    }

    // 3ad7: the border GEN left on screen, which neither OUT nor MONDAIN clears.
    private void DrawMondainBorder(VideoAdapter adapter, ReadOnlySpan<int> palette) => GenBorder.Paint(
        Buffer.Pixels,
        palette[MondainColours.Frame(adapter)],
        palette[MondainColours.Bright(adapter)],
        palette[0]);

    // 33f3 and 3495: the 8x8 cap cell at a text position.
    private void DrawMondainCap(VideoAdapter adapter, ReadOnlySpan<int> palette, MondainCap cap)
    {
        var roles = MondainCaps.Pixels(cap.Right);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                Buffer.SetPixel(cap.Column * 8 + x, cap.Row * 8 + y, roles[y * 8 + x] switch
                {
                    MondainCapRole.Frame => palette[MondainColours.Frame(adapter)],
                    MondainCapRole.Bright => palette[MondainColours.Bright(adapter)],
                    _ => palette[0]
                });
            }
        }
    }

    // 418a: erase the titles, clear (8,8)-(311,151), draw " Ready " between the caps at columns 16 and 24.
    private void DrawMondainReadyFrame(VideoAdapter adapter, ReadOnlySpan<int> palette)
    {
        DrawMondainBand(adapter, palette, top: true);
        DrawMondainBand(adapter, palette, top: false);
        Buffer.FillRect(8, 8, 0x137 - 8 + 1, 0x97 - 8 + 1, palette[0]);
        DrawMondainCap(adapter, palette, new(16, 0, true));
        DrawMondainCap(adapter, palette, new(24, 0, false));
    }

    // 478e: the bottom band is erased and the caps drawn; 4645 adds the " More " caps on the bottom band.
    private void DrawMondainStatsFrame(VideoAdapter adapter, ReadOnlySpan<int> palette, MondainStatsPage page)
    {
        DrawMondainBand(adapter, palette, top: false);
        foreach (var cap in page.Caps)
        {
            DrawMondainCap(adapter, palette, cap);
        }
    }

    private void DrawMondainPixels(FrameScene scene, ReadOnlySpan<int> palette)
    {
        palette = MondainPalette(scene, palette);
        var adapter = scene.MondainAdapter;
        Buffer.Clear(palette[0]);
        if (scene.Mondain is not { } encounter || scene.MondainAssets is not { } assets)
        {
            return;
        }

        // 1f31 clears the whole 320x200 screen (fill_rect at 1f46) before the 168-row image, so the border goes too.
        if (encounter.Ending is null or { Phase: MondainEndingPhase.Prelude })
        {
            DrawMondainBorder(adapter, palette);
        }

        if (scene.MondainStats is { } stats)
        {
            // 478e clears the arena area (8,8)-(311,151); the inventory is text over the title caps and band.
            DrawMondainStatsFrame(adapter, palette, stats.Pages[scene.MondainStatsPage]);
            DrawMondainPromptMarks(adapter, palette, encounter);
            DrawMondainCursor(scene, palette, encounter);
            return;
        }

        if (scene.MondainIntro is { IsComplete: false } intro)
        {
            // 1de6 runs before the first arena draw (13a3); the status panel is already on screen, and the OUT view
            // around the cleared box stays (MondainFrame.PaintOutView).
            if (scene.Out is { } overworld)
            {
                overworld.DrawView(_outPixels);
                MondainFrame.PaintOutView(Buffer.Pixels, _outPixels, palette);
            }

            DrawMondainDialogFrame(intro.Page!, adapter, palette);
            DrawMondainPromptMarks(adapter, palette, encounter, includeLast: false);
            DrawMondainCursor(scene, palette, encounter);
        }
        else if (encounter.Ending is { Phase: not MondainEndingPhase.Prelude })
        {
            var image = assets.Ending;
            var rgb = Buffer.Pixels;
            for (int i = 0; i < image.Length; i++)
            {
                rgb[i] = palette[image[i] == 0 ? 0 : palette.Length - 1];
            }
        }
        else
        {
            DrawMondainArena(encounter, assets.Tiles, palette);
            if (encounter.Ending is { } prelude)
            {
                // 1ea8 plots one pixel at (50, 7) in the bright colour before the box.
                Buffer.SetPixel(MondainEnding.PixelX, MondainEnding.PixelY, palette[MondainColours.Bright(adapter)]);
                DrawMondainDialogFrame(prelude.Dialog, adapter, palette);
            }
            else if (encounter.Outcome is MondainOutcome.Defeat)
            {
                DrawMondainDialogFrame(encounter.DefeatDialog, adapter, palette);
            }

            if (scene.MondainEquipment is not null)
            {
                DrawMondainReadyFrame(adapter, palette);
            }

            DrawMondainPromptMarks(adapter, palette, encounter);
            DrawMondainCursor(scene, palette, encounter);
        }
    }

    // 33f3 at the start of each main-loop pass: the ► marker at column 0 of the message rows that carry one.
    private void DrawMondainPromptMarks(VideoAdapter adapter, ReadOnlySpan<int> palette, MondainSession encounter, bool includeLast = true)
    {
        for (int row = 0; row < encounter.LogMarks.Count - (includeLast ? 0 : 1); row++)
        {
            if (encounter.LogMarks[row])
            {
                DrawMondainCap(adapter, palette, new(0, 21 + row, true));
            }
        }
    }

    // 047d and 0518 clear the box in colour 0; 0423 and 04be draw the outline in the frame colour.
    private void DrawMondainDialogFrame(MondainDialog dialog, VideoAdapter adapter, ReadOnlySpan<int> palette)
    {
        var (left, top, right, bottom) = dialog.Clear;
        Buffer.FillRect(left, top, right - left + 1, bottom - top + 1, palette[0]);
        int frame = palette[MondainColours.Frame(adapter)];
        (left, top, right, bottom) = dialog.Frame;
        for (int x = left; x <= right; x++)
        {
            Buffer.SetPixel(x, top, frame);
            Buffer.SetPixel(x, bottom, frame);
        }

        for (int y = top; y <= bottom; y++)
        {
            Buffer.SetPixel(left, y, frame);
            Buffer.SetPixel(right, y, frame);
        }
    }

    private void DrawMondainArena(MondainSession encounter, MondainTiles tiles, ReadOnlySpan<int> palette)
    {
        const int border = 8, size = MondainTiles.TileSize;
        var rgb = Buffer.Pixels;
        for (int y = 0; y < MondainArena.Height; y++)
        {
            for (int x = 0; x < MondainArena.Width; x++)
            {
                int tile = encounter.DisplayTileAt(new MondainPosition(x, y));
                for (int row = 0; row < size; row++)
                {
                    int start = (y * size + row + border) * PixelBuffer.Width + x * size + border;
                    for (int column = 0; column < size; column++)
                    {
                        rgb[start + column] = palette[tiles.Pixel(tile, column, row)];
                    }
                }
            }
        }
    }

    private void DrawMondainText(FrameScene scene, ReadOnlySpan<int> palette)
    {
        palette = MondainPalette(scene, palette);
        var adapter = scene.MondainAdapter;
        int ink = palette[MondainColours.Text(adapter)];
        if (scene.MondainLoadError is { } error)
        {
            Text(new(1, 1, "Cannot load the finale.", 0), ink);
            string problem = error.ReplaceLineEndings(" ");
            for (int start = 0, row = 3; start < problem.Length && row < 24; start += 38, row++)
            {
                Text(new(1, row, problem.Substring(start, Math.Min(38, problem.Length - start)), 0), ink);
            }
        }
        else if (scene.Mondain is { Ending: { Phase: MondainEndingPhase.Restart } ending })
        {
            // 1f31 clears the whole screen, so only the restart line remains over the image.
            Text(new(4, 24, ending.RestartText, 0), ink);
        }
        else if (scene.Mondain is { Ending: { Phase: MondainEndingPhase.Image } })
        {
            return;
        }
        else if (scene.Mondain is { } encounter)
        {
            if (scene.MondainStats is { } stats)
            {
                DrawMondainRuns(adapter, palette, stats.Pages[scene.MondainStatsPage].Runs);
                Text(new(1, 24, stats.Prompt, 0), ink);
            }
            else if (scene.MondainIntro is { IsComplete: false } intro)
            {
                DrawMondainRuns(adapter, palette, intro.Page!.Runs);
                Text(new(1, 24, intro.Prompt, 0), ink);
            }
            else if (encounter.Ending is { } prelude)
            {
                DrawMondainRuns(adapter, palette, prelude.Dialog.Runs);
            }
            else if (encounter.Outcome is MondainOutcome.Defeat)
            {
                DrawMondainRuns(adapter, palette, encounter.DefeatDialog.Runs);
            }

            // 45a3 draws the status labels before the intro, so they show under the first screens.
            DrawMondainStatus(scene, encounter, palette);
        }
    }

    private void DrawMondainRuns(VideoAdapter adapter, ReadOnlySpan<int> palette, IReadOnlyList<MondainTextRun> runs)
    {
        foreach (var run in runs)
        {
            int index = run.Colour ?? run.Ink switch
            {
                MondainInk.Bright => MondainColours.Bright(adapter),
                MondainInk.Highlight => MondainColours.Highlight(adapter),
                _ => MondainColours.Text(adapter)
            };
            Text(new(run.Column, run.Row, run.Text, 0), palette[index]);
        }
    }

    private void DrawMondainStatus(FrameScene scene, MondainSession encounter, ReadOnlySpan<int> palette)
    {
        var adapter = scene.MondainAdapter;
        int ink = palette[MondainColours.Text(adapter)];

        // 4437 and 44a2 switch to the low-value colour below 100.
        int low = palette[MondainColours.Highlight(adapter)];

        // 3c7c leaves the newest line on row 23 and the cursor on row 24, where an open prompt is printed.
        string? prompt = scene.MondainPrompt switch
        {
            MondainPromptKind.Attack => encounter.AttackPrompt,
            MondainPromptKind.Cast => encounter.CastPrompt,
            MondainPromptKind.Ready => encounter.ReadyPromptFor(scene.MondainEquipment),
            _ => null
        };
        for (int row = 0; row < encounter.Log.Count; row++)
        {
            string text = row == encounter.Log.Count - 1 && prompt is not null ? prompt : encounter.Log[row];
            Text(new(1, 21 + row, text[..Math.Min(text.Length, 30)], 0), ink);
        }

        // 45a3 prints the ported labels (MondainText) at column 31, then 390f the values at column 36, width 4.
        Text(new(31, 21, encounter.HitsLabel, 0), ink);
        Text(new(36, 21, $"{encounter.Health,4}", 0), encounter.Health < 100 ? low : ink);
        Text(new(31, 22, encounter.FoodLabel, 0), ink);
        Text(new(36, 22, $"{encounter.Food,4}", 0), encounter.Food < 100 ? low : ink);
        Text(new(31, 23, encounter.ExperienceLabel, 0), ink);
        Text(new(36, 23, $"{encounter.Experience,4}", 0), ink);
        Text(new(31, 24, encounter.CoinLabel, 0), ink);
        Text(new(36, 24, $"{encounter.Coins,4}", 0), ink);
        if (scene.MondainEquipment is { } kind)
        {
            // 418a draws " Ready " between the caps; the area itself is cleared with the pixels.
            Text(new(17, 0, encounter.ReadyTitle, 0), ink);

            // 420b centres the owned rows around row 10 at column 15.
            var lines = Enumerable.Range(0, 16).Select(index => encounter.ReadyLine(kind, index)).OfType<string>().ToList();
            for (int shown = 0; shown < lines.Count; shown++)
            {
                Text(new(15, 10 - lines.Count / 2 + shown, lines[shown], 0), ink);
            }
        }
    }
}
