namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>
/// The background queue of rendered sounds (decision U2-G2): one sound plays to its end, at most <see cref="MaximumWaiting"/> wait behind it, and a full queue drops the sound that has
/// waited longest. Used from the game's thread only.
/// </summary>
public sealed class SpeakerSoundQueue
{
    /// <summary>The most sounds that wait behind the playing one.</summary>
    public const int MaximumWaiting = 2;

    private readonly Queue<short[]> _waiting = new();
    private short[]? _playing;
    private int _position;

    /// <summary>The number of sounds behind the playing one.</summary>
    public int WaitingCount => _waiting.Count;

    /// <summary>Starts <paramref name="samples"/> when nothing plays, otherwise lets them wait. An empty sound is ignored.</summary>
    public void Add(short[] samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Length == 0)
        {
            return;
        }

        if (_playing is null)
        {
            _playing = samples;
            return;
        }

        if (_waiting.Count == MaximumWaiting)
        {
            _ = _waiting.Dequeue();
        }

        _waiting.Enqueue(samples);
    }

    /// <summary>Fills <paramref name="buffer"/> with the next samples, sound after sound, and with silence once nothing is left.</summary>
    public void Read(Span<short> buffer)
    {
        while (_playing is { } playing && buffer.Length > 0)
        {
            int count = Math.Min(buffer.Length, playing.Length - _position);
            playing.AsSpan(_position, count).CopyTo(buffer);
            buffer = buffer[count..];
            _position += count;
            if (_position == playing.Length)
            {
                _position = 0;
                _playing = _waiting.TryDequeue(out short[]? next) ? next : null;
            }
        }

        buffer.Clear();
    }
}
