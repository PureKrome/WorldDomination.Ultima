namespace WorldDomination.Ultima.Two.Presentation.Sound;

/// <summary>
/// The speaker device that does not stay silent for good (issue #302). When the stream cannot be opened or fails later, the failure is written to the <see cref="IAudioLog"/>, once per
/// distinct failure (type and message), the game goes on without sound, and the stream is opened again when a sound is queued and <see cref="RetryInterval"/> has passed.
/// </summary>
public sealed class RecoveringSpeakerDevice : ISpeakerDevice, IDisposable
{
    /// <summary>The least time between two attempts to open the stream after a failure.</summary>
    public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    private readonly Func<ISpeakerStream> _open;
    private readonly IAudioLog _log;
    private readonly TimeProvider _time;
    private readonly HashSet<string> _logged = [];
    private ISpeakerStream? _stream;
    private long _failedAt;

    public RecoveringSpeakerDevice(Func<ISpeakerStream> open, IAudioLog log, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(time);
        (_open, _log, _time) = (open, log, time);
        Open();
    }

    public bool IsWorking => _stream is not null;

    public int PendingChunks
    {
        get
        {
            if (_stream is null)
            {
                return 0;
            }

            try
            {
                return _stream.PendingChunks;
            }
            catch (SpeakerDeviceException ex)
            {
                Fail("read", ex);
                return 0;
            }
        }
    }

    public bool TrySubmit(ReadOnlySpan<short> samples)
    {
        if (_stream is null)
        {
            return false;
        }

        try
        {
            _stream.Submit(samples);
            return true;
        }
        catch (SpeakerDeviceException ex)
        {
            Fail("submit", ex);
            return false;
        }
    }

    public void SoundQueued()
    {
        if (_stream is null && _time.GetElapsedTime(_failedAt) >= RetryInterval)
        {
            Open();
        }
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _stream = null;
    }

    private void Open()
    {
        try
        {
            _stream = _open();
        }
        catch (SpeakerDeviceException ex)
        {
            Fail("start", ex);
        }
    }

    private void Fail(string phase, SpeakerDeviceException ex)
    {
        _stream?.Dispose();
        _stream = null;
        _failedAt = _time.GetTimestamp();
        Exception cause = ex.InnerException ?? ex;
        string failure = $"{cause.GetType().FullName}: {cause.Message}";
        if (_logged.Add(failure))
        {
            _log.Write($"{_time.GetUtcNow():yyyy-MM-dd HH:mm:ss}Z {phase} {failure}");
        }
    }
}
