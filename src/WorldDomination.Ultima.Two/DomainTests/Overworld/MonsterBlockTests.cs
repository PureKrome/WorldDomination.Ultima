using WorldDomination.Ultima.Two.Domain.Overworld;

namespace WorldDomination.Ultima.Two.DomainTests.Overworld;

public sealed class MonsterBlockTests
{
    [Fact]
    public void Indexer_ArrayAndSlot_AddressesTheThirtyTwoByteArrays()
    {
        // Arrange.
        var bytes = new byte[MonsterBlock.Size];
        bytes[(2 * MonsterBlock.SlotCount) + 7] = 0x55;
        MonsterBlock.TryCreate(bytes, out var block);

        // Act.
        byte value = block![2, 7];
        block[3, 0] = 9;

        // Assert.
        value.ShouldBe((byte)0x55);
        block.ToBytes()[3 * MonsterBlock.SlotCount].ShouldBe((byte)9);
        MonsterBlock.ArrayCount.ShouldBe(8);
    }

    [Fact]
    public void TryCreate_TooShort_ReturnsFalse()
    {
        // Arrange and act.
        bool created = MonsterBlock.TryCreate(new byte[MonsterBlock.Size - 1], out var block);

        // Assert.
        created.ShouldBeFalse();
        block.ShouldBeNull();
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(0, 32)]
    [InlineData(-1, 0)]
    public void Indexer_OutOfRange_Throws(int array, int slot)
    {
        // Arrange.
        var block = MonsterBlock.Empty;

        // Act.
        var exception = Record.Exception(() => block[array, slot]);

        // Assert.
        exception.ShouldBeOfType<ArgumentOutOfRangeException>();
    }
}
