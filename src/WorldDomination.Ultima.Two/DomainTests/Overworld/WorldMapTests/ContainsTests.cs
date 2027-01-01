namespace WorldDomination.Ultima.Two.DomainTests.Overworld.WorldMapTests;

public sealed class ContainsTests
{
    [Fact]
    public void Contains_GivenXAboveSixtyThree_ShouldAddressTheNextRowLikeTheOriginal()
    {
        // Arrange, act and assert: (64, 0) is byte 64, which is cell (0, 1); only offsets past 0xfff are outside.
        WorldMap.Contains(64, 0).ShouldBeTrue();
        WorldMap.Contains(63, 63).ShouldBeTrue();
        WorldMap.Contains(0, 64).ShouldBeFalse();
        WorldMap.Contains(255, 255).ShouldBeFalse();
    }
}
