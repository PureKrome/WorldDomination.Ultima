using static WorldDomination.Ultima.Two.DomainTests.Space.LandingWalkTests.LandingWalkFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Space.LandingWalkTests;

public sealed class TickTests
{
    [Fact]
    public void Tick_GivenYIsAMultipleOfEight_ShouldMoveYByTwoAndX()
    {
        // Arrange.
        var (fixture, walk) = LandOnPlanet(3);
        var positions = new List<(byte X, byte Y)>();

        // Act.
        for (int i = 0; i < 5; i++)
        {
            walk.Tick();
            positions.Add((fixture.State.X, fixture.State.Y));
        }

        // Assert: y 2, 4, 6, 8 (x steps), 10.
        positions.ShouldBe([((byte)0, (byte)2), (0, 4), (0, 6), (1, 8), (1, 10)]);
    }

    [Fact]
    public void Tick_GivenTheEdge_ShouldWrapAtSixtyFour()
    {
        // Arrange.
        var (fixture, walk) = LandOnPlanet(3);
        fixture.State.X = 63;
        fixture.State.Y = 62;

        // Act.
        walk.Tick();

        // Assert: y wraps to 0, a multiple of 8, so x wraps too.
        fixture.State.Y.ShouldBe((byte)0);
        fixture.State.X.ShouldBe((byte)0);
    }
}
