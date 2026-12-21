namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>
/// What one speaker routine does, as the notes of its output and the time the original is busy. Pure data: the same inputs (the sound flag <c>[54d]</c> and the delay word
/// <c>[58c]</c>) always give the same timeline.
/// </summary>
public sealed class SpeakerTimeline
{
    internal SpeakerTimeline(IReadOnlyList<SpeakerNote> notes, long totalInstructions)
    {
        Notes = notes;
        TotalInstructions = totalInstructions;
    }

    /// <summary>The notes from the moment the speaker gate first goes on to the moment it last goes off; a rest between two tones is a silent note. Empty when the sound is off.</summary>
    public IReadOnlyList<SpeakerNote> Notes { get; }

    /// <summary>
    /// The instructions from the <c>CALL</c> of the routine to its <c>RET</c>, including the set-up before the first tone and the clean-up after the last. The original busy-waits for
    /// this long, so a host that froze the game for <see cref="TotalMicroseconds"/> would match the original pace (the accepted host policy plays in the background instead).
    /// </summary>
    public long TotalInstructions { get; }

    /// <summary>The time the original is busy at the <c>cycles=500</c> reference speed.</summary>
    public double TotalMicroseconds => TotalInstructions * SpeakerTiming.InstructionMicroseconds;

    /// <summary>The sum of the notes in microseconds (the lead-in and the tail of the routine are not part of it).</summary>
    public double NotesMicroseconds => Notes.Sum(static note => note.Microseconds);

    /// <summary>Hands every note to <paramref name="sink"/> in order.</summary>
    public void PlayTo(ISpeakerSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        foreach (SpeakerNote note in Notes)
        {
            sink.Play(note);
        }
    }
}
