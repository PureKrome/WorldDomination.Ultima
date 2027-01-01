using static WorldDomination.Ultima.Two.DomainTests.Space.SpaceFlightTests.SpaceFlightFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.SpaceFlightTests;

public sealed class IdleTests
{
    [Fact]
    public void Idle_GivenAFlightInProgress_ShouldReportTheLoopEachFrameBelongsTo()
    {
        // Arrange.
        var fixture = new SpaceFixture(fuel: 0x10);
        var frames = new List<(FlightLoop Loop, int Mode)>();
        var flight = SpaceFlight.Begin(fixture.State, SpaceFixture.Random(), f => frames.Add((f.Loop, f.Mode)));
        var arrival = frames.ToList();
        frames.Clear();

        // Act: one idle pass, then a hyperwarp back to Earth.
        flight.Idle();
        var idle = frames.ToList();
        frames.Clear();
        flight.Press(SpaceKey.Hyperwarp);
        flight.EnterDigit(6);
        flight.EnterDigit(6);
        flight.EnterDigit(6);

        // Assert: Engage for modes 0 and 1, Accelerate for 2 to 0x7e; a warp counts down from 0x80 to 3, then 64 passes of mode 2, before the next hyperwarp-in.
        arrival.ShouldAllBe(f => f.Loop == (f.Mode < 2 ? FlightLoop.Engage : FlightLoop.Accelerate));
        idle.ShouldBe([(FlightLoop.Waiting, 0x80)]);
        const int WarpPasses = 126 + 64;
        frames.Count.ShouldBe(WarpPasses + EngageFrames);
        frames.Take(WarpPasses).ShouldAllBe(f => f.Loop == FlightLoop.Warp);
        frames.Skip(WarpPasses).ShouldBe(arrival);
    }

    [Fact]
    public void Idle_GivenAPromptWaits_ShouldMoveTheStarsOnce()
    {
        // Arrange.
        var flight = SpaceFlight.Begin(new SpaceFixture().State, SpaceFixture.Random());
        int frames = flight.Frames;

        // Act.
        flight.Idle();

        // Assert.
        flight.Frames.ShouldBe(frames + 1);
    }
}
