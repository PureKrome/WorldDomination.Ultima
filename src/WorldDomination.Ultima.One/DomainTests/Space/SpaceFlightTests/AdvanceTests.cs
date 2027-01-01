namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightTests;

public sealed class AdvanceTests
{
    [Fact]
    public void Advance_GivenThrustRotateAndReverse_ShouldMoveWithInertiaAndPollCountdown()
    {
        // Arrange.
        var flight = new SpaceFlight();

        // Act.
        flight.ApplySteering(SpaceCommand.Up);
        flight.Advance();
        int firstCountdown = flight.ExhaustPolls;
        flight.ApplySteering(SpaceCommand.Left);
        flight.Advance();
        int turnedCountdown = flight.ExhaustPolls;
        flight.ApplySteering(SpaceCommand.Down);
        flight.Advance();

        // Assert.
        firstCountdown.ShouldBe(9);
        turnedCountdown.ShouldBe(0);
        flight.Heading.ShouldBe(SpaceHeading.Down);
        (flight.VelocityX, flight.VelocityY).ShouldBe((-1, -1));
        (flight.X, flight.Y).ShouldBe((257, 89));
    }

    [Fact]
    public void Advance_GivenFlightPastTheEdges_ShouldDiscardTheOvershootOnBothAxes()
    {
        // Arrange.
        var flight = new SpaceFlight();
        for (int i = 0; i < 12; i++)
        {
            flight.ApplySteering(SpaceCommand.Down);
        }

        flight.ApplySteering(SpaceCommand.Left);
        for (int i = 0; i < 12; i++)
        {
            flight.ApplySteering(SpaceCommand.Up);
        }

        // Act.
        flight.Advance();
        flight.Advance();
        int wrappedX = flight.X;
        flight.Advance();
        flight.Advance();
        flight.Advance();

        // Assert.
        (flight.VelocityX, flight.VelocityY).ShouldBe((9, 9));
        wrappedX.ShouldBe(20);
        (flight.X, flight.Y).ShouldBe((47, 10));
    }
}
