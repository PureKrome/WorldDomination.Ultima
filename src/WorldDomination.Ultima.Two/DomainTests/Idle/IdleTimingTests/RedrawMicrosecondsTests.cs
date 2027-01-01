namespace WorldDomination.Ultima.Two.DomainTests.Idle.IdleTimingTests;

/// <summary>The times are worked out by hand: 256 polls of 20 instructions are 10,240 microseconds, and a redraw is 12,071 instructions plus 183 for each drawn cell, 2 microseconds each.</summary>
public sealed class RedrawMicrosecondsTests
{
    // The two screens measured in the recordings (docs/ultima2/exe/ULTIMAII-idle.md): 63 water cells took 60.8 ms a pass and 58 took 59.0 ms, both 3.0 ms more than counted.
    [Theory]
    [InlineData(0, 34_748)]
    [InlineData(58, 55_976)]
    [InlineData(63, 57_806)]
    [InlineData(199, 107_582)]
    public void RedrawMicroseconds_GivenWaterCells_ShouldBeThePollsAndTheRedraw(int water, double expected)
    {
        // Arrange.
        var speed = new GameSpeed();

        // Act.
        double actual = IdleTiming.PollMicroseconds(speed) + IdleTiming.RedrawMicroseconds(water + 1);

        // Assert.
        actual.ShouldBe(expected);
    }
}
