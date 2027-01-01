using static WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests.SpaceSoundFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class TakeSoundsTests
{
    [Fact]
    public void TakeSounds_GivenACollision_ShouldRequestCrunchOnlyWhileTheSoundFlagIsOn()
    {
        // Arrange.
        var on = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1));
        var off = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 0));

        // Act.
        on.ResolveCollision((0, 0));
        off.ResolveCollision((0, 0));

        // Assert.
        on.TakeSounds().ShouldBe([Crunch]);
        on.TakeSounds().ShouldBeEmpty();
        off.TakeSounds().ShouldBeEmpty();
    }

    [Fact]
    public void TakeSounds_GivenAToggledNoise_ShouldFollowTheRecordFlag()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1));

        // Act.
        session.ToggleSound();
        session.ResolveCollision((0, 0));
        session.ToggleSound();
        session.ResolveCollision((0, 0));

        // Assert.
        session.TakeSounds().ShouldBe([Crunch]);
    }

    [Fact]
    public void TakeSounds_GivenAShotThatHits_ShouldRequestHitBeforeTheMessage()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1)) { FrontView = true, Enemies = 2 };

        // Act.
        _ = session.Fire(5, 5, new SpaceHitBox(3, 5, 21, 17));

        // Assert.
        session.TakeSounds().ShouldBe([Hit]);
    }

    [Fact]
    public void TakeSounds_GivenAnEnemyHit_ShouldRequestHit()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1));

        // Act.
        session.TakeEnemyHit();

        // Assert.
        session.TakeSounds().ShouldBe([Hit]);
    }

    [Fact]
    public void TakeSounds_GivenSteeringIntoABerth_ShouldRequestCrunch()
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(sound: 1));

        // Act.
        _ = session.SteerFlight(3, atBerth: true);

        // Assert.
        session.TakeSounds().ShouldBe([Crunch]);
    }
}
