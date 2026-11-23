using System.Collections.Concurrent;
using System.Media;
using WorldDomination.Ultima.One.Domain.Out.Sound;

namespace WorldDomination.Ultima.One.Application;

/// <summary>Plays OUT's PC speaker routines as square waves through the host sound device.</summary>
internal sealed class PcSpeakerPlayer : IDisposable
{
    private const int SampleRate = 44100;
    private const short Amplitude = 24000;
    private const int LeadSilenceMilliseconds = 40, TailSilenceMilliseconds = 10, MaximumBacklog = 2, TickId = 9;
    private readonly SoundPlayer?[] _players = new SoundPlayer?[OutSounds.Count];
    private readonly MemoryStream?[] _streams = new MemoryStream?[OutSounds.Count];
    private readonly BlockingCollection<int> _queue = [];
    private readonly Thread _worker;

    internal PcSpeakerPlayer()
    {
        _worker = new Thread(RunQueue) { IsBackground = true, Name = "PC speaker" };
        _worker.Start();
    }

    /// <summary>Queues every requested routine; each plays to its end before the next starts, as in DOS.</summary>
    internal void Play(IReadOnlyList<int> ids)
    {
        foreach (int id in ids)
        {
            if ((uint)id >= OutSounds.Count || _queue.IsAddingCompleted)
            {
                continue;
            }

            // Sound 9 is a 0.2 ms tick that SPACE plays twice per front-view poll; it never waits behind another sound.
            if (id == TickId && _queue.Count > 0)
            {
                continue;
            }

            // A full backlog drops its oldest sound, so a beam is not lost behind older ones.
            if (_queue.Count >= MaximumBacklog)
            {
                _queue.TryTake(out _);
            }

            try
            {
                _queue.Add(id);
            }
            catch (InvalidOperationException)
            {
                // Disposal completed the queue between the check and the add.
            }
        }
    }

    public void Dispose()
    {
        _queue.CompleteAdding();
        _worker.Join(TimeSpan.FromSeconds(2));
        foreach (var player in _players)
        {
            player?.Dispose();
        }

        foreach (var stream in _streams)
        {
            stream?.Dispose();
        }

        _queue.Dispose();
    }

    private SoundPlayer Prepare(int id)
    {
        if (_players[id] is not { } player)
        {
            _streams[id] = new MemoryStream(Render(OutSounds.Pulses(id)));
            player = _players[id] = new SoundPlayer(_streams[id]);
            player.Load();
        }

        return player;
    }

    // Renders every sound and plays a silent clip so the first real step does not pay for loading or device start-up.
    private void Warm()
    {
        try
        {
            for (int id = 0; id < OutSounds.Count; id++)
            {
                Prepare(id);
            }

            using var silence = new MemoryStream(Wav(new short[SampleRate / 4].ToList()));
            using var player = new SoundPlayer(silence);
            player.PlaySync();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or TimeoutException)
        {
            // Warm-up is best effort.
        }
    }

    private void RunQueue()
    {
        Warm();
        foreach (int id in _queue.GetConsumingEnumerable())
        {
            try
            {
                var player = Prepare(id);

                player.PlaySync();
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or TimeoutException)
            {
                // A missing or busy sound device must not stop the game.
            }
        }
    }

    private static byte[] Render(IReadOnlyList<PcSpeakerPulse> pulses)
    {
        var samples = new List<short>();
        samples.AddRange(new short[SampleRate * LeadSilenceMilliseconds / 1000]);
        double carry = 0;
        foreach (var pulse in pulses)
        {
            carry += pulse.Loops * OutSounds.LoopSeconds * SampleRate;
            int count = (int)carry;
            carry -= count;
            samples.AddRange(Enumerable.Repeat(pulse.High ? Amplitude : (short)-Amplitude, count));
        }

        samples.AddRange(new short[SampleRate * TailSilenceMilliseconds / 1000]);
        return Wav(samples);
    }

    private static byte[] Wav(List<short> samples)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        int bytes = samples.Count * sizeof(short);
        writer.Write("RIFF"u8);
        writer.Write(36 + bytes);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(SampleRate);
        writer.Write(SampleRate * sizeof(short));
        writer.Write((short)sizeof(short));
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(bytes);
        foreach (short sample in samples)
        {
            writer.Write(sample);
        }

        writer.Flush();
        return buffer.ToArray();
    }
}
