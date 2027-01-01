namespace WorldDomination.Ultima.Two.DomainTests.Idle.IdleTimingTests;

/// <summary>The times are worked out by hand: 256 polls of 20 instructions are 10,240 microseconds, and a redraw is 12,071 instructions plus 183 for each drawn cell, 2 microseconds each.</summary>
public sealed class PollMicrosecondsTests
{
    // The slowest speed 0x38ff gives word 0 of the delay table 12917 * 6 / 1674 = 46 rounds of 28 instructions.
    [Fact]
    public void PollMicroseconds_GivenTheSlowestSpeed_ShouldAddTheDelayToEveryPoll()
    {
        // Arrange.
        var speed = new GameSpeed();
        speed.Reset();
        while (speed.Slower())
        {
        }

        // Act.
        double actual = IdleTiming.PollMicroseconds(speed);

        // Assert.
        actual.ShouldBe(256 * (20 + (28 * 46)) * 2);
    }
}
