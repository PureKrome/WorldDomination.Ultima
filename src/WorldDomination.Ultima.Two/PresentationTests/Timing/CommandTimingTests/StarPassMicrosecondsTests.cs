using static WorldDomination.Ultima.Two.PresentationTests.Timing.CommandTimingTests.CommandTimingFixture;

namespace WorldDomination.Ultima.Two.PresentationTests.Timing.CommandTimingTests;

/// <summary>The waits of the flight and the touchdown, worked out by hand from the delay table (<c>06ed</c>).</summary>
public sealed class StarPassMicrosecondsTests
{
    // The slowest speed Ctrl+Left reaches from the start is 0x38ff, so each word is 12917 * base / 1674: offset 0x14 gives 3703 rounds, 0x16 2469, 0x18 4444,
    // 0x1a 3950 and 0x1c 15802. A pass is (8000 + 32 * mode + 28 * rounds) instructions of 2 microseconds.
    [Theory]
    [InlineData(FlightLoop.Engage, 0x00, 154_264)]
    [InlineData(FlightLoop.Accelerate, 0x02, 264_992)]
    [InlineData(FlightLoop.Warp, 0x80, 245_392)]
    [InlineData(FlightLoop.Waiting, 0x80, 231_560)]
    public void StarPassMicroseconds_GivenTheSlowestSpeed_ShouldAddTheDelayOfItsLoop(FlightLoop loop, int mode, double expected)
    {
        // Arrange.
        var speed = Slowest();

        // Act.
        double actual = CommandTiming.StarPassMicroseconds(speed, loop, mode);

        // Assert.
        actual.ShouldBe(expected);
    }
}
