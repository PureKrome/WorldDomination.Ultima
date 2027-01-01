namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests;

public sealed class EmptyTests
{
    [Fact]
    public void Empty_GivenTheEmptyRecord_ShouldHaveNoCharacter()
    {
        // Arrange and act.
        var record = PlayerRecord.Empty;

        // Assert.
        record.HasCharacter.ShouldBeFalse();
        record.Name.ShouldBeEmpty();
        record.ToBytes().Length.ShouldBe(PlayerRecord.RecordSize);
    }
}
