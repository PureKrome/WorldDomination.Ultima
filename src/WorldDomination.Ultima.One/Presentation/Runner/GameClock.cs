namespace WorldDomination.Ultima.One.Presentation.Runner;

/// <summary>
/// The game's monotonic clock: a <see cref="TimeProvider"/> timeline that stops while paused. Every timestamp the game
/// keeps comes from here, so pausing freezes every clock at once and resuming continues from where each stood, with no
/// catch-up burst of the time spent paused.
/// </summary>
public sealed class GameClock(TimeProvider time)
{
    private const long PitFrequency = 1_193_182, BiosDivisor = 65_536;
    private readonly TimeProvider _time = time ?? throw new ArgumentNullException(nameof(time));
    private long _pausedTotal, _pausedAt;

    /// <summary>Gets the underlying time provider (wall-clock reads that are not game time).</summary>
    public TimeProvider Time => _time;

    /// <summary>Gets a value indicating whether the clock is paused.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>Gets the timestamp frequency, in ticks per second.</summary>
    public long Frequency => _time.TimestampFrequency;

    /// <summary>Gets the current game timestamp, which does not move while paused.</summary>
    public long Timestamp => (IsPaused ? _pausedAt : _time.GetTimestamp()) - _pausedTotal;

    /// <summary>Stops the clock. Pausing twice is harmless.</summary>
    public void Pause()
    {
        if (!IsPaused)
        {
            _pausedAt = _time.GetTimestamp();
            IsPaused = true;
        }
    }

    /// <summary>Restarts the clock; the time spent paused is not counted. Resuming twice is harmless.</summary>
    public void Resume()
    {
        if (IsPaused)
        {
            _pausedTotal += _time.GetTimestamp() - _pausedAt;
            IsPaused = false;
        }
    }

    /// <summary>Gets the game time since a timestamp from <see cref="Timestamp"/>.</summary>
    /// <param name="start">The earlier timestamp.</param>
    /// <returns>The elapsed time.</returns>
    public TimeSpan Elapsed(long start) => _time.GetElapsedTime(start, Timestamp);

    /// <summary>Gets the game time between two timestamps from <see cref="Timestamp"/>.</summary>
    /// <param name="start">The earlier timestamp.</param>
    /// <param name="end">The later timestamp.</param>
    /// <returns>The elapsed time.</returns>
    public TimeSpan Elapsed(long start, long end) => _time.GetElapsedTime(start, end);

    /// <summary>
    /// Gets the BIOS timer ticks (the 1,193,182 Hz PIT divided by 65,536, about 18.2 a second) since a timestamp;
    /// OUT, SPACE and MONDAIN count these rather than seconds.
    /// </summary>
    /// <param name="start">The earlier timestamp.</param>
    /// <returns>The whole BIOS ticks elapsed.</returns>
    public long BiosTicksSince(long start) =>
        (long)((Int128)Elapsed(start).Ticks * PitFrequency / (TimeSpan.TicksPerSecond * BiosDivisor));
}
