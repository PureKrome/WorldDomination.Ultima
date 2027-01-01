using static WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests.PlayerRecordFixture;

namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests;

public sealed class ToBytesTests
{
    [Fact]
    public void ToBytes_GivenARecord_ShouldReturnACopy()
    {
        // Arrange.
        PlayerRecord.TryRead(File384("A"), out var record);

        // Act.
        record!.ToBytes()[0] = 0;

        // Assert.
        record.HasCharacter.ShouldBeTrue();
    }
}
