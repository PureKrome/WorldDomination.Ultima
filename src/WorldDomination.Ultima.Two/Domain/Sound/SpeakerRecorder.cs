namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>
/// The PC speaker as the routines see it: an instruction clock, the divisor programmed into PIT channel 2 and the gate bit of port <c>61h</c>. A routine calls
/// <see cref="Tick"/> for the instructions it executes and <see cref="SetDivisor"/>, <see cref="GateOn"/> and <see cref="GateOff"/> at the <c>OUT</c> that does it; the notes are the
/// stretches between two such changes. The first note starts when the gate first goes on; equal neighbours are merged.
/// </summary>
internal sealed class SpeakerRecorder
{
    private readonly List<SpeakerNote> _notes = [];
    private long _now;
    private long _segmentStart;
    private bool _gate;
    private bool _started;
    private ushort _divisor;

    public void Tick(long instructions) => _now += instructions;

    public void SetDivisor(ushort divisor)
    {
        Close();
        _divisor = divisor;
    }

    public void GateOn()
    {
        Close();
        _gate = true;
        _started = true;
    }

    public void GateOff()
    {
        Close();
        _gate = false;
    }

    public SpeakerTimeline Build() => new(_notes, _now);

    private void Close()
    {
        long length = _now - _segmentStart;
        _segmentStart = _now;
        if (!_started || length == 0)
        {
            return;
        }

        var note = new SpeakerNote(_gate, _gate ? _divisor : (ushort)0, length);
        if (_notes.Count > 0 && _notes[^1] is { } last && last.Audible == note.Audible && last.Divisor == note.Divisor)
        {
            _notes[^1] = last with { Instructions = last.Instructions + note.Instructions };
        }
        else
        {
            _notes.Add(note);
        }
    }
}
