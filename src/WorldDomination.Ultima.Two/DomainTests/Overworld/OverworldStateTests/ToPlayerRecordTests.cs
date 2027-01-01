namespace WorldDomination.Ultima.Two.DomainTests.Overworld.OverworldStateTests;

public sealed class ToPlayerRecordTests
{
    [Fact]
    public void ToPlayerRecord_GivenAStartedState_ShouldRoundTripTheRecordBytes()
    {
        // Arrange.
        var fixture = new WorldFixture();
        fixture.AddMapSet(2, 0);
        var state = fixture.Start(x: 11, y: 12);

        // Act.
        var record = state.ToPlayerRecord();

        // Assert.
        record.ToBytes()[PlayerOffsets.SavedX].ShouldBe((byte)11);
        record.Name.ShouldBe("A");
    }
}
