namespace WorldDomination.Ultima.Two.DomainTests.Talk.ShopPriceTests;

public sealed class OfTests
{
    [Theory]
    [InlineData(1, 0x00, 0x12)]
    [InlineData(4, 0x00, 0x52)]
    [InlineData(6, 0x01, 0x36)]
    public void Of_GivenAnItem_ShouldBeFourTimesAFibonacciNumber(int item, int high, int low)
    {
        // Act: charisma + intelligence = 0x40 has 7 bits, so the count is item + 1.
        var price = ShopPrice.Of(item, 0x20, 0x20);

        // Assert.
        price.ShouldBe(((byte)high, (byte)low));
    }

    [Fact]
    public void Of_GivenAnAttributeSum_ShouldAddItAsPlainBinary()
    {
        // Act: 0x09 + 0x05 is 0x0e as a binary add (4 bits); decimal adjusting would give 0x14 (5 bits).
        var binary = ShopPrice.Of(1, 0x09, 0x05);

        // Assert: item 1 and 4 bits is a count of 5, 4 * Fib(7).
        binary.ShouldBe(((byte)0x00, (byte)0x52));
    }
}
