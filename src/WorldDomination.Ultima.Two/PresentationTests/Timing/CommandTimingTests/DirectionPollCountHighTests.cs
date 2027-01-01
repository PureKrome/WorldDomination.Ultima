namespace WorldDomination.Ultima.Two.PresentationTests.Timing.CommandTimingTests;

/// <summary>The waits of the flight and the touchdown, worked out by hand from the delay table (<c>06ed</c>).</summary>
public sealed class DirectionPollCountHighTests
{
    // One poll is 19 instructions of 2 microseconds, so one step of the high byte is 256 * 38 = 9728 microseconds.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(9_727, 0)]
    [InlineData(9_728, 1)]
    [InlineData(2_490_367, 255)]
    public void DirectionPollCountHigh_GivenTheEmptyPolls_ShouldBeTheirHighByte(double waited, int expected)
    {
        // Act and assert.
        CommandTiming.DirectionPollCountHigh(waited).ShouldBe((byte)expected);
    }
}
