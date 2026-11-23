using System.Diagnostics;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Application;

internal sealed partial class LauncherWindow
{
    private const int SpaceKeyboardCapacity = 15, SpaceMessageRowsAbovePrompt = 3;
    private const int SpaceRetracesPerSecond = 60;
    private readonly Queue<byte> _spaceKeys = new(SpaceKeyboardCapacity);
    private readonly byte[] _spacePixels = new byte[SpaceFlightSession.PixelCount];
    private SpaceFlightSession? _space;
    private string? _spaceLoadError;
    private long _spaceClock, _spacePolls;
    private long? _spaceScanClock;
    private bool _spaceFrontStarted;
    private int _spacePollTicks = SpaceFlightSession.TimerTicksPerPoll;
    private SpaceLiftOff? _spaceLiftOff;
    private SpaceAssets? _spaceAssets;

    // 3a4e: one countdown step per 18 BIOS ticks (none after a key), then flight starts.
    private void AdvanceSpaceLiftOff(OutSpaceDeparture departure)
    {
        long now = Stopwatch.GetTimestamp();
        if (_spaceLiftOff is null)
        {
            // The countdown text is read from SPACE.EXE (U1-16), so the executable is opened before the first step.
            try
            {
                _spaceAssets = SpaceAssets.Load(departure.Transfer.Handoff.Adapter, _outAssets.ReadAsset);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                // Keep the pending transfer and do not retry per timer tick or silently resume OUT.
                _spaceLoadError = ex.Message;
                Text = "Ultima I - SPACE asset load error";
                _spaceKeys.Clear();
                DrawFrame();
                return;
            }

            _spaceLiftOff = new(_spaceAssets);
            Text = "Ultima I - SPACE";
        }
        else if (BiosTicksSince(_spaceClock) < _spaceLiftOff.WaitTicks)
        {
            return;
        }

        _spaceLiftOff.Step(ReadSpaceKey);
        _spaceClock = now;
        if (_spaceLiftOff.IsComplete)
        {
            // The key reader flushes the buffer when it returns a key (6b37).
            _spaceKeys.Clear();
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
                AdvanceSpaceLiftOff(departure);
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

            redraw |= _space.BeginPoll(ReadSpaceKey);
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
        if (!space.PollScan(ReadSpaceAckKey, blink))
        {
            return;
        }

        if (!space.ShowingScan)
        {
            _spaceKeys.Clear();
            _spaceScanClock = null;
            _spaceClock = now;
            _spacePolls = 0;
            if (!space.IsFrontView)
            {
                space.BeginPoll(ReadSpaceKey);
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
        if (!space.PollStats(ReadSpaceAckKey))
        {
            return;
        }

        if (!space.ShowingStats)
        {
            _spaceKeys.Clear();
            _spaceFrontStarted = false;
            _spaceClock = Stopwatch.GetTimestamp();
            _spacePolls = 0;
            if (!space.IsFrontView)
            {
                space.BeginPoll(ReadSpaceKey);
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
        int pause = space.FrontPauseTicks;
        if (space.AwaitingAceAcknowledgement)
        {
            // The DOS loop has no timer wait. Let the UI deliver keys after the second flush,
            // then run the bounded nonblocking probes on this dispatcher turn.
            while (space.AwaitingAceAcknowledgement)
            {
                space.PollAceAcknowledgement(ReadSpaceAckKey, _spaceKeys.Clear);
            }
        }
        else if (pause != 0)
        {
            if (BiosTicksSince(_spaceClock) < pause)
            {
                return;
            }

            space.FinishFrontPause(ReadSpaceKey, _spaceKeys.Clear);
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

            space.FinishFrontPoll(ReadSpaceKey, _spaceKeys.Clear);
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
            space.BeginPoll(ReadSpaceKey);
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
                () => _spaceAssets!,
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
            _space?.BeginPoll(ReadSpaceKey);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            // Keep the pending transfer and do not retry per timer tick or silently resume OUT.
            _spaceLoadError = ex.Message;
            Text = "Ultima I - SPACE asset load error";
            _spaceKeys.Clear();
        }

        DrawFrame();
    }

    private void ResumeAfterSpace(OutSession overworld, OutTransfer returned)
    {
        overworld.ResumeFromTransfer(returned);
        if (_space is not null)
        {
            _speaker.Play(_space.TakeSounds());
        }

        _space = null;
        _spaceLiftOff = null;
        _spaceAssets = null;
        _spacePollTicks = SpaceFlightSession.TimerTicksPerPoll;
        _spaceScanClock = null;
        _spaceKeys.Clear();
        _outClockStart = Stopwatch.GetTimestamp();
        _processedOutTicks = 0;
        _outCommand = overworld.IsDead ? string.Empty : "Landed.";
        Text = $"Ultima I - Overworld ({returned.Handoff.Adapter}, slot {returned.Handoff.Slot})";
        DrawFrame();
    }

    private void QueueSpaceKey(Keys keyData)
    {
        if (_spaceLoadError is not null || (keyData & (Keys.Alt | Keys.Control)) != 0
            || _spaceKeys.Count == SpaceKeyboardCapacity)
        {
            return;
        }

        var key = keyData & Keys.KeyCode;
        int dos = key switch
        {
            Keys.Left => 1,
            Keys.Right => 2,
            Keys.Up => 3,
            Keys.Down => 4,
            Keys.Space => ' ',
            Keys.Escape => 0x1b,
            Keys.Enter => 0x0d,
            Keys.Back => 0x08,
            >= Keys.F1 and <= Keys.F10 => (int)key - (int)Keys.F1 + 0xc9,
            >= Keys.A and <= Keys.Z => (int)key - (int)Keys.A + 'A',
            >= Keys.D0 and <= Keys.D9 when (keyData & Keys.Shift) == 0 => (int)key - (int)Keys.D0 + '0',
            >= Keys.NumPad0 and <= Keys.NumPad9 => (int)key - (int)Keys.NumPad0 + '0',
            _ => 0xff
        };
        if (key is not (Keys.ShiftKey or Keys.ControlKey or Keys.Menu))
        {
            _spaceKeys.Enqueue((byte)dos);
        }
    }

    private byte ReadSpaceKey() => _spaceKeys.TryDequeue(out byte key) ? key : (byte)0;

    private byte ReadSpaceAckKey()
    {
        byte key = ReadSpaceKey();
        return key == 0xff ? (byte)0 : key;
    }

    private void DrawSpacePixels(ReadOnlySpan<int> palette)
    {
        if (_space is null)
        {
            Array.Fill(_rgb, palette[0]);
            return;
        }

        _speaker.Play(_space.TakeSounds());
        _space.CopyPixels(_spacePixels);
        for (int i = 0; i < _spacePixels.Length; i++)
        {
            _rgb[i] = palette[_spacePixels[i]];
        }
    }

    // 5b4c: the four-row text log at the bottom of the screen, text rows 21-24.
    private void DrawSpaceLog(Graphics graphics, IReadOnlyList<string> lines, int foreground)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            DrawText(graphics, new(1, 21 + i, lines[i], 0), foreground);
        }
    }

    private void DrawSpaceText(Graphics graphics, ReadOnlySpan<int> palette)
    {
        int foreground = palette[^1];
        if (_space is { } space)
        {
            if (space.ShowingStats)
            {
                foreach (var cell in space.StatsCells)
                {
                    DrawText(graphics, new(cell.Column, cell.Row, cell.Text, 0), palette[space.ColorIndex(cell.Color)]);
                }

                var (column, row, prompt) = space.StatsPrompt;
                DrawText(graphics, new(column, row, prompt, 0), palette[space.ColorIndex(SpaceTextColor.Normal)]);
                DrawSpaceLog(graphics, space.MessageLines.Take(SpaceMessageRowsAbovePrompt).ToList(), foreground);
                return;
            }

            if (space.ShowingAce)
            {
                foreach (var (column, row, text) in space.AcePanelText)
                {
                    DrawText(graphics, new(column, row, text, 0), foreground);
                }

                DrawSpaceLog(graphics, space.MessageLines, foreground);
                return;
            }

            if (space.ShowingScan)
            {
                var (titleColumn, titleRow, title) = space.ScanTitle;
                DrawText(graphics, new(titleColumn, titleRow, title, 0), foreground);
                DrawText(graphics, new(1, 23, "Press a key to return.", 0), foreground);
                return;
            }

            string controls = space.IsFrontView ? "Arrows  1-8  F: fire  H: jump  I: scan"
                : "Arrows: steer  V: view  I: scan";
            DrawText(graphics, new(1, 18, controls, 0), foreground);
            if (space.IsFrontView)
            {
                DrawText(graphics, new(1, 19,
                    $"Speed {space.Speed}   XP {space.Experience}   Vessels {space.VesselsDestroyed}", 0), foreground);
            }

            var (x, y) = space.SectorPosition;
            DrawText(graphics, new(1, 20, $"Fuel {space.Fuel}  Shields {space.Shields}  ({x},{y})", 0), foreground);
            DrawSpaceLog(graphics, space.MessageLines, foreground);
        }
        else if (_spaceLiftOff is { } liftOff)
        {
            DrawSpaceLog(graphics, liftOff.Lines, foreground);
        }
        else if (_spaceLoadError is { } error)
        {
            DrawText(graphics, new(1, 1, "Could not load SPACE flight assets.", 0), foreground);
            DrawText(graphics, new(1, 3, Path.GetFileName(error), 0), foreground);
        }
    }
}
