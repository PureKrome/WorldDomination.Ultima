using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>Where the session sends the sounds it asks for. The window gives it a <see cref="SpeakerSoundPlayer"/>; a test gives it a recorder.</summary>
public interface ISpeakerOutput
{
    /// <summary>Plays all the sounds of one action, in order, as one entry (decision U2-G8).</summary>
    void Play(params ReadOnlySpan<SpeakerTimeline> action);
}
