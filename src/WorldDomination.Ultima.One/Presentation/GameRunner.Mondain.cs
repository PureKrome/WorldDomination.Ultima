using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Out.Sound;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class GameRunner
{
    private const int MondainPollTicks = 3, DirectionPollTicks = 3, LossTicks = 50;
    private const int CursorTicksPerPhase = 3, FlashLeadMilliseconds = 40;
    private const int MondainRetracesPerSecond = 60;
    private const long UnitsPerRetrace = 1_193_182, UnitsPerBiosTick = 65_536L * MondainRetracesPerSecond;
    private long _mondainClock, _mondainCursorClock, _mondainFlashUntil, _mondainPolledUnits;
    private long? _mondainLossClock, _mondainEndingClock;

    /// <summary>Gets the MONDAIN polls processed since the last restart of the poll count.</summary>
    public long MondainPolls { get; private set; }

    /// <summary>Gets whether the 4031 flash palette is on screen: from the command until its sound ends.</summary>
    public bool MondainFlashing => _mondainFlashUntil != 0 && Clock.Timestamp < _mondainFlashUntil;

    /// <summary>Restarts the MONDAIN poll count, after a command, a prompt or a screen that DOS answered.</summary>
    public void ResetMondainPollClock()
    {
        _mondainClock = Clock.Timestamp;
        _mondainPolledUnits = 0;
        MondainPolls = 0;
    }

    /// <summary>Starts the 4031 flash for the command's sound, if it has one.</summary>
    /// <param name="encounter">The MONDAIN session.</param>
    public void StartMondainFlash(MondainSession encounter)
    {
        ArgumentNullException.ThrowIfNull(encounter);
        if (encounter.FlashSound is not { } id)
        {
            return;
        }

        double seconds = OutSounds.Pulses(id).Sum(pulse => pulse.Loops) * OutSounds.LoopSeconds
            + FlashLeadMilliseconds / 1000.0;
        _mondainFlashUntil = Clock.Timestamp + (long)(seconds * Clock.Frequency);
    }

    /// <summary>Restarts the MONDAIN ending clock, after a key moved the ending on.</summary>
    public void RestartMondainEndingClock() => _mondainEndingClock = Clock.Timestamp;

    /// <summary>Gets the BIOS ticks since the MONDAIN ending started, or null before it has.</summary>
    public long? MondainEndingTicks => _mondainEndingClock is { } started ? Clock.BiosTicksSince(started) : null;

    private void AdvanceMondain(OutSession overworld, OutTransfer departure)
    {
        if (Scene.MondainLoadError is not null)
        {
            return;
        }

        if (Scene.Mondain is not { } mondain)
        {
            StartMondain(departure);
            _host.Redraw();
            return;
        }

        if (AdvanceMondainFurniture())
        {
            _host.Redraw();
        }

        if (Scene.MondainIntro is { IsComplete: false } || _input.MondainStats is not null)
        {
            return;
        }

        if (mondain.Outcome is MondainOutcome.Defeat loss)
        {
            _mondainLossClock ??= Clock.Timestamp;
            if (Clock.BiosTicksSince(_mondainLossClock.Value) >= LossTicks)
            {
                ResumeAfterMondain(overworld, loss);
            }
        }
        else if (mondain.Ending is { } ending)
        {
            AdvanceMondainEnding(ending);
        }
        else if (mondain.Outcome is null)
        {
            PollMondain(mondain);
        }
    }

    // 1ea8 holds the prelude until a key, then 1f31 shows the image for 75 ticks before the restart line.
    private void AdvanceMondainEnding(MondainEnding ending)
    {
        _mondainEndingClock ??= Clock.Timestamp;
        var before = ending.Phase;
        // After the 10 ticks DOS polls the keyboard in a busy loop for the modelled 9,998 polls (about 1.04 s).
        if (ending.Expire(Clock.BiosTicksSince(_mondainEndingClock.Value)))
        {
            _mondainEndingClock = Clock.Timestamp;
        }

        ending.Advance(Clock.BiosTicksSince(_mondainEndingClock.Value));
        if (ending.Phase != before)
        {
            _host.Redraw();
        }
    }

    private void StartMondain(OutTransfer departure)
    {
        _host.SetTitle($"Ultima I - MONDAIN ({departure.Handoff.Adapter}, slot {departure.Handoff.Slot})");
        try
        {
            var assets = MondainAssets.Load(departure.Handoff.Adapter, _readAsset);
            Scene.Mondain = MondainSession.StartAt(
                departure,
                assets.Arena,
                Clock.Time.GetLocalNow());
            Scene.MondainAssets = assets;
            Scene.Mondain.InheritMessageArea(Scene.Out?.MessageRows ?? [], Scene.Out?.Caps ?? []);
            Scene.MondainAdapter = departure.Handoff.Adapter;
            Scene.MondainIntro = new MondainIntro(departure.Handoff.Adapter);
            _mondainCursorClock = Clock.Timestamp;
            _mondainFlashUntil = 0;
            ResetMondainPollClock();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // The entry transfer remains pending. Do not roll back, resume, or retry every timer tick.
            Scene.MondainLoadError = ex.Message;
            _host.SetTitle("Ultima I - MONDAIN asset load error");
        }
    }

    private void ResumeAfterMondain(OutSession overworld, MondainOutcome.Defeat loss)
    {
        overworld.ResumeFromTransfer(loss.Outlook);
        Scene.Mondain = null;
        Scene.MondainAssets = null;
        _mondainLossClock = null;
        Scene.MondainIntro = null;
        _mondainEndingClock = null;
        _input.ResetMondain();
        RestartOutClock();
        _host.SetTitle($"Ultima I - Overworld ({loss.Outlook.Handoff.Adapter}, slot {loss.Outlook.Handoff.Slot})");
        _host.Redraw();
    }

    private void PollMondain(MondainSession encounter)
    {
        var prompt = _input.MondainPrompt;
        bool aiming = prompt is HostKey.A or HostKey.C;
        if (prompt == HostKey.R && _input.MondainEquipment is null)
        {
            PollMondainReadyClass(encounter);
            return;
        }

        if (prompt != HostKey.None && !aiming)
        {
            return;
        }

        long before = MondainPolls;
        while (MondainPollDue(aiming ? new MondainPollWait(DirectionPollTicks, 0) : encounter.PollWait))
        {
            if (aiming)
            {
                encounter.PollDirectionPrompt();
            }
            else if (encounter.PollWithoutKey())
            {
                _input.FinishMondainCommand(MondainAction.Passed);
                return;
            }
        }

        if (MondainPolls != before && _input.MondainEquipment is null)
        {
            _host.Redraw();
        }
    }

    // Time is counted in 1/(1,193,182 x 60) s: a retrace (60 Hz nominal, as SPACE's FrontRetraces) is 1,193,182 units and
    // a BIOS tick (the PIT divided by 65,536) is 65,536 x 60, so both waits stay exact. A poll returns once its wait
    // (1b46: BIOS ticks, then retraces) has run since the previous poll returned; the wait is chosen as it starts.
    private bool MondainPollDue(MondainPollWait wait)
    {
        long units = wait.BiosTicks * UnitsPerBiosTick + wait.Retraces * UnitsPerRetrace;
        long elapsed = (long)((Int128)Clock.Elapsed(_mondainClock).Ticks * MondainRetracesPerSecond * UnitsPerRetrace
            / TimeSpan.TicksPerSecond);
        if (elapsed < _mondainPolledUnits + units)
        {
            return false;
        }

        _mondainPolledUnits += units;
        MondainPolls++;
        return true;
    }

    // 4161 polls 4127 up to 1,500 times, three ticks per empty poll, and returns 0; 43c8 then prints "nothing".
    private void PollMondainReadyClass(MondainSession encounter)
    {
        while (MondainPollDue(new MondainPollWait(MondainPollTicks, 0)))
        {
            if (encounter.PollReadyClass())
            {
                _input.FinishMondainCommand(encounter.CancelReady());
                return;
            }
        }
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

        int phase = (int)(Clock.BiosTicksSince(_mondainCursorClock) / CursorTicksPerPhase % MondainArena.CursorPhases);
        if (phase != Scene.MondainCursorPhase)
        {
            Scene.MondainCursorPhase = phase;
            SyncInputState();
            redraw |= Scene.MondainCursorCell() is not null;
        }

        return redraw;
    }
}
