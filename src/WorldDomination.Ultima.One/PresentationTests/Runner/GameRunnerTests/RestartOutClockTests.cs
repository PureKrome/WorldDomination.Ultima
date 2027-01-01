namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

public sealed class RestartOutClockTests : GameRunnerTestsBase
{
    [Fact]
    public void RestartOutClock_GivenTicksHaveRun_ShouldStartTheCountAgain()
    {
        // Arrange.
        StartOut(SyntheticScenes.Out(SyntheticScenes.Record(0, 1)));
        Step(Seconds(1));

        // Act.
        _runner.RestartOutClock();
        Step(Seconds(0.2));

        // Assert.
        _runner.ProcessedOutTicks.ShouldBe(3);
    }
}
