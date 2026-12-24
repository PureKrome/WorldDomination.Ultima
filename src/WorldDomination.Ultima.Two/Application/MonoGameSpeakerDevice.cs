using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Audio;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.Application;

/// <summary>The MonoGame side of the speaker: one dynamic sound instance that keeps running. Without audio hardware, or when it fails later, the game stays silent.</summary>
internal sealed class MonoGameSpeakerDevice : ISpeakerDevice, IDisposable
{
    private DynamicSoundEffectInstance? _instance;

    public MonoGameSpeakerDevice()
    {
        try
        {
            _instance = new DynamicSoundEffectInstance(SpeakerSampleRenderer.SampleRate, AudioChannels.Mono);
            _instance.Play();
        }
        catch (Exception ex) when (IsAudioFailure(ex))
        {
            Dispose();
        }
    }

    public int PendingChunks => _instance?.PendingBufferCount ?? 0;

    public bool TrySubmit(ReadOnlySpan<short> samples)
    {
        if (_instance is null)
        {
            return false;
        }

        try
        {
            _instance.SubmitBuffer(MemoryMarshal.AsBytes(samples).ToArray());
            return true;
        }
        catch (Exception ex) when (IsAudioFailure(ex))
        {
            Dispose();
            return false;
        }
    }

    public void Dispose()
    {
        _instance?.Dispose();
        _instance = null;
    }

    private static bool IsAudioFailure(Exception ex) => ex is NoAudioHardwareException or InvalidOperationException or DllNotFoundException;
}
