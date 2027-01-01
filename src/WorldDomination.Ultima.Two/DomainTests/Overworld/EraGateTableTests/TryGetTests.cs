namespace WorldDomination.Ultima.Two.DomainTests.Overworld.EraGateTableTests;

public sealed class TryGetTests
{
    [Theory]
    [InlineData(0, 0, 0x1d, 0x38)]
    [InlineData(0, 6, 0x23, 0x38)]
    [InlineData(2, 4, 0x2a, 0x18)]
    [InlineData(4, 6, 0x08, 0x0b)]
    public void TryGet_GivenAValidIndex_ShouldReturnThePair(int era, int position, int x, int y)
    {
        // Arrange and act.
        bool found = EraGateTable.TryGet((byte)era, (byte)position, out byte actualX, out byte actualY);

        // Assert.
        found.ShouldBeTrue();
        actualX.ShouldBe((byte)x);
        actualY.ShouldBe((byte)y);
    }

    [Theory]
    [InlineData(4, 7)]
    [InlineData(5, 0)]
    [InlineData(0, 40)]
    public void TryGet_GivenAnIndexPastTheTable_ShouldBeRefused(int era, int position)
    {
        // Arrange and act.
        bool found = EraGateTable.TryGet((byte)era, (byte)position, out byte x, out byte y);

        // Assert.
        found.ShouldBeFalse();
        x.ShouldBe((byte)0);
        y.ShouldBe((byte)0);
    }
}
