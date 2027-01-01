namespace WorldDomination.Ultima.One.DomainTests.Mondain.MondainSessionTests;

/// <summary>The screen furniture MONDAIN draws: prompt markers, caps, cursor shapes and the flash.</summary>
public sealed class LogMarksTests
{
    [Fact]
    public void LogMarks_GivenANewEncounter_ShouldStartOnTheLastRowAndScrollWithTheText()
    {
        // Arrange.
        var encounter = MondainMessageFixture.Begin(new(4, 4), new(7, 7), 800);
        encounter.LogMarks.ShouldBe([false, false, false, true]);

        // Act. One command prints one line (the marker scrolls up) and the next pass draws a new marker.
        encounter.Pass();

        // Assert.
        encounter.LogMarks.ShouldBe([false, false, true, true]);
    }
}
