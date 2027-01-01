namespace WorldDomination.Ultima.Two.PresentationTests.Sound.RecoveringSpeakerDeviceTests;

public abstract class RecoveringSpeakerDeviceTestsBase
{
    private protected readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero));

    protected readonly List<string> _lines = [];

    private protected readonly Queue<Func<FakeStream>> _opens = new();

    protected int _opened;

    protected RecoveringSpeakerDevice Create() => new(Open, new ListLog(_lines), _time);

    protected ISpeakerStream Open()
    {
        _opened++;
        return _opens.Dequeue()();
    }

    internal sealed class ListLog(List<string> lines) : IAudioLog
    {
        public void Write(string line) => lines.Add(line);
    }

    internal sealed class FakeStream : ISpeakerStream
    {
        public bool FailSubmit { get; init; }

        public bool FailPending { get; init; }

        public bool Disposed { get; private set; }

        public List<short> Submitted { get; } = [];

        private int _submits;

        public int PendingChunks => FailPending ? throw new SpeakerDeviceException("read", new NotSupportedException("lost")) : _submits;

        public void Submit(ReadOnlySpan<short> samples)
        {
            if (FailSubmit)
            {
                throw new SpeakerDeviceException("submit", new NotSupportedException("lost"));
            }

            Submitted.AddRange(samples);
            _submits++;
        }

        public void Dispose() => Disposed = true;
    }
}
