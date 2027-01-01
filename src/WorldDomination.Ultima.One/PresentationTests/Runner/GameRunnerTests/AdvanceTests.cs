using WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

/// <summary>
/// The overlay key and the overlay's pause as the router and runner see them (U1-11): it is caught before every mode's key table, GEN's name
/// entry types it instead, and the game's idle "Pass" does not advance while the overlay is open.
/// </summary>
public sealed class AdvanceTests : GameRunnerTestsBase
{
    [Fact]
    public void Advance_GivenLoading_ShouldWaitTheMinimumTimeThenStartTheIntro()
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
    public void Advance_GivenLoadingWithASkippedWait_ShouldStartAtOnce()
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
    public void Advance_GivenTheLauncherIntro_ShouldRunEighteenPointTwoTicksASecondUntilTheHandoff()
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
    public void Advance_GivenTheGenScreens_ShouldRunNoClock()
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
    public void Advance_GivenOut_ShouldCountBiosTimerTicksAndRunTheTypeAheadAfterEach()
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
    public void Advance_GivenOut_ShouldChangeTheCursorShapeEveryThreeTicks()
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
    public void Advance_GivenSpaceLiftOff_ShouldStepOnceThenWaitEighteenTicksPerStep()
    {
        // Arrange.
        StartOut(FrameComposerTestsBase.Shuttle());

        // Act. The first call creates the countdown and steps it.
        Step(TimeSpan.Zero);
        var liftOff = _scene.SpaceLiftOff.ShouldNotBeNull();
        int wait = liftOff.WaitTicks;
        Step(Seconds(0.01));
        int redrawsWhileWaiting = _host.Redraws;
        Step(Seconds((wait + 1) * 65_536.0 / 1_193_182));

        // Assert.
        WindowTitle.Of(_scene).ShouldBe(WindowTitle.For(WindowTitle.Space));
        _host.Redraws.ShouldBeGreaterThan(redrawsWhileWaiting);
    }

    [Fact]
    public void Advance_GivenSpaceFlight_ShouldPollEveryTwoBiosTicksAndTakeKeysFromTheQueue()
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
    public void Advance_GivenSpaceHyperjump_ShouldFeedTheWarpTheElapsedTimeOfEachCall()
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
    public void Advance_GivenSpaceAssetsAreMissing_ShouldShowTheLoadErrorAndStop()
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
        StartOut(FrameComposerTestsBase.Shuttle());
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
        WindowTitle.Of(_scene).ShouldBe(WindowTitle.LoadError(WindowTitle.Space));
        _host.Redraws.ShouldBe(redraws);
    }

    [Fact]
    public void Advance_GivenMondainAfterTheIntro_ShouldPollEveryThreeBiosTicks()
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
    public void Advance_GivenMondainGemLit_ShouldPollEveryTwoTicksAndFourRetraces()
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
    public void Advance_GivenMondainGemLitAtTheRetracePollBoundary_ShouldCountExactly()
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
    public void Advance_GivenTheMondainIntro_ShouldRunNoPollsUntilItIsDismissed()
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
    public void Advance_GivenTheMondainCursor_ShouldChangeShapeEveryThreeTicks()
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
    public void Advance_GivenAMondainAimPrompt_ShouldPollEveryThreeTicksAndNotCancelThePrompt()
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
    public void Advance_GivenTheMondainReadyPromptWithEquipmentChosen_ShouldRunNoPolls()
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
    public void Advance_GivenTheMondainReadyPrompt_ShouldPollTheClassWait()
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
    public void Advance_GivenMondainZtats_ShouldRunNoPollsWhileTheScreensShow()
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
    public void Advance_GivenMondainAssetsAreMissing_ShouldShowTheLoadErrorAndStop()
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
        StartOut(FrameComposerTestsBase.TimeMachine());

        // Act.
        _time.Advance(Seconds(0.1));
        runner.Advance();
        int redraws = _host.Redraws;
        _time.Advance(Seconds(5));
        runner.Advance();

        // Assert.
        _scene.MondainLoadError.ShouldNotBeNull();
        WindowTitle.Of(_scene).ShouldBe(WindowTitle.LoadError(WindowTitle.Mondain));
        _host.Redraws.ShouldBe(redraws);
    }

    [Fact]
    public void Advance_GivenASpaceScan_ShouldBlinkEverySevenTicksUntilAKeyEndsIt()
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
    public void Advance_GivenSpaceStats_ShouldWaitForSpaceAndThenResumeFlightPolls()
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
    public void Advance_GivenTheSpaceFrontView_ShouldWaitTheFrontRetracesBetweenPollsAndLeaveOnV()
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
    public void Advance_GivenSpaceWithDrainedShields_ShouldReturnToOutAtOnceAndRestartItsTicks()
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
        WindowTitle.Of(_scene).ShouldBe(WindowTitle.For(WindowTitle.Overworld));
        _runner.ProcessedOutTicks.ShouldBeLessThan(20);
        // 0f25: HP and food were presented once, while OUT was still waiting to resume (#168).
        _host.Presents.ShouldBe([true]);
    }

    [Fact]
    public void Advance_GivenMondainDefeat_ShouldHoldFiftyTicksThenReturnToOut()
    {
        // Arrange. One hit point and noisy arena assets: a seeded mix of commands ends the encounter in a burn or a blow.
        StartOut(FrameComposerTestsBase.TimeMachine(hits: 1));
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
        WindowTitle.Of(_scene).ShouldBe(WindowTitle.For(WindowTitle.Overworld));
        noisy.ProcessedOutTicks.ShouldBe(0);
    }

    [Fact]
    public void Advance_GivenOutIdleWith1499PollsPlusTimeOpenPlusOnePoll_ShouldGiveExactlyOnePass()
    {
        // Arrange. OUT polls once every 3 BIOS ticks (NoKeyWait) and passes on the 1,500th empty poll: tick 4,500.
        const long PollTicks = 3, PollsBeforePass = 1499;
        using var harness = new OverlayHarness();
        harness.StartOut(SyntheticScenes.Out(SyntheticScenes.Record(39, 39)));
        var session = harness.Out!;
        while (harness.Runner.ProcessedOutTicks < PollsBeforePass * PollTicks)
        {
            harness.Step(TimeSpan.FromMilliseconds(10));
        }

        int passesBefore = session.MessageRows.Count(row => row == "Pass");

        // Act. The overlay is open for an hour and a half; the clocks and the poll counter stand still.
        harness.Router.PressOverlayKey();
        harness.Step(TimeSpan.FromHours(1.5));
        long ticksWhileOpen = harness.Runner.ProcessedOutTicks;
        harness.Router.PressOverlayKey();
        harness.Step(TimeSpan.Zero);
        int passesAfterResume = session.MessageRows.Count(row => row == "Pass");
        while (harness.Runner.ProcessedOutTicks < (PollsBeforePass + 1) * PollTicks)
        {
            harness.Step(TimeSpan.FromMilliseconds(10));
        }

        // Assert. One poll after closing is the 1,500th: exactly one Pass.
        passesBefore.ShouldBe(0);
        ticksWhileOpen.ShouldBe(PollsBeforePass * PollTicks);
        passesAfterResume.ShouldBe(0);
        session.MessageRows.Count(row => row == "Pass").ShouldBe(1);
    }
}
