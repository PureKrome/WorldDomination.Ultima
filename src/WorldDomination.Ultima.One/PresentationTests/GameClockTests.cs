using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

public sealed class GameClockTests
{
    [Fact]
    public void BiosTicksSince_OneSecond_Is18Ticks()
    {
        // Arrange. The PIT runs at 1,193,182 Hz and the BIOS counts every 65,536 of them: 18.2 a second.
        var time = new FakeTime();
        var clock = new GameClock(time);
        long start = clock.Timestamp;

        // Act.
        time.Advance(TimeSpan.FromSeconds(1));

        // Assert.
        clock.BiosTicksSince(start).ShouldBe(18);
        clock.Elapsed(start).ShouldBe(TimeSpan.FromSeconds(1));
        clock.Frequency.ShouldBe(1_000_000);
    }

    [Fact]
    public void Pause_FreezesTheTimestamp_AndResumeDoesNotCountThePausedTime()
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
