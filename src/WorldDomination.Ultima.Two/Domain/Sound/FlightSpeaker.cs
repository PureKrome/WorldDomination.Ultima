namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>
/// The speaker of the space flight (<c>6c4c</c>, <c>726b</c>, <c>7276</c>, <c>7289</c>): the gate and the divisor carried from one star pass to the next. The flight calls the
/// speaker routines between two stars and never waits for a tone, so a note lasts until the next call; the stars' own time is the host's estimate of a star pass (<c>docs/ultima2/exe/ULTIMAII-space.md</c>,
/// accepted U2-G5), which is why the caller passes the lengths in. <see cref="Pass"/> turns the calls of one pass into a <see cref="SpeakerTimeline"/> that is as long as the pass.
/// </summary>
public sealed class FlightSpeaker
{
    private bool _gate;
    private ushort _divisor;
    private bool _sounded;

    /// <summary>
    /// The notes of one star pass. <paramref name="events"/> are the calls made in it, in order; call <c>k</c> happens after <c>Star</c> stars of <paramref name="stars"/>, each taking
    /// <paramref name="starInstructions"/>, and the end-of-pass wait (<paramref name="totalInstructions"/> minus the stars) runs under the last state. A <c>Start</c> turns the gate on only
    /// when <paramref name="soundOff"/> (<c>[54d]</c>) is false; a gate already on stays on when the flag is set later (the original tests it only in <c>speaker_start</c>).
    /// The result has no notes until the flight has made its first sound, so a game with the sound off stays silent; after that silent stretches are kept, so the rhythm of the blips holds.
    /// </summary>
    public SpeakerTimeline Pass(IReadOnlyList<FlightSpeakerEvent> events, int stars, long starInstructions, long totalInstructions, bool soundOff)
    {
        ArgumentNullException.ThrowIfNull(events);
        var notes = new List<SpeakerNote>();
        long cursor = 0;
        foreach (FlightSpeakerEvent e in events)
        {
            Append(notes, Math.Min(e.Star, stars) * starInstructions - cursor);
            cursor = Math.Max(cursor, Math.Min(e.Star, stars) * starInstructions);
            Apply(e, soundOff);
        }

        Append(notes, totalInstructions - cursor);
        return new SpeakerTimeline(_sounded ? notes : [], totalInstructions);
    }

    /// <summary>Applies calls made outside any star pass (the stop at the end of the flight).</summary>
    public void Apply(IEnumerable<FlightSpeakerEvent> events, bool soundOff)
    {
        ArgumentNullException.ThrowIfNull(events);
        foreach (FlightSpeakerEvent e in events)
        {
            Apply(e, soundOff);
        }
    }

    private void Apply(FlightSpeakerEvent e, bool soundOff)
    {
        switch (e.Action)
        {
            case FlightSpeakerAction.Start:
                _divisor = e.Divisor;
                _gate = !soundOff;
                break;
            case FlightSpeakerAction.SetDivisor:
                _divisor = e.Divisor;
                break;
            default:
                _gate = false;
                break;
        }
    }

    private void Append(List<SpeakerNote> notes, long instructions)
    {
        if (instructions <= 0)
        {
            return;
        }

        _sounded |= _gate;
        var note = _gate ? new SpeakerNote(true, _divisor, instructions) : new SpeakerNote(false, 0, instructions);
        if (notes.Count > 0 && notes[^1].Audible == note.Audible && notes[^1].Divisor == note.Divisor)
        {
            notes[^1] = notes[^1] with { Instructions = notes[^1].Instructions + instructions };
        }
        else
        {
            notes.Add(note);
        }
    }
}
