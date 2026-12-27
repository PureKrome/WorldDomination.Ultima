using WorldDomination.Ultima.Two.Domain.Sound;
using WorldDomination.Ultima.Two.Presentation.Sound;

namespace WorldDomination.Ultima.Two.PresentationTests.Sound;

public sealed class RecoveringSpeakerDeviceTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 27, 10, 0, 0, TimeSpan.Zero));
    private readonly List<string> _lines = [];
    private readonly Queue<Func<FakeStream>> _opens = new();
    private int _opened;

    [Fact]
    public void TrySubmit_AfterAFailureToStart_IsFalseAndLogsTheTypeAndMessageOnce()
    {
        // Arrange.
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        using var device = Create();
        short[] chunk = new short[4];

        // Act.
        bool submitted = device.TrySubmit(chunk);
        device.SoundQueued();
        device.SoundQueued();

        // Assert. Within the interval there is no second attempt and no second line.
        submitted.ShouldBeFalse();
        device.PendingChunks.ShouldBe(0);
        _opened.ShouldBe(1);
        _lines.Count.ShouldBe(1);
        _lines[0].ShouldContain("System.InvalidOperationException: no device");
        _lines[0].ShouldContain("start");
    }

    [Fact]
    public void SoundQueued_AfterTheInterval_OpensTheStreamAgain_AndASameFailureIsNotLoggedTwice()
    {
        // Arrange.
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        _opens.Enqueue(() => new FakeStream());
        using var device = Create();

        // Act.
        _time.Advance(RecoveringSpeakerDevice.RetryInterval);
        device.SoundQueued();
        bool whileDown = device.TrySubmit(new short[4]);
        _time.Advance(RecoveringSpeakerDevice.RetryInterval);
        device.SoundQueued();
        bool afterRecovery = device.TrySubmit(new short[4]);

        // Assert.
        whileDown.ShouldBeFalse();
        afterRecovery.ShouldBeTrue();
        _opened.ShouldBe(3);
        _lines.Count.ShouldBe(1);
    }

    [Fact]
    public void SoundQueued_BeforeTheIntervalHasPassed_DoesNotOpenAgain()
    {
        // Arrange.
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        using var device = Create();

        // Act.
        _time.Advance(RecoveringSpeakerDevice.RetryInterval - TimeSpan.FromMilliseconds(1));
        device.SoundQueued();

        // Assert.
        _opened.ShouldBe(1);
    }

    [Fact]
    public void TrySubmit_WhenTheStreamFailsLater_LogsItDisposesTheStreamAndRecoversLater()
    {
        // Arrange.
        var broken = new FakeStream { FailSubmit = true };
        _opens.Enqueue(() => broken);
        _opens.Enqueue(() => new FakeStream());
        using var device = Create();

        // Act.
        bool first = device.TrySubmit(new short[4]);
        _time.Advance(RecoveringSpeakerDevice.RetryInterval);
        device.SoundQueued();
        bool second = device.TrySubmit(new short[4]);

        // Assert.
        first.ShouldBeFalse();
        second.ShouldBeTrue();
        broken.Disposed.ShouldBeTrue();
        _lines.Count.ShouldBe(1);
        _lines[0].ShouldContain("submit");
        _lines[0].ShouldContain("System.NotSupportedException: lost");
    }

    [Fact]
    public void PendingChunks_WhenTheStreamFails_LogsAndIsZero()
    {
        // Arrange.
        _opens.Enqueue(() => new FakeStream { FailPending = true });
        using var device = Create();

        // Act.
        int pending = device.PendingChunks;

        // Assert.
        pending.ShouldBe(0);
        _lines.Count.ShouldBe(1);
        _lines[0].ShouldContain("read");
    }

    [Fact]
    public void TrySubmit_OnAWorkingStream_SubmitsAndReportsPending()
    {
        // Arrange.
        var stream = new FakeStream();
        _opens.Enqueue(() => stream);
        using var device = Create();

        // Act.
        bool submitted = device.TrySubmit(new short[] { 1, 2 });

        // Assert.
        submitted.ShouldBeTrue();
        device.PendingChunks.ShouldBe(1);
        stream.Submitted.ShouldBe([1, 2]);
        _lines.ShouldBeEmpty();
    }

    [Fact]
    public void Dispose_DisposesTheStream_AndTheDeviceIsSilent()
    {
        // Arrange.
        var stream = new FakeStream();
        _opens.Enqueue(() => stream);
        var device = Create();

        // Act.
        device.Dispose();

        // Assert.
        stream.Disposed.ShouldBeTrue();
        device.TrySubmit(new short[1]).ShouldBeFalse();
    }

    [Fact]
    public void Play_ThroughThePlayer_OpensAFailedDeviceAgain()
    {
        // Arrange.
        _opens.Enqueue(() => throw new SpeakerDeviceException("start", new InvalidOperationException("no device")));
        _opens.Enqueue(() => new FakeStream());
        using var device = Create();
        var player = new SpeakerSoundPlayer(device);
        _time.Advance(RecoveringSpeakerDevice.RetryInterval);

        // Act.
        player.Play(SpeakerRoutines.Play(SpeakerSound.Beep, new SpeakerConditions(false, 0)));
        player.Feed();

        // Assert.
        _opened.ShouldBe(2);
        device.PendingChunks.ShouldBe(SpeakerSoundPlayer.TargetChunks);
    }

    private RecoveringSpeakerDevice Create() => new(Open, new ListLog(_lines), _time);

    private ISpeakerStream Open()
    {
        _opened++;
        return _opens.Dequeue()();
    }

    private sealed class ListLog(List<string> lines) : IAudioLog
    {
        public void Write(string line) => lines.Add(line);
    }

    private sealed class FakeStream : ISpeakerStream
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

internal sealed class FakeTimeProvider(DateTimeOffset start) : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override DateTimeOffset GetUtcNow() => start + TimeSpan.FromTicks(_ticks);

    public override long GetTimestamp() => _ticks;

    public void Advance(TimeSpan by) => _ticks += by.Ticks;
}
