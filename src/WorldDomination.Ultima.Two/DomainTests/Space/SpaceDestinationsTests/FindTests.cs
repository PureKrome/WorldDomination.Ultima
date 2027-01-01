namespace WorldDomination.Ultima.Two.DomainTests.Space.SpaceDestinationsTests;

public sealed class FindTests
{
    [Fact]
    public void Find_GivenNoMatch_ShouldReturnNull()
    {
        // Act and assert.
        SpaceDestinations.Find(0, 0, 0).ShouldBeNull();
        SpaceDestinations.Find(4, 4, 4).ShouldBeNull();
    }
}
