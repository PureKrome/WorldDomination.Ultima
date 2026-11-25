using System.Diagnostics;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Application;

internal sealed partial class LauncherWindow
{
    private const int SpaceRetracesPerSecond = 60;
    private SpaceFlightSession? _space;
    private string? _spaceLoadError;
    private long _spaceClock, _spacePolls;
    private long? _spaceScanClock;
    private bool _spaceFrontStarted;
    private int _spacePollTicks = SpaceFlightSession.TimerTicksPerPoll;
    private SpaceLiftOff? _spaceLiftOff;

    // 3a4e: one countdown step per 18 BIOS ticks (none after a key), then flight starts.
    private void AdvanceSpaceLiftOff()
    {
        long now = Stopwatch.GetTimestamp();
        if (_spaceLiftOff is null)
        {
            _spaceLiftOff = new();
            Text = "Ultima I - SPACE";
        }
        else if (BiosTicksSince(_spaceClock) < _spaceLiftOff.WaitTicks)
        {
            return;
        }

        _spaceLiftOff.Step(_input.ReadSpaceKey);
        _spaceClock = now;
        if (_spaceLiftOff.IsComplete)
        {
            // The key reader flushes the buffer when it returns a key (6b37).
            _input.ClearSpaceKeys();
        }

        DrawFrame();
    }

    private void AdvanceSpace(OutSession overworld, OutSpaceDeparture departure)
    {
        if (_spaceLoadError is not null)
        {
            return;
        }

        if (_space is null)
        {
            if (_spaceLiftOff is not { IsComplete: true })
            {
                AdvanceSpaceLiftOff();
                return;
            }

            StartSpace(overworld, departure);
            return;
        }

        if (_space.ShowingScan)
        {
            AdvanceSpaceScan(overworld, _space);
            return;
        }

        if (_space.ShowingStats)
        {
            AdvanceSpaceStats(overworld, _space);
            return;
        }

        if (_space.IsFrontView)
        {
            AdvanceSpaceFront(overworld, _space);
            return;
        }

        bool redraw = false;
        while (BiosTicksSince(_spaceClock) >= (_spacePolls + 1) * _space.PollTicks)
        {
            _spacePolls++;
            redraw |= _space.FinishPoll();
            if (_space.ShowingScan)
            {
                _spaceScanClock = Stopwatch.GetTimestamp();
                DrawFrame();
                return;
            }

            if (_space.ShowingStats)
            {
                DrawFrame();
                return;
            }

            if (_space.IsFrontView)
            {
                StartSpaceFrontPoll(_space);
                DrawFrame();
                return;
            }

            redraw |= _space.BeginPoll(_input.ReadSpaceKey);
            if (_space.PendingReturn is { } returned)
            {
                ResumeAfterSpace(overworld, returned);
                return;
            }

            if (_space.PollTicks != _spacePollTicks)
            {
                // Docking waits (62af) poll every three BIOS ticks, not two: restart the tick count.
                _spacePollTicks = _space.PollTicks;
                _spaceClock = Stopwatch.GetTimestamp();
                _spacePolls = 0;
            }
        }

        if (redraw)
        {
            DrawFrame();
        }
    }

    private void AdvanceSpaceScan(OutSession overworld, SpaceFlightSession space)
    {
        long now = Stopwatch.GetTimestamp();
        long start = _spaceScanClock ?? now;
        bool blink = BiosTicksSince(start) >= SpaceFlightSession.ScanBlinkTicks;
        _spaceScanClock = blink ? now : start;
        if (!space.PollScan(_input.ReadSpaceAckKey, blink))
        {
            return;
        }

        if (!space.ShowingScan)
        {
            _input.ClearSpaceKeys();
            _spaceScanClock = null;
            _spaceClock = now;
            _spacePolls = 0;
            if (!space.IsFrontView)
            {
                space.BeginPoll(_input.ReadSpaceKey);
                if (space.PendingReturn is { } returned)
                {
                    ResumeAfterSpace(overworld, returned);
                    return;
                }
            }
        }

        DrawFrame();
    }

    // 662f: the Ztats screen waits for Space or Enter and nothing else runs meanwhile.
    private void AdvanceSpaceStats(OutSession overworld, SpaceFlightSession space)
    {
        if (!space.PollStats(_input.ReadSpaceAckKey))
        {
            return;
        }

        if (!space.ShowingStats)
        {
            _input.ClearSpaceKeys();
            _spaceFrontStarted = false;
            _spaceClock = Stopwatch.GetTimestamp();
            _spacePolls = 0;
            if (!space.IsFrontView)
            {
                space.BeginPoll(_input.ReadSpaceKey);
                if (space.PendingReturn is { } returned)
                {
                    ResumeAfterSpace(overworld, returned);
                    return;
                }
            }
        }

        DrawFrame();
    }

    private void AdvanceSpaceFront(OutSession overworld, SpaceFlightSession space)
    {
        if (space.Warping)
        {
            // The hyperjump star passes have no retrace wait; the domain paces them in DOSBox CPU time and the host
            // only presents the frames (#140). _spaceClock holds the previous tick.
            long now = Stopwatch.GetTimestamp();
            var elapsed = Stopwatch.GetElapsedTime(_spaceClock, now);
            _spaceClock = now;
            space.AdvanceWarp(elapsed, _input.ClearSpaceKeys);
            DrawFrame();
            return;
        }

        int pause = space.FrontPauseTicks;
        if (space.AwaitingAceAcknowledgement)
        {
            // The DOS loop has no timer wait. Let the UI deliver keys after the second flush,
            // then run the bounded nonblocking probes on this dispatcher turn.
            while (space.AwaitingAceAcknowledgement)
            {
                space.PollAceAcknowledgement(_input.ReadSpaceAckKey, _input.ClearSpaceKeys);
            }
        }
        else if (pause != 0)
        {
            if (BiosTicksSince(_spaceClock) < pause)
            {
                return;
            }

            space.FinishFrontPause(_input.ReadSpaceKey, _input.ClearSpaceKeys);
        }
        else
        {
            bool began = !_spaceFrontStarted;
            if (began)
            {
                StartSpaceFrontPoll(space);
            }

            if (Stopwatch.GetElapsedTime(_spaceClock).Ticks * SpaceRetracesPerSecond
                < (long)space.FrontRetraces * TimeSpan.TicksPerSecond)
            {
                if (began)
                {
                    DrawFrame();
                }

                return;
            }

            space.FinishFrontPoll(_input.ReadSpaceKey, _input.ClearSpaceKeys);
        }

        if (space.PendingReturn is { } returned)
        {
            ResumeAfterSpace(overworld, returned);
            return;
        }

        _spaceFrontStarted = false;
        _spaceClock = Stopwatch.GetTimestamp();
        if (space.ShowingScan)
        {
            _spaceScanClock = _spaceClock;
        }

        if (space.ShowingStats)
        {
            DrawFrame();
            return;
        }

        if (!space.IsFrontView)
        {
            _spacePolls = 0;
            space.BeginPoll(_input.ReadSpaceKey);
        }

        DrawFrame();
    }

    private void StartSpaceFrontPoll(SpaceFlightSession space)
    {
        space.BeginFrontPoll();
        // DOS starts waiting for retraces after it updates the stars/crosshair (3330).
        _spaceClock = Stopwatch.GetTimestamp();
        _spaceFrontStarted = true;
    }

    private void StartSpace(OutSession overworld, OutSpaceDeparture departure)
    {
        var handoff = departure.Transfer.Handoff;
        try
        {
            _space = SpaceFlightSession.Start(
                departure,
                () => SpaceAssets.Load(handoff.Adapter, _outAssets.ReadAsset),
                out var immediateReturn,
                liftOff: _spaceLiftOff);
            if (immediateReturn is not null)
            {
                ResumeAfterSpace(overworld, immediateReturn);
                return;
            }

            Text = $"Ultima I - SPACE ({handoff.Adapter}, slot {handoff.Slot})";
            _spaceClock = Stopwatch.GetTimestamp();
            _spacePolls = 0;
            _space?.BeginPoll(_input.ReadSpaceKey);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // Keep the pending transfer and do not retry per timer tick or silently resume OUT.
            _spaceLoadError = ex.Message;
            Text = "Ultima I - SPACE asset load error";
            _input.ClearSpaceKeys();
        }

        DrawFrame();
    }

    private void ResumeAfterSpace(OutSession overworld, OutTransfer returned)
    {
        if (_space?.FatalReadout is not null)
        {
            // 0f25: HP and food are on screen in the Shld and Fuel slots while OUT is launched (0ebd, no wait).
            DrawFrame();
            Update();
        }

        overworld.ResumeFromTransfer(returned);
        if (_space is not null)
        {
            _speaker.Play(_space.TakeSounds());
        }

        _space = null;
        _spaceLiftOff = null;
        _spacePollTicks = SpaceFlightSession.TimerTicksPerPoll;
        _spaceScanClock = null;
        _input.ClearSpaceKeys();
        _outClockStart = Stopwatch.GetTimestamp();
        _processedOutTicks = 0;
        if (!overworld.IsDead)
        {
            overworld.Notice("Landed."); // Host-only: DOS has no text for the return from SPACE.
        }

        Text = $"Ultima I - Overworld ({returned.Handoff.Adapter}, slot {returned.Handoff.Slot})";
        DrawFrame();
    }
}
