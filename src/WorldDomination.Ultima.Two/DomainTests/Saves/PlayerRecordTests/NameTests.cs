namespace WorldDomination.Ultima.Two.DomainTests.Saves.PlayerRecordTests;

public sealed class NameTests
{
    [Fact]
    public void Name_GivenTwelveCharactersWithoutANul_ShouldNotBeCutShort()
    {
        // Arrange.
        var bytes = new byte[PlayerRecord.RecordSize];
        Encoding.ASCII.GetBytes("ABCDEFGHIJKL").CopyTo(bytes, 0);
        bytes[PlayerRecord.NameLength] = (byte)'X';

        // Act.
        PlayerRecord.TryRead(bytes, out var record);

        // Assert.
        record.ShouldNotBeNull().Name.ShouldBe("ABCDEFGHIJKL");
    }
}
