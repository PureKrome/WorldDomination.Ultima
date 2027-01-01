using static WorldDomination.Ultima.Two.DomainTests.FinalFight.MinaxDeathTests.MinaxDeathFixture;

namespace WorldDomination.Ultima.Two.DomainTests.FinalFight.MinaxDeathTests;

public sealed class TakeTextTests
{
    [Fact]
    public void TakeText_GivenTheEnding_ShouldHaveAllThreeParts()
    {
        // Arrange.
        var fixture = WithEndingMap();

        // Act.
        var death = MinaxDeath.Run(fixture.State, new FixedRandom());

        // Assert.
        death.TakeText().ShouldBe(
            "\r\r     MINAX IS DEAD!!\rALL HER WORKS SHALL DIE!\r"
            + "\rYOU FEEL A STRANGE FORCE!"
            + "\r\rYOU HAVE SAVED THE UNIVERSE,\rAND COMPLETED ULTIMA ][! SEEK\rNOW TO CONQUER WICKED EXODUS,\rFOUND IN ULTIMA ]I[-D ]II[-P!");
        death.TakeText().ShouldBeEmpty();
    }
}
