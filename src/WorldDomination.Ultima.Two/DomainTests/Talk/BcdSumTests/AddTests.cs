namespace WorldDomination.Ultima.Two.DomainTests.Talk.BcdSumTests;

public sealed class AddTests
{
    [Fact]
    public void Add_GivenBcdBytes_ShouldDecimalAdjustAndCarry()
    {
        // Act.
        byte result = BcdSum.Add(0x99, 0x01, carryIn: false, out bool carry);

        // Assert.
        result.ShouldBe((byte)0x00);
        carry.ShouldBeTrue();
    }
}
