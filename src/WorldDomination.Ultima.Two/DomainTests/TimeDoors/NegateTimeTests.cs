using WorldDomination.Ultima.Two.Domain.TimeDoors;
using WorldDomination.Ultima.Two.DomainTests.Space;

namespace WorldDomination.Ultima.Two.DomainTests.TimeDoors;

public sealed class NegateTimeTests
{
    [Fact]
    public void Run_WithoutACoin_RefusesWithTheEinsteinJoke()
    {
        // Arrange.
        var fixture = new SpaceFixture();

        // Act.
        var (text, used) = NegateTime.Run(fixture.State);

        // Assert.
        used.ShouldBeFalse();
        text.ShouldBe("NEGATE TIME HOW?\rYOU'RE NOT EINSTEIN");
        fixture.State.NegateTimeTimer.ShouldBe((byte)0);
    }

    [Fact]
    public void Run_WithACoin_UsesOneUpAndStartsTheTwentyTurnTimer()
    {
        // Arrange: BCD 10 coins.
        var fixture = new SpaceFixture();
        fixture.Record[SpaceFixture.StrangeCoin] = 0x10;

        // Act.
        var (text, used) = NegateTime.Run(fixture.State);

        // Assert.
        used.ShouldBeTrue();
        text.ShouldBe("NEGATE TIME\rYOU RUB A COIN...");
        fixture.Record[SpaceFixture.StrangeCoin].ShouldBe((byte)0x09);
        fixture.State.NegateTimeTimer.ShouldBe((byte)20);
    }

    [Fact]
    public void Run_WithACoin_StopsMonstersAndLeavesTheAttackFree()
    {
        // Arrange: 3c28 writes [26a], the countdown monster movement tests, not the attack block [26c].
        var fixture = new SpaceFixture();
        fixture.Record[SpaceFixture.StrangeCoin] = 0x01;

        // Act.
        NegateTime.Run(fixture.State);

        // Assert.
        fixture.State.NegateTimeTimer.ShouldBe((byte)20);
        fixture.State.AttackBlockTimer.ShouldBe((byte)0);
    }

    [Fact]
    public void EndTurn_CountsTheTimerDownToZero()
    {
        // Arrange.
        var fixture = new SpaceFixture();
        fixture.Record[SpaceFixture.StrangeCoin] = 0x01;
        NegateTime.Run(fixture.State);

        // Act.
        for (int i = 0; i < 20; i++)
        {
            fixture.State.EndTurn();
        }

        // Assert.
        fixture.State.NegateTimeTimer.ShouldBe((byte)0);
    }
}
