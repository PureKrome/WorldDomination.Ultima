namespace WorldDomination.Ultima.One.DomainTests.Gen.SaveSlotTests;

public sealed class ReadTests
{
    [Fact]
    public void Read_GivenAValidRecord_ShouldDecodeTheDosNameWithoutUsingOtherFields()
    {
        // Arrange.
        var record = new byte[SaveSlot.RecordSize];
        record[0] = (byte)'A';
        record[1] = 0x82;
        record[3] = (byte)'X';
        Array.Fill(record, (byte)0xff, 16, record.Length - 16);

        // Act.
        var slot = SaveSlot.Read(record);

        // Assert.
        slot.ShouldBe(new SaveSlot("Aé"));
    }

    [Theory]
    [InlineData(15, (byte)'A')]
    [InlineData(819, (byte)'A')]
    [InlineData(821, (byte)'A')]
    [InlineData(820, (byte)0)]
    [InlineData(820, (byte)10)]
    public void Read_GivenAMalformedSave_ShouldReturnAnUnselectableSlot(int size, byte firstByte)
    {
        // Arrange.
        var record = new byte[size];
        record[0] = firstByte;

        // Act.
        var slot = SaveSlot.Read(record);

        // Assert.
        slot.Name.ShouldBeNull();
        slot.Problem.ShouldNotBeNull();
    }

    [Fact]
    public void Read_GivenAMaximumName_ShouldRequireATerminatorInTheLastNameByte()
    {
        // Arrange.
        var record = new byte[SaveSlot.RecordSize];
        "ABCDEFGHIJKLMNO"u8.CopyTo(record);

        // Act.
        string? terminatedName = SaveSlot.Read(record).Name;
        record[15] = (byte)'P';
        string? unterminatedName = SaveSlot.Read(record).Name;

        // Assert.
        terminatedName.ShouldBe("ABCDEFGHIJKLMNO");
        unterminatedName.ShouldBeNull();
    }
}
