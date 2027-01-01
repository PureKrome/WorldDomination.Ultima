namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

public sealed class ResetMondainPollClockTests : GameRunnerTestsBase
{
    [Fact]
    public void ResetMondainPollClock_GivenTheRouterFinishesACommand_ShouldRestartThePollCountAndRedraw()
    {
        // Arrange.
        StartArena();
        CompleteIntro();
        Key(HostKey.A);
        Step(Seconds(1));
        int redraws = _host.Redraws;

        // Act.
        _input.FinishMondainCommand(MondainAction.Passed);

        // Assert.
        _input.MondainPrompt.ShouldBe(HostKey.None);
        _runner.MondainPolls.ShouldBe(0);
        _host.Redraws.ShouldBe(redraws + 1);
    }
}
