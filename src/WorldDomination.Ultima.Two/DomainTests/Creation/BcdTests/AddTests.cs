using Bcd = WorldDomination.Ultima.Two.Domain.Creation.Bcd;

namespace WorldDomination.Ultima.Two.DomainTests.Creation.BcdTests;

public sealed class AddTests
{
    [Theory]
    [InlineData(0x15, 0x05, 0x20)]
    [InlineData(0x09, 0x01, 0x10)]
    [InlineData(0x95, 0x10, 0x05)]
    [InlineData(0x99, 0x01, 0x00)]
    [InlineData(0x90, 0x15, 0x05)]
    [InlineData(0x00, 0x00, 0x00)]
    public void Add_GivenTwoPackedBcdBytes_ShouldApplyDaaAndDropTheCarry(int a, int b, int expected)
    {
        // Arrange and act.
        byte sum = Bcd.Add((byte)a, (byte)b);

        // Assert.
        sum.ShouldBe((byte)expected);
    }
}
