using static WorldDomination.Ultima.Two.DomainTests.FinalFight.MinaxDeathTests.MinaxDeathFixture;

namespace WorldDomination.Ultima.Two.DomainTests.FinalFight.MinaxDeathTests;

public sealed class ScrollStepTests
{
    [Fact]
    public void ScrollStep_GivenEachStep_ShouldMoveYEveryStepAndXEveryFourth()
    {
        // Arrange.
        var fixture = WithEndingMap();
        var death = MinaxDeath.Run(fixture.State, new FixedRandom());
        var positions = new List<(byte X, byte Y)>();

        // Act.
        for (int i = 0; i < 5; i++)
        {
            death.ScrollStep();
            positions.Add((fixture.State.X, fixture.State.Y));
        }

        // Assert: y 1, 2, 3, 4 (x steps), 5.
        positions.ShouldBe([((byte)0, (byte)1), (0, 2), (0, 3), (1, 4), (1, 5)]);
    }

    [Fact]
    public void ScrollStep_GivenSixtyFour_ShouldWrap()
    {
        // Arrange.
        var fixture = WithEndingMap();
        var death = MinaxDeath.Run(fixture.State, new FixedRandom());
        fixture.State.X = 63;
        fixture.State.Y = 63;

        // Act.
        death.ScrollStep();

        // Assert.
        fixture.State.Y.ShouldBe((byte)0);
        fixture.State.X.ShouldBe((byte)0);
    }
}
