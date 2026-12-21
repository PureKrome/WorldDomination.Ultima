namespace WorldDomination.Ultima.Two.Domain.Sound;

/// <summary>
/// The port a host implements to sound the PC speaker (square wave on PIT channel 2). The Domain only produces <see cref="SpeakerTimeline"/>s and hands their notes over in order;
/// it has no audio backend. Which backend a host uses is an open owner decision (docs/u2-host.md, "Speaker sink options"). A sink is called from one thread, one note at a time.
/// </summary>
public interface ISpeakerSink
{
    /// <summary>Sounds <paramref name="note"/> (a tone or a silence) for its length. The call may return at once and let the host mix the notes in the background.</summary>
    void Play(SpeakerNote note);
}
