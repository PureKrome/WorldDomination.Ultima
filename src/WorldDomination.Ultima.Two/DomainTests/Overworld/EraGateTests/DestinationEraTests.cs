namespace WorldDomination.Ultima.Two.DomainTests.Overworld.EraGateTests;

public sealed class DestinationEraTests
{
    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(2, 0, 2)]
    [InlineData(2, 1, 2)]
    [InlineData(2, 2, 1)]
    [InlineData(6, 4, 3)]
    [InlineData(6, 2, 4)]
    [InlineData(4, 1, 3)]
    [InlineData(4, 3, 2)]
    public void DestinationEra_GivenAPositionAndEra_ShouldNeverReturnTheCurrentEra(int position, int era, int expected)
    {
        // Arrange and act.
        byte target = EraGate.DestinationEra((byte)position, (byte)era);

        // Assert.
        target.ShouldBe((byte)expected);
        target.ShouldNotBe((byte)era);
    }
}
