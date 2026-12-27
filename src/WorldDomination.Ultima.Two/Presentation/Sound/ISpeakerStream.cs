namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>One running audio stream behind <see cref="RecoveringSpeakerDevice"/>: the host opens it, feeds it chunks, and disposes it when it fails.</summary>
public interface ISpeakerStream : IDisposable
{
    /// <summary>The number of submitted chunks that have not finished playing.</summary>
    /// <exception cref="SpeakerDeviceException">The stream has failed.</exception>
    int PendingChunks { get; }

    /// <summary>Submits 16-bit mono samples at <see cref="SpeakerSampleRenderer.SampleRate"/>.</summary>
    /// <exception cref="SpeakerDeviceException">The stream has failed.</exception>
    void Submit(ReadOnlySpan<short> samples);
}
