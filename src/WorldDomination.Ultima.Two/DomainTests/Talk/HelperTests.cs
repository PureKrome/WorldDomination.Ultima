using WorldDomination.Ultima.Two.Domain.Talk;

namespace WorldDomination.Ultima.Two.DomainTests.Talk;

public sealed class HelperTests
{
    private static readonly byte[] Block = [0, .. "ONE"u8, 0, .. "TWO"u8, 0, 0];

    [Theory]
    [InlineData(1, "ONE")]
    [InlineData(2, "TWO")]
    public void TlkText_NumberInsideTheBlock_ReturnsThatString(int number, string expected)
    {
        // Act.
        bool found = TlkText.TryGet(Block, number, out string text);

        // Assert.
        found.ShouldBeTrue();
        text.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(200)]
    public void TlkText_NumberZeroOrPastTheStrings_IsRefused(int number)
    {
        // Act.
        bool found = TlkText.TryGet(Block, number, out string text);

        // Assert.
        found.ShouldBeFalse();
        text.ShouldBeEmpty();
    }

    [Fact]
    public void TlkText_StringWithoutATerminatorInsideTheBlock_IsRefused()
    {
        // Arrange.
        byte[] block = [0, .. "NOEND"u8];

        // Act.
        bool found = TlkText.TryGet(block, 1, out _);

        // Assert.
        found.ShouldBeFalse();
    }

    [Fact]
    public void TlkText_CarriageReturnsAndHighBits_BecomeNewLinesAndPlainCharacters()
    {
        // Arrange.
        byte[] block = [0, (byte)'A', 0x0d, (byte)'B', 0x8d, (byte)('C' | 0x80), 0];

        // Act.
        TlkText.TryGet(block, 1, out string text);

        // Assert.
        text.ShouldBe("A\nB\nC");
    }

    [Theory]
    [InlineData(1, 0x00, 0x12)]
    [InlineData(4, 0x00, 0x52)]
    [InlineData(6, 0x01, 0x36)]
    public void ShopPrice_ByItem_IsFourTimesAFibonacciNumber(int item, int high, int low)
    {
        // Act: charisma + intelligence = 0x40 has 7 bits, so the count is item + 1.
        var price = ShopPrice.Of(item, 0x20, 0x20);

        // Assert.
        price.ShouldBe(((byte)high, (byte)low));
    }

    [Fact]
    public void ShopPrice_AttributeSumIsAddedAsPlainBinary()
    {
        // Act: 0x09 + 0x05 is 0x0e as a binary add (4 bits); decimal adjusting would give 0x14 (5 bits).
        var binary = ShopPrice.Of(1, 0x09, 0x05);

        // Assert: item 1 and 4 bits is a count of 5, 4 * Fib(7).
        binary.ShouldBe(((byte)0x00, (byte)0x52));
    }

    [Fact]
    public void Gold_TooLittle_IsRestored()
    {
        // Arrange.
        byte[] record = new byte[0x100];
        record[0x22] = 0x00;
        record[0x23] = 0x40;

        // Act.
        bool paid = Gold.TryPay(record, 0x00, 0x50);

        // Assert.
        paid.ShouldBeFalse();
        (record[0x22], record[0x23]).ShouldBe(((byte)0x00, (byte)0x40));
    }

    [Fact]
    public void Gold_Enough_BorrowsAcrossTheBytes()
    {
        // Arrange.
        byte[] record = new byte[0x100];
        record[0x22] = 0x02;
        record[0x23] = 0x10;

        // Act.
        bool paid = Gold.TryPay(record, 0x00, 0x50);

        // Assert.
        paid.ShouldBeTrue();
        (record[0x22], record[0x23]).ShouldBe(((byte)0x01, (byte)0x60));
    }

    [Fact]
    public void OriginalRandom_FollowsTheTapsOfRandomByte()
    {
        // Arrange: state [23f..244] = 0,1,2,3,4,5.
        var random = new OriginalRandom([0, 1, 2, 3, 4, 5]);

        // Act: first = [240] + [243] + [244] + 1 = 1 + 4 + 5 + 1 = 11; the new byte is stored before the shift, so the state is 11,11,1,2,3,4 and the next is 11 + 3 + 4 + 1 = 19.
        byte first = random.Next();
        byte second = random.Next();

        // Assert.
        first.ShouldBe((byte)11);
        second.ShouldBe((byte)19);
    }

    [Fact]
    public void BcdSum_DecimalAdjustsAndCarries()
    {
        // Act.
        byte result = BcdSum.Add(0x99, 0x01, carryIn: false, out bool carry);

        // Assert.
        result.ShouldBe((byte)0x00);
        carry.ShouldBeTrue();
    }
}
