using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class ResolveCollisionTests
{
    [Fact]
    public void ResolveCollision_GivenNearTheFirstFeature_ShouldMeltAndShowHpAndFoodAsZero()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure().Departure) { Sector = new((140, 70), (200, 100)) };
        session.Flight.SetPose(150, 80, SpaceHeading.Left);

        // Act.
        session.ResolveCollision((0, 0));

        // Assert.
        session.Log.Lines[^2].ShouldBe(SpaceTexts.StarMelt);
        session.PendingReturn.ShouldNotBeNull();
        session.FatalReadout.ShouldBe(new(new("   0", true), new("   0", true)));
    }

    [Fact]
    public void ResolveCollision_GivenAnOrdinaryCollision_ShouldPrintCrunchDamageAndBounce()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(shields: 400).Departure) { Sector = new((140, 70), (200, 100)) };
        session.Flight.SetPose(250, 20, SpaceHeading.Left);
        session.SteerFlight(3, atBerth: false);

        // Act.
        session.ResolveCollision((0, 0));

        // Assert.
        session.Log.Lines[^2].ShouldBe(SpaceTexts.Crunch);
        session.Shields.ShouldBe((short)(400 - 105));
        session.Flight.VelocityX.ShouldBe(1);
        session.PendingReturn.ShouldBeNull();
    }
}
