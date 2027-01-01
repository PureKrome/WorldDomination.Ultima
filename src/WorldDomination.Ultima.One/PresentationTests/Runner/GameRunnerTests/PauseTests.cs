namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

public sealed class PauseTests : GameRunnerTestsBase
{
    [Fact]
    public void Pause_GivenOutAndAnHourPassesWhilePaused_ShouldHoldTheTickCountExactlyAndResumeWithoutABurst()
    {
        // Arrange.
        StartOut(SyntheticScenes.Out(SyntheticScenes.Record(0, 1)));
        Step(Seconds(1));
        long ticks = _runner.ProcessedOutTicks;

        // Act. An hour passes while paused; Advance and the key-time catch-up do nothing.
        _runner.Pause();
        Step(TimeSpan.FromHours(1));
        _runner.AdvanceOut(_scene.Out!);
        long whilePaused = _runner.ProcessedOutTicks;
        _runner.Resume();
        Step(TimeSpan.Zero);
        long afterResume = _runner.ProcessedOutTicks;
        Step(Seconds(1));

        // Assert.
        _runner.IsPaused.ShouldBeFalse();
        whilePaused.ShouldBe(ticks);
        afterResume.ShouldBe(ticks);
        _runner.ProcessedOutTicks.ShouldBe(ticks + 18);
    }

    [Fact]
    public void Pause_GivenTheLauncherLoading_ShouldHoldTheLoadingWait()
    {
        // Arrange.
        _runner.StartLoading();
        Step(Seconds(2));

        // Act. The paused hour does not count towards the 3 s minimum.
        _runner.Pause();
        Step(TimeSpan.FromHours(1));
        _runner.Resume();
        Step(Seconds(0.5));
        int early = _host.CastleReads;
        Step(Seconds(0.5));

        // Assert.
        early.ShouldBe(0);
        _host.CastleReads.ShouldBe(1);
    }

    [Fact]
    public void Pause_GivenSpaceFlight_ShouldHoldThePollCount()
    {
        // Arrange.
        StartFlight();
        Step(Seconds(1));
        long polls = _runner.SpacePolls;

        // Act.
        _runner.Pause();
        Step(TimeSpan.FromHours(1));
        _runner.Resume();
        Step(TimeSpan.Zero);
        long afterResume = _runner.SpacePolls;
        Step(Seconds(1));

        // Assert.
        afterResume.ShouldBe(polls);
        (_runner.SpacePolls - polls).ShouldBe(9);
    }

    [Fact]
    public void Pause_GivenMondain_ShouldHoldThePollCount()
    {
        // Arrange.
        StartArena();
        CompleteIntro();
        Step(Seconds(1));
        long polls = _runner.MondainPolls;

        // Act.
        _runner.Pause();
        Step(TimeSpan.FromHours(1));
        _runner.Resume();
        Step(TimeSpan.Zero);
        long afterResume = _runner.MondainPolls;
        Step(Seconds(1));

        // Assert.
        afterResume.ShouldBe(polls);
        (_runner.MondainPolls - polls).ShouldBe(6);
    }

    [Fact]
    public void Pause_GivenTheSpaceFrontView_ShouldHoldTheRetraceWait()
    {
        // Arrange.
        var space = StartFlight();
        Key(HostKey.V);
        StepUntil(() => space.IsFrontView);
        Step(Seconds(0.001));
        Key(HostKey.V);

        // Act. A paused hour does not pay the retrace wait.
        _runner.Pause();
        Step(TimeSpan.FromHours(1));
        _runner.Resume();
        Step(TimeSpan.Zero);
        bool leftWhileFrozen = !space.IsFrontView;
        StepUntil(() => !space.IsFrontView);

        // Assert.
        leftWhileFrozen.ShouldBeFalse();
        space.IsFrontView.ShouldBeFalse();
    }
}
