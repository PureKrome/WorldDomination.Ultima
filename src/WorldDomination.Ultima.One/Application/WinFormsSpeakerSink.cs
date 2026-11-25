using System.Media;
using WorldDomination.Ultima.One.Domain.Out.Sound;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

/// <summary>
/// Plays the PC speaker queue through the Windows sound device. <see cref="SoundPlayer"/> plays whole clips, so each
/// sound is pulled from the queue when it starts and played to its end on a background thread.
/// </summary>
internal sealed class WinFormsSpeakerSink : IDisposable
{
    private readonly PcSpeakerQueue _queue;
    private readonly SemaphoreSlim _signal = new(0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Thread _worker;

    internal WinFormsSpeakerSink(PcSpeakerQueue queue)
    {
        _queue = queue;
        _queue.Queued += OnQueued;
        _worker = new Thread(Run) { IsBackground = true, Name = "PC speaker" };
        _worker.Start();
    }

    public void Dispose()
    {
        _queue.Queued -= OnQueued;
        _stop.Cancel();
        _worker.Join(TimeSpan.FromSeconds(2));
        _signal.Dispose();
        _stop.Dispose();
    }

    private void OnQueued()
    {
        try
        {
            _ = _signal.Release();
        }
        catch (ObjectDisposedException)
        {
            // Disposal removed the sink between the event and the release.
        }
    }

    // Renders every sound and plays a silent clip so the first real step pays for neither rendering nor device start-up.
    private void Warm()
    {
        try
        {
            for (int id = 0; id < OutSounds.Count; id++)
            {
                _ = _queue.Render(id);
            }

            using var silence = new MemoryStream(Wav(new short[PcSpeakerQueue.SampleRate / 4]));
            using var player = new SoundPlayer(silence);
            player.PlaySync();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or TimeoutException)
        {
            // Warm-up is best effort.
        }
    }

    private void Run()
    {
        Warm();
        try
        {
            while (true)
            {
                if (!_queue.TryTakeNextSound(out var samples))
                {
                    _signal.Wait(_stop.Token);
                    continue;
                }

                try
                {
                    using var clip = new MemoryStream(Wav(samples));
                    using var player = new SoundPlayer(clip);
                    player.PlaySync();
                }
                catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or TimeoutException)
                {
                    // A missing or busy sound device must not stop the game.
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Disposal ends the loop.
        }
    }

    private static byte[] Wav(short[] samples)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer);
        int bytes = samples.Length * sizeof(short);
        writer.Write("RIFF"u8);
        writer.Write(36 + bytes);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(PcSpeakerQueue.SampleRate);
        writer.Write(PcSpeakerQueue.SampleRate * sizeof(short));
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
