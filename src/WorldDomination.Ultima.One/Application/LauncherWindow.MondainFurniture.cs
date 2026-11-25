using System.Diagnostics;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out.Sound;

namespace WorldDomination.Ultima.One.Application;

// MONDAIN screen furniture timing: the cursor blink (4b3e) and the flash (4031). The pixels are drawn by FrameComposer.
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
            SyncScene();
            redraw |= _scene.MondainCursorCell() is not null;
        }

        return redraw;
    }
}
