namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>The audio device as <see cref="SpeakerSoundPlayer"/> needs it: it plays submitted chunks one after another.</summary>
public interface ISpeakerDevice
{
    /// <summary>The number of submitted chunks that have not finished playing; 0 without a working device.</summary>
    int PendingChunks { get; }

    /// <summary>Submits 16-bit mono samples at <see cref="SpeakerSampleRenderer.SampleRate"/>; false when there is no working device and the chunk is lost.</summary>
    bool TrySubmit(ReadOnlySpan<short> samples);
}
