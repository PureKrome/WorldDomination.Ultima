using WorldDomination.Ultima.Two.Domain.Boot;
using WorldDomination.Ultima.Two.Presentation;

namespace WorldDomination.Ultima.Two.PresentationTests;

/// <summary>The length of a round of the plane's flight, worked out by hand from the instruction counts.</summary>
public sealed class PlaneFlightTimingTests
{
    // At the start speed every delay word is 0. The sound is 6463 instructions (docs/ultima2/exe/ULTIMAII-sound.md), or 3 when it is off.
    [Theory]
    [InlineData(false, 1, 36_286)] // (11500 + 180 + 6463) * 2
    [InlineData(true, 1, 23_366)] // (11500 + 180 + 3) * 2
    [InlineData(false, 200, 107_926)] // (11500 + 36000 + 6463) * 2
    public void RoundMicroseconds_AtTheStartSpeed_AddsTheDrawnCellsAndTheSound(bool soundOff, int drawnCells, double expected)
    {
        // Arrange.
        var speed = new GameSpeed();
        speed.Reset();

        // Act.
        double actual = PlaneFlightTiming.RoundMicroseconds(speed, soundOff, drawnCells);

        // Assert.
        actual.ShouldBe(expected);
    }

    [Fact]
    public void RoundMicroseconds_AtASlowerSpeed_AddsTheDelayLoop()
    {
        // Arrange.
        var speed = new GameSpeed();
        speed.Reset();
        while (speed.Slower())
        {
        }

        // Act.
        double actual = PlaneFlightTiming.RoundMicroseconds(speed, soundOff: true, drawnCells: 1);

        // Assert.
        actual.ShouldBe((11_683 + (28.0 * speed.DelayRounds(2))) * 2);
        speed.DelayRounds(2).ShouldBeGreaterThan(0);
    }
}
