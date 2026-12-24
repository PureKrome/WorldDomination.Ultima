using WorldDomination.Ultima.Two.Domain.Sound;

namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>
/// Plays speaker timelines in the background (decision U2-G2): <see cref="Play"/> renders and queues a sound and returns at once, and <see cref="Feed"/>, called on every update of the
/// window, keeps a few short chunks submitted to the device, silence included, so the device never stops between sounds.
/// </summary>
public sealed class SpeakerSoundPlayer(ISpeakerDevice device)
{
    /// <summary>The samples of one chunk: 10 ms.</summary>
    public const int ChunkSamples = SpeakerSampleRenderer.SampleRate / 100;

    /// <summary>The chunks kept submitted: 40 ms, which is also about the longest wait before a sound is heard.</summary>
    public const int TargetChunks = 4;

    private readonly SpeakerSoundQueue _queue = new();
    private readonly short[] _chunk = new short[ChunkSamples];

    /// <summary>Queues one whole sound. A timeline without notes (the sound flag <c>[54d]</c> is off) does nothing.</summary>
    public void Play(SpeakerTimeline timeline) => _queue.Add(SpeakerSampleRenderer.Render(timeline));

    /// <summary>Tops the device up. Without a working device one chunk is read and lost per call, so old sounds do not pile up.</summary>
    public void Feed()
    {
        while (device.PendingChunks < TargetChunks)
        {
            _queue.Read(_chunk);
            if (!device.TrySubmit(_chunk))
            {
                return;
            }
        }
    }
}
