namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameClockTests;

public sealed class BiosTicksSinceTests
{
    [Fact]
    public void BiosTicksSince_GivenOneSecondHasPassed_ShouldBe18Ticks()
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
}
