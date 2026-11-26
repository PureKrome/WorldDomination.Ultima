using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Domain.Space;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

public sealed class GameRunnerTests : IDisposable
{
    private const VideoAdapter Adapter = VideoAdapter.Ega;
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-presentation-runner-");
    private readonly FakeTime _time = new();
    private readonly Host _host;
    private readonly LauncherSession _session = new(Adapter);
    private readonly FrameScene _scene;
    private readonly GameRunner _runner;
    private readonly InputRouter _input;

    public GameRunnerTests()
    {
        _scene = new FrameScene(_session);
        _host = new Host(this);
        _input = new InputRouter(_host);
        _runner = new GameRunner(_session, _scene, _time, _host, _input, new PcSpeakerQueue(), (_, size) => new byte[size]);
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    private static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);

    private void Step(TimeSpan span)
    {
        _time.Advance(span);
        _runner.Advance();
    }

    private void StartOut(OutSession session)
    {
        _scene.Gen = SyntheticScenes.Gen(Adapter, _scratch);
        _scene.Out = session;
        _runner.RestartOutClock();
    }

    [Fact]
    public void Advance_Loading_WaitsTheMinimumTimeThenStartsTheIntro()
    {
        // Arrange.
        _runner.StartLoading();

        // Act.
        Step(Seconds(2.9));
        int early = _host.CastleReads;
        Step(Seconds(0.1));

        // Assert.
        early.ShouldBe(0);
        _host.CastleReads.ShouldBe(1);
        _session.Phase.ShouldNotBe(LauncherPhase.Loading);
        _host.Redraws.ShouldBe(1);
    }

    [Fact]
    public void Advance_Loading_ASkippedWaitStartsAtOnce()
    {
        // Arrange.
        _runner.StartLoading();
        _runner.SkipLoading();

        // Act.
        Step(TimeSpan.Zero);

        // Assert.
        _host.CastleReads.ShouldBe(1);
    }

    [Fact]
    public void Advance_LauncherIntro_RunsEighteenPointTwoTicksASecondUntilTheHandoff()
    {
        // Arrange.
        _runner.SkipLoading();
        Step(TimeSpan.Zero);

        // Act.
        Step(Seconds(1));
        long afterOneSecond = _runner.ProcessedLauncherTicks;
        Step(Seconds(0.5));
        long afterOneAndAHalf = _runner.ProcessedLauncherTicks;
        for (int i = 0; i < 400 && _host.GenStarts == 0; i++)
        {
            _session.PressKey(new DosKey(1)); // A key skips each wait of the intro.
            Step(Seconds(1));
        }

        // Assert. Whole ticks of 18.2065 a second.
        afterOneSecond.ShouldBe(18);
        afterOneAndAHalf.ShouldBe((long)(1.5 * LauncherSession.TicksPerSecond));
        _host.GenStarts.ShouldBe(1);
        _scene.Gen.ShouldNotBeNull();
    }

    [Fact]
    public void Advance_InGen_RunsNoClock()
    {
        // Arrange.
        _scene.Gen = SyntheticScenes.Gen(Adapter, _scratch);
        long ticks = _runner.ProcessedLauncherTicks;

        // Act.
        Step(Seconds(60));

        // Assert.
        _runner.ProcessedLauncherTicks.ShouldBe(ticks);
        _runner.ProcessedOutTicks.ShouldBe(0);
        _host.CastleReads.ShouldBe(0);
    }

    [Fact]
    public void Advance_Out_CountsBiosTimerTicksAndRunsTheTypeAheadAfterEach()
    {
        // Arrange.
        StartOut(SyntheticScenes.Out(SyntheticScenes.Record(0, 1)));

        // Act.
        Step(Seconds(1));
        long afterOneSecond = _runner.ProcessedOutTicks;
        Step(Seconds(0.5));

        // Assert. 1,193,182 / 65,536 = 18.2 a second, rounded down.
        afterOneSecond.ShouldBe(18);
        _runner.ProcessedOutTicks.ShouldBe(27);
        _scene.OutCursorPhase.ShouldBe((int)(27 / 3 % 4));
    }

    [Fact]
    public void Advance_Out_CursorShapeChangesEveryThreeTicks()
    {
        // Arrange.
        StartOut(SyntheticScenes.Out(SyntheticScenes.Record(0, 1)));

        // Act. Three ticks are 165 ms.
        Step(Seconds(0.14));
        int before = _scene.OutCursorPhase;
        Step(Seconds(0.03));

        // Assert.
        before.ShouldBe(0);
        _scene.OutCursorPhase.ShouldBe(1);
    }

    [Fact]
    public void RestartOutClock_StartsTheCountAgain()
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

    [Fact]
    public void PauseResume_Out_HoldsTheTickCountExactlyAndResumesWithoutABurst()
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
    public void PauseResume_Launcher_HoldsTheLoadingWait()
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
    public void Advance_SpaceLiftOff_StepsOnceThenWaitsEighteenTicksPerStep()
    {
        // Arrange.
        StartOut(FrameComposerTests.Shuttle());

        // Act. The first call creates the countdown and steps it.
        Step(TimeSpan.Zero);
        var liftOff = _scene.SpaceLiftOff.ShouldNotBeNull();
        int titles = _host.Titles.Count;
        int wait = liftOff.WaitTicks;
        Step(Seconds(0.01));
        int redrawsWhileWaiting = _host.Redraws;
        Step(Seconds((wait + 1) * 65_536.0 / 1_193_182));

        // Assert.
        _host.Titles.ShouldContain(WindowTitle.For(WindowTitle.Space));
        titles.ShouldBe(1);
        _host.Redraws.ShouldBeGreaterThan(redrawsWhileWaiting);
    }

    [Fact]
    public void Advance_SpaceFlight_PollsEveryTwoBiosTicksAndKeysComeFromTheQueue()
    {
        // Arrange.
        StartFlight();
        long before = _runner.SpacePolls;

        // Act.
        Step(Seconds(1));

        // Assert. 18 BIOS ticks at two per poll.
        (_runner.SpacePolls - before).ShouldBe(9);
    }

    [Fact]
    public void PauseResume_SpaceFlight_HoldsThePollCount()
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
    public void Advance_SpaceHyperjump_FeedsTheWarpTheElapsedTimeOfEachCall()
    {
        // Arrange. V then H starts the hyperjump; the ramp ends in the warp star passes (#140).
        var space = StartFlight();
        Key(HostKey.V);
        for (int i = 0; i < 40 && !space.IsFrontView; i++)
        {
            Step(Seconds(0.05));
        }

        Key(HostKey.H);
        for (int i = 0; i < 4000 && !space.Warping; i++)
        {
            Step(Seconds(0.05));
        }

        space.Warping.ShouldBeTrue();
        int redraws = _host.Redraws;

        // Act. Both passes cost 201 * 5.48 ms + 200 * 8.6 ms (about 5.6 s) of DOSBox CPU time.
        Step(Seconds(0.1));
        Step(Seconds(1));
        _runner.Pause();
        Step(TimeSpan.FromHours(1));
        _runner.Resume();
        Step(Seconds(0.5));
        bool stillWarping = space.Warping;
        Step(Seconds(4.1));

        // Assert. Each call redraws once; a paused hour pays nothing; the passes end once 5.6 s of play time has been fed.
        stillWarping.ShouldBeTrue();
        space.Warping.ShouldBeFalse();
        (_host.Redraws - redraws).ShouldBe(4);
    }

    [Fact]
    public void Advance_SpaceAssetsMissing_ShowsTheLoadErrorAndStops()
    {
        // Arrange.
        var runner = new GameRunner(
            _session,
            _scene,
            _time,
            _host,
            _input,
            new PcSpeakerQueue(),
            (name, _) => throw new FileNotFoundException(name));
        StartOut(FrameComposerTests.Shuttle());
        for (int i = 0; i < 400 && _scene.SpaceLoadError is null; i++)
        {
            _time.Advance(Seconds(0.5));
            runner.Advance();
        }

        // Act.
        int redraws = _host.Redraws;
        _time.Advance(Seconds(5));
        runner.Advance();

        // Assert.
        _scene.SpaceLoadError.ShouldNotBeNull();
        _host.Titles.ShouldContain(WindowTitle.LoadError(WindowTitle.Space));
        _host.Redraws.ShouldBe(redraws);
    }

    [Fact]
    public void Advance_Mondain_PollsEveryThreeBiosTicksAfterTheIntro()
    {
        // Arrange.
        StartArena();
        CompleteIntro();
        long before = _runner.MondainPolls;

        // Act.
        Step(Seconds(1));

        // Assert. 18 BIOS ticks at three per poll.
        (_runner.MondainPolls - before).ShouldBe(6);
    }

    [Fact]
    public void Advance_MondainGemLit_PollsEveryTwoTicksAndFourRetraces()
    {
        // Arrange. H lights the gem; each poll then waits 2 ticks (0.1099 s) and 4 retraces (0.0667 s) at 60 Hz.
        StartArena();
        CompleteIntro();
        _scene.Mondain.ShouldNotBeNull().Refuse(MondainRefusal.Hyperjump);
        _runner.ResetMondainPollClock();

        // Act.
        Step(Seconds(1));

        // Assert. 0.1765 s a poll: five fit in a second where the dark gem fits six.
        _runner.MondainPolls.ShouldBe(5);
    }

    [Fact]
    public void Advance_MondainGemLit_CountsExactlyAtTheRetracePollBoundary()
    {
        // Arrange.
        StartArena();
        CompleteIntro();
        _scene.Mondain.ShouldNotBeNull().Refuse(MondainRefusal.Hyperjump);
        _runner.ResetMondainPollClock();

        // Act. Just short of two polls (0.35305 s), then past them.
        Step(Seconds(0.35));
        long early = _runner.MondainPolls;
        Step(Seconds(0.01));

        // Assert.
        early.ShouldBe(1);
        _runner.MondainPolls.ShouldBe(2);
    }

    [Fact]
    public void Advance_MondainIntro_RunsNoPollsUntilItIsDismissed()
    {
        // Arrange.
        StartArena();

        // Act.
        Step(Seconds(5));

        // Assert.
        _scene.MondainIntro.ShouldNotBeNull().IsComplete.ShouldBeFalse();
        _runner.MondainPolls.ShouldBe(0);
    }

    [Fact]
    public void Advance_MondainCursor_ChangesShapeEveryThreeTicks()
    {
        // Arrange.
        StartArena();

        // Act.
        Step(Seconds(0.14));
        int before = _scene.MondainCursorPhase;
        Step(Seconds(0.03));

        // Assert.
        before.ShouldBe(0);
        _scene.MondainCursorPhase.ShouldBe(1);
    }

    [Fact]
    public void PauseResume_Mondain_HoldsThePollCount()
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
    public void Advance_MondainAimPrompt_PollsEveryThreeTicksAndDoesNotCancelThePrompt()
    {
        // Arrange. A opens the direction prompt (the router owns it) and restarts the poll count.
        StartArena();
        CompleteIntro();
        Key(HostKey.A);
        _input.MondainPrompt.ShouldBe(HostKey.A);

        // Act.
        Step(Seconds(1));

        // Assert.
        _runner.MondainPolls.ShouldBe(6);
        _input.MondainPrompt.ShouldBe(HostKey.A);
        _scene.MondainPrompt.ShouldBe(MondainPromptKind.Attack);
    }

    [Fact]
    public void Advance_MondainReadyPromptWithEquipmentChosen_RunsNoPolls()
    {
        // Arrange.
        StartArena();
        CompleteIntro();
        Key(HostKey.R);
        Key(HostKey.W);
        _input.MondainEquipment.ShouldBe(MondainEquipment.Weapon);

        // Act.
        Step(Seconds(2));

        // Assert.
        _runner.MondainPolls.ShouldBe(0);
        _runner.PrepareFrame();
        _scene.MondainEquipment.ShouldBe(MondainEquipment.Weapon);
    }

    [Fact]
    public void Advance_MondainReadyPrompt_PollsTheClassWait()
    {
        // Arrange.
        StartArena();
        CompleteIntro();
        Key(HostKey.R);
        _input.MondainPrompt.ShouldBe(HostKey.R);

        // Act.
        Step(Seconds(1));

        // Assert.
        _runner.MondainPolls.ShouldBe(6);
    }

    [Fact]
    public void FinishMondainCommand_FromTheRouter_RestartsThePollCountThroughTheHost()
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

    [Fact]
    public void Advance_MondainZtats_RunsNoPollsWhileTheScreensShow()
    {
        // Arrange.
        StartArena();
        CompleteIntro();

        // Act.
        Key(HostKey.Z);
        _runner.PrepareFrame();
        Step(Seconds(2));

        // Assert. The router owns the Ztats state; the scene mirrors it for the composer.
        _input.MondainStats.ShouldNotBeNull();
        _scene.MondainStats.ShouldBeSameAs(_input.MondainStats);
        _runner.MondainPolls.ShouldBe(0);
    }

    [Fact]
    public void StartMondainFlash_ASoundedCommand_FlashesUntilItsSoundEnds()
    {
        // Arrange.
        StartArena();
        CompleteIntro();
        var encounter = _scene.Mondain.ShouldNotBeNull();
        var action = encounter.Attack(OutDirection.East);
        _input.FinishMondainCommand(action);
        bool sounded = encounter.FlashSound is not null;

        // Act.
        bool atOnce = _runner.MondainFlashing;
        Step(Seconds(5));
        _runner.PrepareFrame();

        // Assert. A command with no sound never flashes.
        atOnce.ShouldBe(sounded);
        _runner.MondainFlashing.ShouldBeFalse();
        _scene.MondainFlashing.ShouldBeFalse();
    }

    [Fact]
    public void Advance_MondainAssetsMissing_ShowsTheLoadErrorAndStops()
    {
        // Arrange.
        var runner = new GameRunner(
            _session,
            _scene,
            _time,
            _host,
            _input,
            new PcSpeakerQueue(),
            (name, _) => throw new FileNotFoundException(name));
        StartOut(FrameComposerTests.TimeMachine());

        // Act.
        _time.Advance(Seconds(0.1));
        runner.Advance();
        int redraws = _host.Redraws;
        _time.Advance(Seconds(5));
        runner.Advance();

        // Assert.
        _scene.MondainLoadError.ShouldNotBeNull();
        _host.Titles.ShouldContain(WindowTitle.LoadError(WindowTitle.Mondain));
        _host.Redraws.ShouldBe(redraws);
    }

    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        // Act and assert.
        Should.Throw<ArgumentNullException>(() => new GameRunner(null!, _scene, _time, _host, _input, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, null!, _time, _host, _input, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, _scene, null!, _host, _input, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, _scene, _time, null!, _input, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, _scene, _time, _host, null!, new PcSpeakerQueue(), (_, s) => new byte[s]));
        Should.Throw<ArgumentNullException>(() => new GameRunner(_session, _scene, _time, _host, _input, new PcSpeakerQueue(), null!));
    }

    [Fact]
    public void Advance_SpaceScan_BlinksEverySevenTicksUntilAKeyEndsIt()
    {
        // Arrange.
        var space = StartFlight();
        Key(HostKey.I);
        StepUntil(() => space.ShowingScan);
        int redraws = _host.Redraws;

        // Act. 7 BIOS ticks are 0.385 s: the marker toggles once in 0.5 s and not in 0.1 s.
        Step(Seconds(0.1));
        int quiet = _host.Redraws;
        Step(Seconds(0.5));
        int blinked = _host.Redraws;
        Key(HostKey.Space);
        Step(Seconds(0.01));

        // Assert.
        quiet.ShouldBe(redraws);
        blinked.ShouldBe(redraws + 1);
        space.ShowingScan.ShouldBeFalse();
        _host.Redraws.ShouldBe(blinked + 1);
    }

    [Fact]
    public void Advance_SpaceStats_WaitsForSpaceAndThenResumesFlightPolls()
    {
        // Arrange.
        var space = StartFlight();
        Key(HostKey.Z);
        StepUntil(() => space.ShowingStats);
        long polls = _runner.SpacePolls;

        // Act. Nothing runs meanwhile; a key that is not Space or Enter changes nothing.
        Step(Seconds(2));
        Key(HostKey.X);
        Step(Seconds(0.1));
        bool stillShowing = space.ShowingStats;
        for (int i = 0; i < 6 && space.ShowingStats; i++)
        {
            Key(HostKey.Space);
            Step(Seconds(0.1));
        }

        Step(Seconds(1));

        // Assert.
        stillShowing.ShouldBeTrue();
        space.ShowingStats.ShouldBeFalse();
        _runner.SpacePolls.ShouldBeGreaterThan(polls);
    }

    [Fact]
    public void Advance_SpaceFrontView_WaitsTheFrontRetracesBetweenPollsAndLeavesOnV()
    {
        // Arrange.
        var space = StartFlight();
        Key(HostKey.V);
        StepUntil(() => space.IsFrontView);
        int redraws = _host.Redraws;

        // Act. A front poll waits FrontRetraces retraces (60 a second) before it reads a key.
        Step(Seconds(2));
        bool stillFront = space.IsFrontView;
        Key(HostKey.V);
        StepUntil(() => !space.IsFrontView);

        // Assert.
        stillFront.ShouldBeTrue();
        _host.Redraws.ShouldBeGreaterThan(redraws);
        space.IsFrontView.ShouldBeFalse();
    }

    [Fact]
    public void PauseResume_SpaceFrontView_HoldsTheRetraceWait()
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

    [Fact]
    public void Advance_SpaceWithDrainedShields_ReturnsToOutAtOnceAndRestartsItsTicks()
    {
        // Arrange. The startup shield check (3be1) returns to OUT before flight begins.
        byte[] player = SyntheticScenes.Record(126, 36);
        SyntheticScenes.Word(player, 0x22, 25);
        SyntheticScenes.Word(player, 0x24, 2100);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(player.AsSpan(0xac), 3001);
        SyntheticScenes.Word(player, 0xa2, 1);
        SyntheticScenes.Word(player, 0xb0, 123);
        SyntheticScenes.Word(player, 0xb2, 0);
        SyntheticScenes.Word(player, 0xc4, 17);
        SyntheticScenes.Word(player, 0xc6, 1);
        SyntheticScenes.Word(player, 0xc8, 126);
        SyntheticScenes.Word(player, 0xca, 36);
        var outSession = SyntheticScenes.Out(player);
        outSession.Interact('B').ShouldBeTrue();
        StartOut(outSession);

        // Act.
        StepUntil(() => outSession.PendingSpaceDeparture is null, limit: 800, step: 0.5);

        // Assert.
        _scene.Space.ShouldBeNull();
        _scene.SpaceLiftOff.ShouldBeNull();
        _host.Titles.Last().ShouldBe(WindowTitle.For(WindowTitle.Overworld));
        _runner.ProcessedOutTicks.ShouldBeLessThan(20);
        // 0f25: HP and food were presented once, while OUT was still waiting to resume (#168).
        _host.Presents.ShouldBe([true]);
    }

    [Fact]
    public void Advance_MondainDefeat_HoldsFiftyTicksThenReturnsToOut()
    {
        // Arrange. One hit point and noisy arena assets: a seeded mix of commands ends the encounter in a burn or a blow.
        StartOut(FrameComposerTests.TimeMachine(hits: 1));
        var noisy = new GameRunner(
            _session,
            _scene,
            _time,
            _host,
            _input,
            new PcSpeakerQueue(),
            (name, limit) =>
            {
                var bytes = new byte[limit];
                new Random(name.Length * 7 + (int)Adapter).NextBytes(bytes);
                return bytes;
            });
        _time.Advance(Seconds(0.1));
        noisy.Advance();
        var encounter = _scene.Mondain.ShouldNotBeNull();
        var rnd = new Random(35);
        for (int i = 0; i < 3000 && encounter.Outcome is null; i++)
        {
            _ = rnd.Next(7) switch
            {
                0 => encounter.Move(OutDirection.North),
                1 => encounter.Move(OutDirection.South),
                2 => encounter.Move(OutDirection.East),
                3 => encounter.Move(OutDirection.West),
                4 => encounter.Attack(OutDirection.East),
                5 => encounter.Get(),
                _ => encounter.Pass()
            };
        }

        encounter.Outcome.ShouldBeOfType<MondainOutcome.Defeat>();
        var intro = _scene.MondainIntro.ShouldNotBeNull();
        while (!intro.IsComplete)
        {
            _ = intro.Press(' ');
        }

        // Act. 50 BIOS ticks are 2.75 s.
        noisy.Advance();
        _time.Advance(Seconds(2.5));
        noisy.Advance();
        var before = _scene.Out.ShouldNotBeNull().PendingMondainDeparture;
        _time.Advance(Seconds(0.5));
        noisy.Advance();

        // Assert.
        before.ShouldNotBeNull();
        _scene.Mondain.ShouldBeNull();
        _scene.MondainIntro.ShouldBeNull();
        _scene.Out.PendingMondainDeparture.ShouldBeNull();
        _host.Titles.Last().ShouldBe(WindowTitle.For(WindowTitle.Overworld));
        noisy.ProcessedOutTicks.ShouldBe(0);
    }

    private void StepUntil(Func<bool> done, int limit = 600, double step = 0.05)
    {
        for (int i = 0; i < limit && !done(); i++)
        {
            Step(Seconds(step));
        }

        done().ShouldBeTrue();
    }

    // Boards the shuttle and runs the countdown to the start of flight; the flight session is in the scene.
    private SpaceFlightSession StartFlight()
    {
        StartOut(FrameComposerTests.Shuttle());
        for (int i = 0; i < 400 && _scene.Space is null; i++)
        {
            Step(Seconds(0.5));
        }

        var space = _scene.Space.ShouldNotBeNull();
        space.IsFrontView.ShouldBeFalse();
        return space;
    }

    private void StartArena()
    {
        StartOut(FrameComposerTests.TimeMachine());
        Step(Seconds(0.1));
        _scene.Mondain.ShouldNotBeNull();
    }

    private void CompleteIntro()
    {
        var intro = _scene.MondainIntro.ShouldNotBeNull();
        for (int i = 0; i < 20 && !intro.IsComplete; i++)
        {
            _ = intro.Press(' ');
        }

        intro.IsComplete.ShouldBeTrue();
        _runner.ResetMondainPollClock();
    }

    private void Key(HostKey key) => _input.PressKey(new HostKeyEvent(key)).ShouldBeTrue();

    private sealed class Host(GameRunnerTests owner) : IGameHost, IInputHost
    {
        public int Redraws { get; private set; }

        public List<bool> Presents { get; } = [];

        public int CastleReads { get; private set; }

        public int GenStarts { get; private set; }

        public List<string> Titles { get; } = [];

        public LauncherSession Launcher => owner._session;

        public GenSession? Gen => owner._scene.Gen;

        public OutSession? Out => owner._scene.Out;

        public MondainSession? Mondain => owner._scene.Mondain;

        public MondainIntro? MondainIntro => owner._scene.MondainIntro;

        public bool SpaceLoadFailed => owner._scene.SpaceLoadError is not null;

        public long? MondainEndingTicks => owner._runner.MondainEndingTicks;

        public void SkipLoading() => owner._runner.SkipLoading();

        public void AdvanceOut(OutSession session) => owner._runner.AdvanceOut(session);

        public void Redraw() => Redraws++;

        public void Present() => Presents.Add(owner._scene.Out?.PendingSpaceDeparture is not null);

        public void StartOut(GenSession gen, OutHandoff handoff)
        {
        }

        public void GenChanged(GenSession gen)
        {
        }

        public void ShowOutSaveError(string problem)
        {
        }

        public void RestartMondainPollClock() => owner._runner.ResetMondainPollClock();

        public void StartMondainFlash(MondainSession encounter) => owner._runner.StartMondainFlash(encounter);

        public void RestartMondainEndingClock() => owner._runner.RestartMondainEndingClock();

        public void SetTitle(string title) => Titles.Add(title);

        public byte[] ReadCastleFile(VideoAdapter adapter)
        {
            CastleReads++;
            return new byte[64_000];
        }

        public void StartGen(GenHandoff handoff)
        {
            GenStarts++;
            owner._scene.Gen = SyntheticScenes.Gen(handoff.Adapter, owner._scratch);
        }
    }
}
