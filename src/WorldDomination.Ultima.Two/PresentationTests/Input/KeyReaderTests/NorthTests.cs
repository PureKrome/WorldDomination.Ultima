namespace WorldDomination.Ultima.Two.PresentationTests.Input.KeyReaderTests;

public sealed class NorthTests
{
    [Fact]
    public void North_GivenTheArrowCodes_ShouldBeTheInitialValuesOfTheDirectionVariables()
    {
        // Assert: DS:026e-0271 hold 0e 19 05 17.
        new[] { KeyReader.North, KeyReader.South, KeyReader.East, KeyReader.West }.ShouldBe(new byte[] { 0x0e, 0x19, 0x05, 0x17 });
    }
}
