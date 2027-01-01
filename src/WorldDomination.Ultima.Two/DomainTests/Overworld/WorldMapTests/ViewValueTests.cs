namespace WorldDomination.Ultima.Two.DomainTests.Overworld.WorldMapTests;

public sealed class ViewValueTests
{
    [Theory]
    [InlineData(0x00, 0x00)]
    [InlineData(0x08, 0x04)]
    [InlineData(0x14, 0x0a)]
    [InlineData(0xc0, 0x60)]
    [InlineData(0xff, 0x7e)]
    public void ViewValue_GivenATile_ShouldShiftRightOnceAndMaskToEven(int tile, int expected)
    {
        // Arrange, act and assert.
        WorldMap.ViewValue((byte)tile).ShouldBe((byte)expected);
    }
}
