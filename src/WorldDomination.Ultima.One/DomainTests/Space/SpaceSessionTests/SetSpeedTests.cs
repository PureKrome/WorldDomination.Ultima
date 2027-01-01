using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSessionFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class SetSpeedTests
{
    [Fact]
    public void SetSpeed_GivenTheFrontView_ShouldChargeFourFuelPerAbsoluteStep()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(Player(20, 654)));

        // Act.
        bool rear = session.SetSpeed(2);
        session.FrontView = true;
        bool invalid = session.SetSpeed(9);
        bool slower = session.SetSpeed(2);
        bool tooExpensive = session.SetSpeed(6);
        bool faster = session.SetSpeed(4);

        // Assert.
        rear.ShouldBeFalse();
        invalid.ShouldBeFalse();
        faster.ShouldBeTrue();
        tooExpensive.ShouldBeFalse();
        slower.ShouldBeTrue();
        session.Speed.ShouldBe(4);
        session.Fuel.ShouldBe((short)0);
    }
}
