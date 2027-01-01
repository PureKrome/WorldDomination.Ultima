namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests;

public sealed class RecordSizeTests
{
    [Fact]
    public void RecordSize_GivenTheFaithfulSizes_ShouldMatchTheOriginal()
    {
        // Arrange and act and assert.
        PlayerRecord.RecordSize.ShouldBe(0x100);
        PlayerRecord.FileSize.ShouldBe(0x180);
        PlayerRecord.NameLength.ShouldBe(12);
    }
}
