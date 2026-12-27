using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Audio;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.Application;

/// <summary>The MonoGame side of the speaker: one dynamic sound instance that keeps running. Any failure of the backend leaves as a <see cref="SpeakerDeviceException"/>, which <see cref="RecoveringSpeakerDevice"/> logs.</summary>
internal sealed class MonoGameSpeakerDevice : ISpeakerStream
{
    private DynamicSoundEffectInstance? _instance;

    public MonoGameSpeakerDevice()
    {
        try
        {
            _instance = new DynamicSoundEffectInstance(SpeakerSampleRenderer.SampleRate, AudioChannels.Mono);
            _instance.Play();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Dispose();
            throw new SpeakerDeviceException("The audio instance could not start.", ex);
        }
    }

    public int PendingChunks
    {
        get
        {
            try
            {
                return _instance?.PendingBufferCount ?? 0;
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                throw new SpeakerDeviceException("The audio instance failed.", ex);
            }
        }
    }

    public void Submit(ReadOnlySpan<short> samples)
    {
        try
        {
            _instance?.SubmitBuffer(MemoryMarshal.AsBytes(samples).ToArray());
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            throw new SpeakerDeviceException("The audio instance failed.", ex);
        }
    }

    public void Dispose()
    {
        try
        {
            _instance?.Dispose();
        }
        catch (Exception ex) when (ex is InvalidOperationException or NoAudioHardwareException)
        {
            // Already failed; the failure that matters has been or will be reported.
        }

        _instance = null;
    }
}
