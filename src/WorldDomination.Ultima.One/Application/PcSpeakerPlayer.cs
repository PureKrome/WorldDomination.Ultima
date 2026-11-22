using System.Media;
using WorldDomination.Ultima.One.Domain.Out.Sound;

namespace WorldDomination.Ultima.One.Application;

/// <summary>Plays OUT's PC speaker routines as square waves through the host sound device.</summary>
internal sealed class PcSpeakerPlayer : IDisposable
{
    private const int SampleRate = 44100;
    private const byte Low = 96, High = 160, Silence = 128;
    private readonly byte[]?[] _wavs = new byte[]?[OutSounds.Count];
    private SoundPlayer? _player;
    private MemoryStream? _stream;

    /// <summary>Starts the latest requested routine, replacing any sound still playing.</summary>
    internal void Play(IReadOnlyList<int> ids)
    {
        if (ids.Count == 0)
        {
            return;
        }

        int id = ids[^1];
        if ((uint)id >= OutSounds.Count)
        {
            return;
        }

        try
        {
            _player?.Stop();
            _player?.Dispose();
            _stream?.Dispose();
            _stream = new MemoryStream(_wavs[id] ??= Render(OutSounds.Pulses(id)));
            _player = new SoundPlayer(_stream);
            _player.Play();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or TimeoutException)
        {
            // A missing or busy sound device must not stop the game.
        }
    }

    public void Dispose()
    {
        _player?.Stop();
        _player?.Dispose();
        _stream?.Dispose();
    }

    private static byte[] Render(IReadOnlyList<PcSpeakerPulse> pulses)
    {
        var samples = new List<byte>();
        double carry = 0;
        foreach (var pulse in pulses)
        {
            carry += pulse.Loops * OutSounds.LoopSeconds * SampleRate;
            int count = (int)carry;
            carry -= count;
            samples.AddRange(Enumerable.Repeat(pulse.High ? High : Low, count));
        }

        samples.AddRange(Enumerable.Repeat(Silence, SampleRate / 50));
        return Wav(samples);
    }

    private static byte[] Wav(List<byte> samples)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        writer.Write("RIFF"u8);
        writer.Write(36 + samples.Count);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(SampleRate);
        writer.Write(SampleRate);
        writer.Write((short)1);
        writer.Write((short)8);
        writer.Write("data"u8);
        writer.Write(samples.Count);
        writer.Write(samples.ToArray());
        writer.Flush();
        return buffer.ToArray();
    }
}
