namespace WorldDomination.Ultima.One.DomainTests.Space.SpaceMessageLogTests;

public sealed class MarkPromptTests
{
    [Fact]
    public void MarkPrompt_GivenAPrintLineFollows_ShouldScrollTheMarkerWithItsRow()
    {
        // Arrange.
        var log = new SpaceMessageLog();

        // Act.
        log.MarkPrompt();
        log.PrintLine("one");
        log.PrintLine("two");

        // Assert.
        log.Markers.ShouldBe([false, true, false, false]);
        log.Lines.ShouldBe(["", "one", "two", ""]);
    }
}
