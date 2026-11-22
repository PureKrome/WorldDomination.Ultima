using System.Diagnostics;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;

namespace WorldDomination.Ultima.One.Application;

internal sealed partial class LauncherWindow
{
    private const int SpaceKeyboardCapacity = 15;
    private readonly Queue<byte> _spaceKeys = new(SpaceKeyboardCapacity);
    private readonly byte[] _spacePixels = new byte[SpaceFlightSession.PixelCount];
    private SpaceFlightSession? _space;
    private string? _spaceLoadError;
    private long _spaceClock, _spacePolls;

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

        long polls = BiosTicksSince(_spaceClock) / SpaceFlightSession.TimerTicksPerPoll;
        bool redraw = false;
        while (_spacePolls < polls)
        {
            _spacePolls++;
            redraw |= _space.FinishPoll();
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
            DrawText(graphics, new(1, 19, "Arrows: rotate / thrust / reverse", 0), foreground);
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
