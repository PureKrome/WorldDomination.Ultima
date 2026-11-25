using WorldDomination.Ultima.One.Domain.Out.Sound;

namespace WorldDomination.Ultima.One.Presentation;

/// <summary>
/// The host-neutral PC speaker: queues OUT's sound routines and renders them as 16-bit mono square-wave PCM that a
/// host sink pulls with <see cref="ReadSamples"/> (a WinForms player, or a MonoGame dynamic sound instance fed in
/// short chunks). Each sound plays to its end before the next starts, as in DOS; the backlog and the sound-9 tick
/// rules are recorded in the bugs and differences list.
/// </summary>
public sealed class PcSpeakerQueue
{
    /// <summary>The PCM sample rate, in samples per second.</summary>
    public const int SampleRate = 44100;

    /// <summary>The square wave's peak sample value.</summary>
    public const short Amplitude = 24000;

    /// <summary>The silence before each sound, so the audio device does not clip the short footstep.</summary>
    public const int LeadSilenceMilliseconds = 40;

    /// <summary>The silence after each sound.</summary>
    public const int TailSilenceMilliseconds = 10;

    /// <summary>The most sounds that wait behind the one playing.</summary>
    public const int MaximumBacklog = 2;

    /// <summary>The 0.2 ms tick that SPACE plays twice per front-view poll; it never waits behind another sound.</summary>
    public const int TickId = 9;

    private readonly Lock _gate = new();
    private readonly Queue<int> _waiting = new();
    private readonly short[]?[] _rendered = new short[OutSounds.Count][];
    private short[]? _current;
    private int _position;

    /// <summary>Raised, outside the lock, after at least one sound was queued.</summary>
    public event Action? Queued;

    /// <summary>Gets how many sounds wait behind the one playing.</summary>
    public int WaitingCount
    {
        get
        {
            lock (_gate)
            {
                return _waiting.Count;
            }
        }
    }

    /// <summary>Gets the samples left until the playing sound ends, or the first waiting sound's length when none plays.</summary>
    public int NextSoundSamples
    {
        get
        {
            lock (_gate)
            {
                return _current is { } current ? current.Length - _position
                    : _waiting.Count > 0 ? Render(_waiting.Peek()).Length : 0;
            }
        }
    }

    /// <summary>
    /// Takes the rest of the playing sound, or else the first waiting sound, as one step, so a sink that plays whole
    /// clips cannot lose the head to a concurrent <see cref="Play"/> between looking and taking.
    /// </summary>
    /// <param name="samples">The samples taken, which are not to be changed.</param>
    /// <returns>True when there was a sound.</returns>
    public bool TryTakeNextSound(out short[] samples)
    {
        lock (_gate)
        {
            if (_current is { } current)
            {
                samples = _position == 0 ? current : current[_position..];
                _current = null;
                return true;
            }

            if (_waiting.Count == 0)
            {
                samples = [];
                return false;
            }

            samples = Render(_waiting.Dequeue());
            return true;
        }
    }

    /// <summary>Gets the PCM for one sound: lead silence, one run per pulse, then tail silence.</summary>
    /// <param name="id">The sound number (0 to <see cref="OutSounds.Count"/> - 1).</param>
    /// <returns>The samples, shared and not to be changed.</returns>
    public short[] Render(int id)
    {
        lock (_gate)
        {
            return _rendered[id] ??= RenderPulses(OutSounds.Pulses(id));
        }
    }

    /// <summary>Queues every requested routine; each plays to its end before the next starts, as in DOS.</summary>
    /// <param name="ids">The sound numbers, in order. Unknown numbers are ignored.</param>
    public void Play(IReadOnlyList<int> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        bool queued = false;
        lock (_gate)
        {
            foreach (int id in ids)
            {
                if ((uint)id >= OutSounds.Count)
                {
                    continue;
                }

                // Sound 9 never waits behind another sound.
                if (id == TickId && _waiting.Count > 0)
                {
                    continue;
                }

                // A full backlog drops its oldest sound, so a beam is not lost behind older ones.
                if (_waiting.Count >= MaximumBacklog)
                {
                    _waiting.Dequeue();
                }

                _waiting.Enqueue(id);
                queued = true;
            }
        }

        if (queued)
        {
            Queued?.Invoke();
        }
    }

    /// <summary>
    /// Fills the buffer with the next samples: the rest of the playing sound, then each waiting sound in turn, then
    /// silence once the queue is empty. The wave position is held between calls, so any chunk size sounds the same.
    /// </summary>
    /// <param name="buffer">The buffer to fill completely.</param>
    /// <returns>How many leading samples belong to sounds (the rest is idle silence).</returns>
    public int ReadSamples(Span<short> buffer)
    {
        int filled = 0;
        lock (_gate)
        {
            while (filled < buffer.Length)
            {
                if (_current is null)
                {
                    if (_waiting.Count == 0)
                    {
                        break;
                    }

                    _current = Render(_waiting.Dequeue());
                    _position = 0;
                }

                int count = Math.Min(buffer.Length - filled, _current.Length - _position);
                _current.AsSpan(_position, count).CopyTo(buffer[filled..]);
                filled += count;
                _position += count;
                if (_position == _current.Length)
                {
                    _current = null;
                }
            }
        }

        buffer[filled..].Clear();
        return filled;
    }

    private static short[] RenderPulses(IReadOnlyList<PcSpeakerPulse> pulses)
    {
        var samples = new List<short>(new short[SampleRate * LeadSilenceMilliseconds / 1000]);
        double carry = 0;
        foreach (var pulse in pulses)
        {
            carry += pulse.Loops * OutSounds.LoopSeconds * SampleRate;
            int count = (int)carry;
            carry -= count;
            samples.AddRange(Enumerable.Repeat(pulse.High ? Amplitude : (short)-Amplitude, count));
        }

        samples.AddRange(new short[SampleRate * TailSilenceMilliseconds / 1000]);
        return [.. samples];
    }
}
