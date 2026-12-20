using WorldDomination.Ultima.Two.Domain.Space;

namespace WorldDomination.Ultima.Two.DomainTests.Space;

public sealed class SpaceDestinationsTests
{
    [Theory]
    [InlineData(0, 6, 6, 6, "EARTH.")]
    [InlineData(1, 5, 4, 5, "MERCURY.")]
    [InlineData(2, 3, 3, 4, "VENUS.")]
    [InlineData(3, 6, 2, 3, "MARS.")]
    [InlineData(4, 1, 3, 4, "JUPITER.")]
    [InlineData(5, 2, 8, 5, "SATURN.")]
    [InlineData(6, 9, 4, 6, "URANUS.")]
    [InlineData(7, 4, 0, 5, "NEPTUNE.")]
    [InlineData(8, 0, 1, 4, "PLUTO.")]
    [InlineData(9, 9, 9, 9, "X.")]
    public void Coordinates_EachDestination_MatchTheThreeTables(int index, byte x, byte y, byte z, string name)
    {
        // Act.
        var coordinates = SpaceDestinations.Coordinates(index);

        // Assert.
        coordinates.ShouldBe((x, y, z));
        SpaceDestinations.Name(index).ShouldBe(name);
        SpaceDestinations.Find(x, y, z).ShouldBe((byte)index);
    }

    [Fact]
    public void Find_NoMatch_ReturnsNull()
    {
        // Act and assert.
        SpaceDestinations.Find(0, 0, 0).ShouldBeNull();
        SpaceDestinations.Find(4, 4, 4).ShouldBeNull();
    }

    [Fact]
    public void Coordinates_PastTheTable_AreRefused()
    {
        // Act and assert: the original would read the next bytes of the EXE here.
        Should.Throw<ArgumentOutOfRangeException>(() => SpaceDestinations.Coordinates(SpaceDestinations.Count));
        Should.Throw<ArgumentOutOfRangeException>(() => SpaceDestinations.Name(-1));
    }
}
