namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>
/// The background queue (decisions U2-G2 and U2-G8). An entry is all the sound of one action: one entry plays to its end, at most <see cref="MaximumWaiting"/> wait behind it, and a full
/// queue drops the whole entry that has waited longest. Used from the game's thread only.
/// </summary>
public sealed class SpeakerSoundQueue
{
    /// <summary>The most entries that wait behind the playing one.</summary>
    public const int MaximumWaiting = 2;

    private readonly Queue<short[]> _waiting = new();
    private short[]? _playing;
    private int _position;

    /// <summary>The number of entries behind the playing one.</summary>
    public int WaitingCount => _waiting.Count;

    /// <summary>Starts <paramref name="samples"/> when nothing plays, otherwise lets them wait. An empty entry is ignored.</summary>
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

    /// <summary>Fills <paramref name="buffer"/> with the next samples, entry after entry, and with silence once nothing is left.</summary>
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
