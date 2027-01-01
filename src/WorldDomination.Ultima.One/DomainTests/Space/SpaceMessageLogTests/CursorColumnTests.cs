namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceMessageLogTests;

public sealed class CursorColumnTests
{
    [Fact]
    public void CursorColumn_GivenInlineText_ShouldFollowItAndReturnToColumnOneOnPrintLine()
    {
        // Arrange.
        var log = new SpaceMessageLog();

        // Act.
        log.Print("abc");
        int inline = log.CursorColumn;
        log.PrintLine("d");

        // Assert.
        inline.ShouldBe(4);
        log.CursorColumn.ShouldBe(1);
    }
}
