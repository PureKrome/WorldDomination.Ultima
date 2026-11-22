using System.Diagnostics;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Application;

internal sealed partial class LauncherWindow
{
    private const int SpaceKeyboardCapacity = 15;
    private const int SpaceRetracesPerSecond = 60;
    private readonly Queue<byte> _spaceKeys = new(SpaceKeyboardCapacity);
    private readonly byte[] _spacePixels = new byte[SpaceFlightSession.PixelCount];
    private SpaceFlightSession? _space;
    private string? _spaceLoadError;
    private long _spaceClock, _spacePolls;
    private bool _spaceFrontStarted;

    private void AdvanceSpace(OutSession overworld, OutSpaceDeparture departure)
    {
        if (_spaceLoadError is not null)
        {
            return;
        }

        if (_space is null)
        {
            StartSpace(overworld, departure);
            return;
        }

        if (_space.IsFrontView)
        {
            AdvanceSpaceFront(overworld, _space);
            return;
        }

        long polls = BiosTicksSince(_spaceClock) / SpaceFlightSession.TimerTicksPerPoll;
        bool redraw = false;
        while (_spacePolls < polls)
        {
            _spacePolls++;
            redraw |= _space.FinishPoll();
            if (_space.IsFrontView)
            {
                _spaceClock = Stopwatch.GetTimestamp();
                _spaceFrontStarted = true;
                _space.BeginFrontPoll();
                DrawFrame();
                return;
            }

            redraw |= _space.BeginPoll(ReadSpaceKey);
            if (_space.PendingReturn is { } returned)
            {
                ResumeAfterSpace(overworld, returned);
                return;
            }
        }

        if (redraw)
        {
            DrawFrame();
        }
    }

    private void AdvanceSpaceFront(OutSession overworld, SpaceFlightSession space)
    {
        int pause = space.FrontPauseTicks;
        if (pause != 0)
        {
            if (BiosTicksSince(_spaceClock) < pause)
            {
                return;
            }

            space.FinishFrontPause(ReadSpaceKey);
        }
        else
        {
            bool began = !_spaceFrontStarted;
            if (began)
            {
                _spaceFrontStarted = true;
                space.BeginFrontPoll();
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

            space.FinishFrontPoll(ReadSpaceKey);
        }

        if (space.PendingReturn is { } returned)
        {
            ResumeAfterSpace(overworld, returned);
            return;
        }

        _spaceFrontStarted = false;
        _spaceClock = Stopwatch.GetTimestamp();
        if (!space.IsFrontView)
        {
            _spacePolls = 0;
            space.BeginPoll(ReadSpaceKey);
        }

        DrawFrame();
    }

    private void StartSpace(OutSession overworld, OutSpaceDeparture departure)
    {
        var handoff = departure.Transfer.Handoff;
        try
        {
            _space = SpaceFlightSession.Start(
                departure,
                () => SpaceAssets.Load(handoff.Adapter, _outAssets.ReadFile),
                out var immediateReturn);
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
        _space = null;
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

    private void DrawSpacePixels(ReadOnlySpan<int> palette)
    {
        if (_space is null)
        {
            Array.Fill(_rgb, palette[0]);
            return;
        }

        _space.CopyPixels(_spacePixels);
        for (int i = 0; i < _spacePixels.Length; i++)
        {
            _rgb[i] = palette[_spacePixels[i]];
        }
    }

    private void DrawSpaceText(Graphics graphics, int foreground)
    {
        if (_space is { } space)
        {
            if (space.ShowingAce)
            {
                DrawText(graphics, new(13, 8, "Rank achieved:", 0), foreground);
                DrawText(graphics, new(15, 10, space.Message, 0), foreground);
                return;
            }

            string controls = space.IsFrontView ? "Arrows: aim  1-8: speed  F: fire  V: map"
                : "Arrows: steer  V: front view";
            DrawText(graphics, new(1, 19, controls, 0), foreground);
            if (space.IsFrontView)
            {
                DrawText(graphics, new(1, 20,
                    $"Speed {space.Speed}   XP {space.Experience}   Vessels {space.VesselsDestroyed}", 0), foreground);
            }

            DrawText(graphics, new(1, 21, $"Fuel {space.Fuel}   Shields {space.Shields}", 0), foreground);
            DrawText(graphics, new(1, 23, space.Message, 0), foreground);
        }
        else if (_spaceLoadError is { } error)
        {
            DrawText(graphics, new(1, 1, "Could not load SPACE flight assets.", 0), foreground);
            DrawText(graphics, new(1, 3, Path.GetFileName(error), 0), foreground);
        }
    }
}
