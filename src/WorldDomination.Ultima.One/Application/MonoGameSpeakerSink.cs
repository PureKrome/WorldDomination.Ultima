using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Audio;
using WorldDomination.Ultima.One.Domain.Out.Sound;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

/// <summary>
/// Plays the PC speaker queue through one running <see cref="DynamicSoundEffectInstance"/>: each game update keeps a few
/// short chunks (10 ms each) of queue output, or silence, submitted, so a sound starts within roughly 30 to 40 ms. The
/// wave position lives in the queue, so chunk boundaries do not click. Without an audio device the game stays silent.
/// </summary>
internal sealed class MonoGameSpeakerSink : IDisposable
{
    private const int ChunkSamples = PcSpeakerQueue.SampleRate / 100, TargetPendingChunks = 4;
    private readonly PcSpeakerQueue _queue;
    private readonly DisplayAudioOptions _options;
    private readonly DynamicSoundEffectInstance? _instance;
    private readonly short[] _samples = new short[ChunkSamples];

    internal MonoGameSpeakerSink(PcSpeakerQueue queue, DisplayAudioOptions options)
    {
        _queue = queue;
        _options = options;
        try
        {
            // Render every sound now so the first footstep pays for neither rendering nor audio start-up.
            for (int id = 0; id < OutSounds.Count; id++)
            {
                _ = queue.Render(id);
            }

            _instance = new DynamicSoundEffectInstance(PcSpeakerQueue.SampleRate, AudioChannels.Mono);
            Feed();
            _instance.Play();
        }
        catch (Exception ex) when (ex is NoAudioHardwareException or InvalidOperationException or DllNotFoundException)
        {
            _instance?.Dispose();
            _instance = null;
        }
    }

    /// <summary>Tops up the submitted chunks; call from every game update.</summary>
    internal void Feed()
    {
        if (_instance is null)
        {
            return;
        }

        try
        {
            while (_instance.PendingBufferCount < TargetPendingChunks)
            {
                _ = _queue.ReadSamples(_samples);
                _options.ApplyGain(_samples); // Volume and mute act on what is heard; cmd_noise (U1-13) already decided what the queue holds.
                _instance.SubmitBuffer(MemoryMarshal.AsBytes(_samples.AsSpan()).ToArray());
            }
        }
        catch (InvalidOperationException)
        {
            // A device that vanished mid-game must not stop the game.
        }
    }

    public void Dispose() => _instance?.Dispose();
}
