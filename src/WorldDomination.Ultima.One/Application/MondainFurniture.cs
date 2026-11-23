using System.Diagnostics;
using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out.Sound;

namespace WorldDomination.Ultima.One.Application;

// MONDAIN screen furniture: the 3ad7 border, title bands (3bf6, 3c46, 41cf), cap glyphs (33f3, 3495), the cursor (4b3e) and the flash (4031).
internal sealed partial class LauncherWindow
{
    private const int CursorTicksPerPhase = 3, FlashLeadMilliseconds = 40;
    private long _mondainCursorClock, _mondainFlashUntil;
    private int _mondainCursorPhase;

    // The 4031 palette is shown from the command until its sound ends; 3ff9 then restores the normal palette.
    private bool MondainFlashing => _mondainFlashUntil != 0 && Stopwatch.GetTimestamp() < _mondainFlashUntil;

    private void StartMondainFlash(MondainSession encounter)
    {
        if (encounter.FlashSound is not { } id)
        {
            return;
        }

        double seconds = OutSounds.Pulses(id).Sum(pulse => pulse.Loops) * OutSounds.LoopSeconds
            + FlashLeadMilliseconds / 1000.0;
        _mondainFlashUntil = Stopwatch.GetTimestamp() + (long)(seconds * Stopwatch.Frequency);
    }

    // Ends the flash and advances the cursor blink; true when the frame must be redrawn.
    private bool AdvanceMondainFurniture()
    {
        bool redraw = false;
        if (_mondainFlashUntil != 0 && !MondainFlashing)
        {
            _mondainFlashUntil = 0;
            redraw = true;
        }

        int phase = (int)(BiosTicksSince(_mondainCursorClock) / CursorTicksPerPhase % MondainArena.CursorPhases);
        if (phase != _mondainCursorPhase)
        {
            _mondainCursorPhase = phase;
            redraw |= MondainCursorCell() is not null;
        }

        return redraw;
    }

    private ReadOnlySpan<int> MondainPalette(ReadOnlySpan<int> palette) =>
        MondainFlashing && _mondain is { } encounter ? encounter.FlashPalette(_mondainAdapter) : palette;

    // Where DOS waits for a key with the cursor shown (4aa5 with the text colour): after the prompt text.
    private (int Column, int Row)? MondainCursorCell()
    {
        if (_mondainLoadError is not null || _mondain is not { } encounter || _mondainAssets is null)
        {
            return null;
        }

        if (_mondainIntro is { IsComplete: false } intro)
        {
            return (1 + Math.Min(intro.Prompt.Length, 30), 24);
        }

        if (_mondainStats is { } stats)
        {
            return (1 + Math.Min(stats.Prompt.Length, 30), 24);
        }

        if (encounter.Ending is not null || encounter.Outcome is not null)
        {
            return null;
        }

        string? prompt = _mondainPrompt switch
        {
            Keys.A => encounter.AttackPrompt,
            Keys.C => encounter.CastPrompt,
            Keys.R => _mondainEquipment is null ? encounter.ReadyPromptFor(null) : null,
            _ => string.Empty
        };

        // 420b puts the cursor at column 15 while the item letter is read; the idle cursor follows the marker.
        return prompt is null ? (15, 24) : (1 + Math.Min(prompt.Length, 30), 24);
    }

    private void DrawMondainCursor(ReadOnlySpan<int> palette, MondainSession encounter)
    {
        if (MondainCursorCell() is not var (column, row))
        {
            return;
        }

        bool[] shape = encounter.CursorShape(_mondainCursorPhase);
        int ink = palette[MondainColours.Text(_mondainAdapter)];
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                _rgb[(row * 8 + y) * _frame.Width + column * 8 + x] = shape[y * 8 + x] ? ink : palette[0];
            }
        }
    }

    // 3c46 and 3bf6: the title bands cut into the border.
    private void DrawMondainBand(ReadOnlySpan<int> palette, bool top)
    {
        int frame = palette[MondainColours.Frame(_mondainAdapter)], line = palette[MondainColours.Bright(_mondainAdapter)];
        if (top)
        {
            MondainFrame.EraseTopBand(_rgb, frame, line);
        }
        else
        {
            MondainFrame.EraseBottomBand(_rgb, frame, line);
        }
    }

    // 3ad7: the border GEN left on screen, which neither OUT nor MONDAIN clears.
    private void DrawMondainBorder(ReadOnlySpan<int> palette) => GenBorder.Paint(
        _rgb,
        palette[MondainColours.Frame(_mondainAdapter)],
        palette[MondainColours.Bright(_mondainAdapter)],
        palette[0]);

    // 33f3 and 3495: the 8x8 cap cell at a text position.
    private void DrawMondainCap(ReadOnlySpan<int> palette, MondainCap cap)
    {
        var roles = MondainCaps.Pixels(cap.Right);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                _rgb[(cap.Row * 8 + y) * _frame.Width + cap.Column * 8 + x] = roles[y * 8 + x] switch
                {
                    MondainCapRole.Frame => palette[MondainColours.Frame(_mondainAdapter)],
                    MondainCapRole.Bright => palette[MondainColours.Bright(_mondainAdapter)],
                    _ => palette[0]
                };
            }
        }
    }

    // 418a: erase the titles, clear (8,8)-(311,151), draw " Ready " between the caps at columns 16 and 24.
    private void DrawMondainReadyFrame(ReadOnlySpan<int> palette)
    {
        DrawMondainBand(palette, top: true);
        DrawMondainBand(palette, top: false);
        for (int y = 8; y <= 0x97; y++)
        {
            _rgb.AsSpan(y * _frame.Width + 8, 0x137 - 8 + 1).Fill(palette[0]);
        }

        DrawMondainCap(palette, new(16, 0, true));
        DrawMondainCap(palette, new(24, 0, false));
    }

    // 478e: the bottom band is erased and the caps drawn; 4645 adds the " More " caps on the bottom band.
    private void DrawMondainStatsFrame(ReadOnlySpan<int> palette, MondainStatsPage page)
    {
        DrawMondainBand(palette, top: false);
        foreach (var cap in page.Caps)
        {
            DrawMondainCap(palette, cap);
        }
    }
}
