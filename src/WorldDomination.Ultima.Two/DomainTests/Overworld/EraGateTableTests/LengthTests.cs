namespace WorldDomination.Ultima.Two.DomainTests.Overworld.EraGateTableTests;

public sealed class LengthTests
{
    [Fact]
    public void Length_GivenTheTable_ShouldBeFortyBytes()
    {
        // Arrange, act and assert: 5 eras x 4 positions x (x, y).
        EraGateTable.Length.ShouldBe(EraGateTable.EraCount * EraGateTable.EraStride);
        EraGateTable.Length.ShouldBe(40);
    }
}
