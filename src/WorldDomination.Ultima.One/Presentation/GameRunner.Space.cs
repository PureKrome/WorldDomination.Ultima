using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Presentation;

public sealed partial class GameRunner
{
    private const int SpaceRetracesPerSecond = 60;
    private long _spaceClock;
    private long? _spaceScanClock;
    private bool _spaceFrontStarted;
    private int _spacePollTicks = SpaceFlightSession.TimerTicksPerPoll;

    /// <summary>Gets the SPACE polls processed since the last restart of the poll count.</summary>
    public long SpacePolls { get; private set; }

    // 3a4e: one countdown step per 18 BIOS ticks (none after a key), then flight starts.
    private void AdvanceSpaceLiftOff()
    {
        long now = Clock.Timestamp;
        if (Scene.SpaceLiftOff is null)
        {
            Scene.SpaceLiftOff = new();
            _host.SetTitle("Ultima I - SPACE");
        }
        else if (Clock.BiosTicksSince(_spaceClock) < Scene.SpaceLiftOff.WaitTicks)
        {
            return;
        }

        Scene.SpaceLiftOff.Step(_input.ReadSpaceKey);
        _spaceClock = now;
        if (Scene.SpaceLiftOff.IsComplete)
        {
            // The key reader flushes the buffer when it returns a key (6b37).
            _input.ClearSpaceKeys();
        }

        _host.Redraw();
    }

    private void AdvanceSpace(OutSession overworld, OutSpaceDeparture departure)
    {
        if (Scene.SpaceLoadError is not null)
        {
            return;
        }

        if (Scene.Space is not { } space)
        {
            if (Scene.SpaceLiftOff is not { IsComplete: true })
            {
                AdvanceSpaceLiftOff();
                return;
            }

            StartSpace(overworld, departure);
            return;
        }

        if (space.ShowingScan)
        {
            AdvanceSpaceScan(overworld, space);
            return;
        }

        if (space.ShowingStats)
        {
            AdvanceSpaceStats(overworld, space);
            return;
        }

        if (space.IsFrontView)
        {
            AdvanceSpaceFront(overworld, space);
            return;
        }

        bool redraw = false;
        while (Clock.BiosTicksSince(_spaceClock) >= (SpacePolls + 1) * space.PollTicks)
        {
            SpacePolls++;
            redraw |= space.FinishPoll();
            if (space.ShowingScan)
            {
                _spaceScanClock = Clock.Timestamp;
                _host.Redraw();
                return;
            }

            if (space.ShowingStats)
            {
                _host.Redraw();
                return;
            }

            if (space.IsFrontView)
            {
                StartSpaceFrontPoll(space);
                _host.Redraw();
                return;
            }

            redraw |= space.BeginPoll(_input.ReadSpaceKey);
            if (space.PendingReturn is { } returned)
            {
                ResumeAfterSpace(overworld, returned);
                return;
            }

            if (space.PollTicks != _spacePollTicks)
            {
                // Docking waits (62af) poll every three BIOS ticks, not two: restart the tick count.
                _spacePollTicks = space.PollTicks;
                _spaceClock = Clock.Timestamp;
                SpacePolls = 0;
            }
        }

        if (redraw)
        {
            _host.Redraw();
        }
    }

    private void AdvanceSpaceScan(OutSession overworld, SpaceFlightSession space)
    {
        long now = Clock.Timestamp;
        long start = _spaceScanClock ?? now;
        bool blink = Clock.BiosTicksSince(start) >= SpaceFlightSession.ScanBlinkTicks;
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
            SpacePolls = 0;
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

        _host.Redraw();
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
            _spaceClock = Clock.Timestamp;
            SpacePolls = 0;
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

        _host.Redraw();
    }

    private void AdvanceSpaceFront(OutSession overworld, SpaceFlightSession space)
    {
        if (space.Warping)
        {
            // The hyperjump star passes have no retrace wait; the domain paces them in DOSBox CPU time and the host
            // only presents the frames (#140). _spaceClock holds the previous tick.
            long now = Clock.Timestamp;
            var elapsed = Clock.Elapsed(_spaceClock, now);
            _spaceClock = now;
            space.AdvanceWarp(elapsed, _input.ClearSpaceKeys);
            _host.Redraw();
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
            if (Clock.BiosTicksSince(_spaceClock) < pause)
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

            if (Clock.Elapsed(_spaceClock).Ticks * SpaceRetracesPerSecond
                < (long)space.FrontRetraces * TimeSpan.TicksPerSecond)
            {
                if (began)
                {
                    _host.Redraw();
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
        _spaceClock = Clock.Timestamp;
        if (space.ShowingScan)
        {
            _spaceScanClock = _spaceClock;
        }

        if (space.ShowingStats)
        {
            _host.Redraw();
            return;
        }

        if (!space.IsFrontView)
        {
            SpacePolls = 0;
            space.BeginPoll(_input.ReadSpaceKey);
        }

        _host.Redraw();
    }

    private void StartSpaceFrontPoll(SpaceFlightSession space)
    {
        space.BeginFrontPoll();
        // DOS starts waiting for retraces after it updates the stars/crosshair (3330).
        _spaceClock = Clock.Timestamp;
        _spaceFrontStarted = true;
    }

    private void StartSpace(OutSession overworld, OutSpaceDeparture departure)
    {
        var handoff = departure.Transfer.Handoff;
        try
        {
            Scene.Space = SpaceFlightSession.Start(
                departure,
                () => SpaceAssets.Load(handoff.Adapter, _readAsset),
                out var immediateReturn,
                liftOff: Scene.SpaceLiftOff);
            if (immediateReturn is not null)
            {
                ResumeAfterSpace(overworld, immediateReturn);
                return;
            }

            _host.SetTitle($"Ultima I - SPACE ({handoff.Adapter}, slot {handoff.Slot})");
            _spaceClock = Clock.Timestamp;
            SpacePolls = 0;
            Scene.Space?.BeginPoll(_input.ReadSpaceKey);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // Keep the pending transfer and do not retry per timer tick or silently resume OUT.
            Scene.SpaceLoadError = ex.Message;
            _host.SetTitle("Ultima I - SPACE asset load error");
            _input.ClearSpaceKeys();
        }

        _host.Redraw();
    }

    private void ResumeAfterSpace(OutSession overworld, OutTransfer returned)
    {
        if (Scene.Space?.FatalReadout is not null)
        {
            // 0f25: HP and food are on screen in the Shld and Fuel slots while OUT is launched (0ebd, no wait).
            _host.Present();
        }

        overworld.ResumeFromTransfer(returned);
        if (Scene.Space is { } space)
        {
            Speaker.Play(space.TakeSounds());
        }

        Scene.Space = null;
        Scene.SpaceLiftOff = null;
        _spacePollTicks = SpaceFlightSession.TimerTicksPerPoll;
        _spaceScanClock = null;
        _input.ClearSpaceKeys();
        RestartOutClock();
        if (!overworld.IsDead)
        {
            overworld.Notice("Landed."); // Host-only: DOS has no text for the return from SPACE.
        }

        _host.SetTitle($"Ultima I - Overworld ({returned.Handoff.Adapter}, slot {returned.Handoff.Slot})");
        _host.Redraw();
    }
}
