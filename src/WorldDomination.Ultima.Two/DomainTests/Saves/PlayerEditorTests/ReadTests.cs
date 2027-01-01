using WorldDomination.Ultima.Two.Domain.Saves;
using static WorldDomination.Ultima.Two.DomainTests.Saves.PlayerEditorTests.PlayerEditorFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerEditorTests;

/// <summary>The launcher's Ultima II character editor: the field table, BCD reads and writes, the name and the checks (docs/ultima2/formats.md, "Player record").</summary>
public sealed class ReadTests
{
    [Fact]
    public void Read_GivenATwoByteBcdField_ShouldReadTheHighByteFirst()
    {
        // Arrange and act and assert.
        PlayerEditor.Read(Record(), PlayerFields.Find("hp")!).ShouldBe(437);
        PlayerEditor.Read(Record(), PlayerFields.Find("food")!).ShouldBe(1234);
        PlayerEditor.Read(Record(), PlayerFields.Find("gold")!).ShouldBe(400);
        PlayerEditor.Read(Record(), PlayerFields.Find("strength")!).ShouldBe(25);
        PlayerEditor.Read(Record(), PlayerFields.Find("sex")!).ShouldBe(0);
    }

    [Fact]
    public void Read_GivenAnInvalidBcdDigit_ShouldCountItAsNine()
    {
        // Arrange.
        var record = Record();
        record[0x15] = 0xfa;

        // Act and assert.
        PlayerEditor.Read(record, PlayerFields.Find("strength")!).ShouldBe(99);
    }
}
