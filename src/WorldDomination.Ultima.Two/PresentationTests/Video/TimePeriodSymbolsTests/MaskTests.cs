namespace WorldDomination.Ultima.Two.PresentationTests.Video.TimePeriodSymbolsTests;

public sealed class MaskTests
{
    [Fact]
    public void Mask_GivenEachSymbolCode_ShouldBeFiveSymbolsOfEightRowsEachWithInkAndAllDifferent()
    {
        // Act.
        var masks = Enumerable.Range(1, 5).Select(code => TimePeriodSymbols.Mask((byte)code).ToArray()).ToList();

        // Assert.
        masks.ShouldAllBe(mask => mask.Length == 8 && mask.Any(row => row != 0));
        masks.Select(mask => Convert.ToHexString(mask)).Distinct().Count().ShouldBe(5);
        masks.ShouldAllBe(mask => mask.All(row => (row & 1) == 0)); // The last column is a gap, so symbol and name do not touch.
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(0x41)]
    public void Mask_GivenNotASymbolCode_ShouldBeEmpty(byte code)
    {
        TimePeriodSymbols.Mask(code).IsEmpty.ShouldBeTrue();
    }
}
