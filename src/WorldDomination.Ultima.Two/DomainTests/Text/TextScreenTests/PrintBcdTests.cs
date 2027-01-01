namespace WorldDomination.Ultima.Two.DomainTests.Text.TextScreenTests;

public sealed class PrintBcdTests
{
    [Fact]
    public void PrintBcd_GivenAByte_ShouldWriteTwoDigits()
    {
        // Arrange.
        var screen = new TextScreen();

        // Act.
        screen.PrintBcd(0x90);

        // Assert.
        screen.RowText(0).ShouldStartWith("90 ");
        screen.Column.ShouldBe(2);
    }
}
