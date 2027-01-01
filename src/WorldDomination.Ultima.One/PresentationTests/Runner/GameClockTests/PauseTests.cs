namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameClockTests;

public sealed class PauseTests
{
    [Fact]
    public void Pause_GivenTheClockIsPausedThenResumed_ShouldFreezeTheTimestampAndNotCountThePausedTime()
    {
        // Arrange.
        var time = new FakeTime();
        var clock = new GameClock(time);
        long start = clock.Timestamp;
        time.Advance(TimeSpan.FromSeconds(1));

        // Act.
        clock.Pause();
        clock.Pause();
        time.Advance(TimeSpan.FromHours(1));
        var whilePaused = clock.Elapsed(start);
        clock.Resume();
        clock.Resume();
        var afterResume = clock.Elapsed(start);
        time.Advance(TimeSpan.FromSeconds(2));

        // Assert.
        clock.IsPaused.ShouldBeFalse();
        whilePaused.ShouldBe(TimeSpan.FromSeconds(1));
        afterResume.ShouldBe(TimeSpan.FromSeconds(1));
        clock.Elapsed(start).ShouldBe(TimeSpan.FromSeconds(3));
        clock.Time.ShouldBeSameAs(time);
    }
}
