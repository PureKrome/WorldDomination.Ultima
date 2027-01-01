namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceMessageLogTests;

public sealed class SetColumnTests
{
    [Fact]
    public void SetColumn_GivenAColumnThenPrintLine_ShouldOverwriteFromThatColumn()
    {
        // Arrange.
        var log = new SpaceMessageLog();
        log.Print("abcdef");

        // Act.
        log.SetColumn(3);
        log.PrintLine("XY");

        // Assert.
        log.Lines.ShouldBe(["", "", "abXYef", ""]);
        log.Last.ShouldBe("abXYef");
    }
}
