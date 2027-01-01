namespace WorldDomination.Ultima.Two.DomainTests.Space.StarFieldTests;

public sealed class InitializeTests
{
    [Fact]
    public void Initialize_GivenAFreshField_ShouldPlaceStarsFromHighToLowTakingXThenY()
    {
        // Arrange.
        var stars = new StarField();

        // Act.
        stars.Initialize();

        // Assert: star 63 takes the first two draws, y masked to 0x7f.
        stars.X(63).ShouldBe((byte)0xab);
        stars.Y(63).ShouldBe((byte)(0xef & 0x7f));
        stars.X(62).ShouldBe((byte)0xa3);
        stars.Y(62).ShouldBe((byte)(0x9b & 0x7f));
    }
}
