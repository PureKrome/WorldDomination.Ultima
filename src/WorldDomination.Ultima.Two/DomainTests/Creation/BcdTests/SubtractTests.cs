using Bcd = WorldDomination.Ultima.Two.Domain.Creation.Bcd;

namespace WorldDomination.Ultima.Two.DomainTests.Creation.BcdTests;

public sealed class SubtractTests
{
    [Theory]
    [InlineData(0x90, 0x20, 0x70, false)]
    [InlineData(0x30, 0x15, 0x15, false)]
    [InlineData(0x20, 0x20, 0x00, false)]
    [InlineData(0x15, 0x20, 0x95, true)]
    [InlineData(0x10, 0x19, 0x91, true)]
    [InlineData(0x00, 0x10, 0x90, true)]
    public void Subtract_GivenTwoPackedBcdBytes_ShouldApplyDasAndReportTheBorrow(int a, int b, int expected, bool borrow)
    {
        // Arrange and act.
        byte difference = Bcd.Subtract((byte)a, (byte)b, out bool borrowed);

        // Assert.
        difference.ShouldBe((byte)expected);
        borrowed.ShouldBe(borrow);
    }
}
