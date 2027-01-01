using WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests;
using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSessionFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class SteerFlightTests
{
    [Fact]
    public void SteerFlight_GivenThrustWhileBerthedAndShieldsReachZero_ShouldPrintCrunchAndDrained()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), SpaceMessageFixture.Departure(fuel: 321, shields: 6).Departure);

        // Act.
        session.SteerFlight(3, atBerth: true);

        // Assert.
        session.Log.Lines.ShouldBe([SpaceTexts.SteerNames[3], SpaceTexts.Crunch, SpaceTexts.ShieldDrained, ""]);
        session.PendingReturn.ShouldNotBeNull();
    }

    [Fact]
    public void SteerFlight_GivenThrustWhileBerthedWithShields_ShouldPrintOnlyCrunch()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), SpaceMessageFixture.Departure(fuel: 321, shields: 100).Departure);

        // Act.
        session.SteerFlight(3, atBerth: true);

        // Assert.
        session.Log.Lines.ShouldBe(["", SpaceTexts.SteerNames[3], SpaceTexts.Crunch, ""]);
        session.Shields.ShouldBe((short)70);
        session.PendingReturn.ShouldBeNull();
    }

    [Fact]
    public void SteerFlight_GivenLessFuelThanTheThrustCost_ShouldTakeTheRemainingFuelButStillCoast()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), SpaceSessionFixture.Departure(Player(3, 654)));

        // Act.
        bool thrust = session.SteerFlight(3, atBerth: false);
        session.Flight.Advance();
        bool rotation = session.SteerFlight(2, atBerth: false);
        session.Flight.Advance();

        // Assert.
        thrust.ShouldBeTrue();
        rotation.ShouldBeFalse();
        session.Fuel.ShouldBe((short)0);
        (session.Flight.X, session.Flight.Y).ShouldBe((258, 90));
        session.Flight.ExhaustPolls.ShouldBe(8);
    }

    [Fact]
    public void SteerFlight_GivenThrustWhileBerthed_ShouldLoseShieldsBeforeFuel()
    {
        // Arrange.
        byte[] original = Player(321, 6);
        var departure = SpaceSessionFixture.Departure(original);
        var session = new SpaceSession(SpaceFlightFixture.Cga(), departure);
        byte[] expected = (byte[])original.Clone();
        ZeroVitals(expected);

        // Act.
        bool thrust = session.SteerFlight(3, atBerth: true);

        // Assert.
        thrust.ShouldBeFalse();
        session.Shields.ShouldBe((short)0);
        session.Fuel.ShouldBe((short)321);
        AssertReturn(session, departure, expected);
    }
}
