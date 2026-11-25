namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>A time source that moves only when the test says so, at a 1 MHz timestamp frequency.</summary>
internal sealed class FakeTime : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => 1_000_000;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override long GetTimestamp() => _ticks;

    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch + TimeSpan.FromTicks(_ticks * 10);

    internal void Advance(TimeSpan span) => _ticks += (long)(span.TotalSeconds * TimestampFrequency);
}
