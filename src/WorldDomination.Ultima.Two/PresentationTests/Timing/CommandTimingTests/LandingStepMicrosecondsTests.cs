using static WorldDomination.Ultima.Two.PresentationTests.Timing.CommandTimingTests.CommandTimingFixture;

namespace WorldDomination.Ultima.Two.PresentationTests.Timing.CommandTimingTests;

/// <summary>The waits of the flight and the touchdown, worked out by hand from the delay table (<c>06ed</c>).</summary>
public sealed class LandingStepMicrosecondsTests
{
    [Fact]
    public void LandingStepMicroseconds_GivenTheSlowestSpeed_ShouldAddItsDelay()
    {
        // Arrange.
        var speed = Slowest();

        // Act.
        double actual = CommandTiming.LandingStepMicroseconds(speed);

        // Assert: (11000 + 28 * 15802) * 2.
        actual.ShouldBe(906_912);
    }
}
