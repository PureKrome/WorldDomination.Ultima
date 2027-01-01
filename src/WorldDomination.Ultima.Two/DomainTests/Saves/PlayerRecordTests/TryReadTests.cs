using static WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests.PlayerRecordFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests;

public sealed class TryReadTests
{
    [Fact]
    public void TryRead_GivenAFullFile_ShouldReadTheNameAndOnlyTheFirst0x100Bytes()
    {
        // Arrange.
        var file = File384("HERO");

        // Act.
        bool read = PlayerRecord.TryRead(file, out var record);

        // Assert.
        read.ShouldBeTrue();
        record.ShouldNotBeNull().HasCharacter.ShouldBeTrue();
        record.Name.ShouldBe("HERO");
        record.ToBytes().ShouldBe(file[..PlayerRecord.RecordSize]);
    }

    [Fact]
    public void TryRead_GivenAShortFile_ShouldFail()
    {
        // Arrange and act.
        bool read = PlayerRecord.TryRead(new byte[PlayerRecord.RecordSize - 1], out var record);

        // Assert.
        read.ShouldBeFalse();
        record.ShouldBeNull();
    }
}
