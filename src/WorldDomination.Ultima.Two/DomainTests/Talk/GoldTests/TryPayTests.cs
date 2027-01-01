namespace WorldDomination.Ultima.Two.DomainTests.Talk.GoldTests;

public sealed class TryPayTests
{
    [Fact]
    public void TryPay_GivenTooLittleGold_ShouldRestoreTheGold()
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
    public void TryPay_GivenEnoughGold_ShouldBorrowAcrossTheBytes()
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
}
