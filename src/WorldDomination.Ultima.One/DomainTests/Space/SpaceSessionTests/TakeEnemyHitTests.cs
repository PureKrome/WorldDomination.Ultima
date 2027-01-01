using static WorldDomination.Ultima.One.DomainTests.Space.SpaceFlightSessionTests.SpaceMessageFixture;

namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceSessionTests;

public sealed class TakeEnemyHitTests
{
    [Theory]
    [InlineData(654, false)]
    [InlineData(321, true)]
    public void TakeEnemyHit_GivenAnEnemyHit_ShouldPrintHitThenDrainedOnlyWhenShieldsAreGone(short shields, bool fatal)
    {
        // Arrange.
        var session = new SpaceSession(SpaceFlightFixture.Cga(), Departure(shields: shields).Departure);

        // Act.
        session.TakeEnemyHit();

        // Assert.
        session.Log.Lines[^2].ShouldBe(fatal ? SpaceTexts.ShieldDrained : SpaceTexts.YouveBeenHit);
        session.Log.Lines.ShouldContain(SpaceTexts.YouveBeenHit);
        (session.PendingReturn is not null).ShouldBe(fatal);
    }
}
