namespace WorldDomination.Ultima.One.DomainTests.Saves.PlayerRecordTests;

public sealed class ConstructorTests
{
    [Fact]
    public void Constructor_GivenAnOpaqueRecord_ShouldRoundTripEveryByteWithoutAliasing()
    {
        // Arrange.
        byte[] original = new byte[820];
        for (int i = 0; i < original.Length; i++)
        {
            original[i] = unchecked((byte)(0x81 + i * 31));
        }

        byte[] input = original.ToArray();

        // Act.
        var record = new PlayerRecord(input);
        input.AsSpan().Clear();
        var reloaded = new PlayerRecord(record.Bytes.ToArray());
        byte[] reloadedBytes = reloaded.Bytes.ToArray();

        // Assert.
        reloadedBytes.ShouldBe(original);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(819)]
    [InlineData(821)]
    public void Constructor_GivenTheWrongLength_ShouldRejectTheRecord(int length)
    {
        // Arrange.
        var bytes = new byte[length];

        // Act.
        var exception = Record.Exception(() => new PlayerRecord(bytes));

        // Assert.
        exception.ShouldBeOfType<ArgumentException>().ParamName.ShouldBe("bytes");
    }
}
