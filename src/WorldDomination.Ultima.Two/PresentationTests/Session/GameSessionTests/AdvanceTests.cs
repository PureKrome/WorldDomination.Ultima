namespace WorldDomination.Ultima.Two.PresentationTests.Session.GameSessionTests;

/// <summary>
/// <para>The wait at the prompt on the host: the moving water and the idle PASS (docs/ultima2/exe/ULTIMAII-idle.md).</para>
/// <para>The command text window and the status panel (docs/ultima2/exe/ULTIMAII-textwindow.md).</para>
/// <para>The flashes of the map view around the combat tones (docs/ultima2/exe/ULTIMAII-combat.md, "Flashes").</para>
/// <para>Which speaker routines each action asks for, in order (docs/ultima2/exe/ULTIMAII-sound.md, "Call sites"). Each entry of the list is one action, one <c>Play</c> call.</para>
/// <para>A tower or dungeon on the keyboard (docs/ultima2/exe/ULTIMAII-dungeon-engine.md). The player enters at (5, 5) on level 0 facing east.</para>
/// <para>The letters that run the world's handlers in a tower or dungeon (docs/ultima2/exe/ULTIMAII-dungeon-engine.md, "Every letter on maps 4 and 5"). The player stands at (5, 5) facing east.</para>
/// </summary>
public sealed class AdvanceTests : GameSessionTestsBase
{
    [Fact]
    public void Advance_GivenAKeylessPromptAtTheStart_ShouldPassAfterSixtyFourRedraws()
    {
        // Arrange.
        var session = StartedWorld();
        byte[] food = session.World!.ToPlayerRecord().ToBytes()[Food..(Food + 3)];
        double pass = LandIdlePassMicroseconds(session.Speed);

        // Act.
        Wait(session, pass - 100_000);
        string[] early = Window(session);
        Wait(session, 200_000);

        // Assert.
        early.ShouldNotContain("CMD: PASS");
        Window(session).ShouldContain("CMD: PASS");
        session.World.ToPlayerRecord().ToBytes()[Food..(Food + 3)].ShouldNotBe(food);
    }

    [Fact]
    public void Advance_GivenWaterInView_ShouldRotateItOnScreen()
    {
        // Arrange: water just north of the start.
        var session = StartedWorld();
        session.World!.Map.SetTile(20, 19, WaterTile);
        PressAndAdvance(session, BiosKeys.Character(' '));
        int[] before = WaterCell(session);
        double pass = IdleTiming.PollMicroseconds(session.Speed) + IdleTiming.RedrawMicroseconds(2);

        // Act: a rotation is seen one pass later, and water has four pictures.
        Wait(session, 2 * pass);
        int[] after = WaterCell(session);

        // Assert.
        after.ShouldNotBe(before);
    }

    [Fact]
    public void Advance_GivenEscapeInTheIntro_ShouldGoToTheTitle()
    {
        // Arrange.
        var session = NewSession();

        // Act.
        ToTitle(session);

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Advance_GivenThePromptInThePlane_ShouldSoundTheEngineEveryPass()
    {
        // Arrange.
        var session = InThePlane();
        var heard = Listen(session);

        // Act: three passes and a little.
        Wait(session, 4 * (IdleTiming.PollMicroseconds(session.Speed) + IdleTiming.RedrawMicroseconds(1)));

        // Assert.
        heard.Count.ShouldBeGreaterThanOrEqualTo(3);
        heard.ShouldAllBe(action => action.SequenceEqual(new[] { "Sequence5ec7" }));
    }

    [Fact]
    public void Advance_GivenNoKeys_ShouldRunTheIntroToItsEndInRealTime()
    {
        // Arrange: at the reset speed a wait round is 40 microseconds, so the three pages and the hold take a few seconds and end at the title.
        var session = NewSession();

        // Act.
        for (int i = 0; i < 600 && session.Phase != BootPhase.Title; i++)
        {
            session.Advance(Frame);
        }

        // Assert.
        session.Phase.ShouldBe(BootPhase.Title);
    }

    [Fact]
    public void Advance_GivenALongStall_ShouldCatchUpOnlyToTheCap()
    {
        // Arrange.
        var session = NewSession();

        // Act: an hour at once is capped to a quarter of a second, which cannot finish the intro (about one second per page).
        session.Advance(TimeSpan.FromHours(1));

        // Assert.
        session.Phase.ShouldBeOneOf(BootPhase.IntroOrigin, BootPhase.IntroOriginPoll, BootPhase.IntroPartTwo);
    }

    [Fact]
    public void Advance_GivenNoKeyForTwoSeconds_ShouldPrintPassAndRunTheTurn()
    {
        // Arrange.
        var session = StartedWorld();

        // Act: about 1.9 seconds is not enough, a little more is.
        Run(session, 110);
        var early = Window(session);
        Run(session, 30);

        // Assert.
        early.ShouldBe(["", "", "", "CMD:"]);
        Window(session).ShouldBe(["", "", "CMD: PASS", "CMD:"]);
    }

    [Fact]
    public void Advance_GivenNoFlash_ShouldAllocateNothingPerFrame()
    {
        // Arrange: warm up, then count the bytes of many idle frames.
        var session = StartedWorld();
        for (int i = 0; i < 20; i++)
        {
            session.Advance(Frame);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();

        // Act.
        for (int i = 0; i < 100; i++)
        {
            session.Advance(Frame);
        }

        long perFrame = (GC.GetAllocatedBytesForCurrentThread() - before) / 100;

        // Assert.
        perFrame.ShouldBe(0, $"{perFrame} bytes a frame");
    }

    [Fact]
    public void Advance_GivenNoDirectionAndTheReadGivesUp_ShouldBeep()
    {
        // Arrange.
        var session = StartedWorld();
        PressAndAdvance(session, BiosKeys.Character('A'));
        var heard = Listen(session);

        // Act.
        Wait(session, CommandTiming.DirectionMicroseconds + 100_000);

        // Assert.
        heard.ShouldBe([["Beep"]]);
    }

    [Fact]
    public void Advance_GivenNoKeyInADungeon_ShouldPassAfterItsOwnWait()
    {
        // Arrange.
        var session = InTheDungeon();
        string[] before = Window(session);
        double wait = CommandTiming.DungeonIdlePassMicroseconds(session.Speed);
        wait.ShouldBeGreaterThan(LandIdlePassMicroseconds(session.Speed));

        // Act and assert: not yet after the overworld's wait.
        Wait(session, LandIdlePassMicroseconds(session.Speed) + 100_000);
        Window(session).ShouldBe(before);

        // Act and assert.
        Wait(session, wait);
        Window(session)[1].ShouldBe("CMD: PASS");
    }

    [Fact]
    public void Advance_GivenThePromptInThePlaneWithTheSoundOff_ShouldNotWaitForTheEngine()
    {
        // Arrange.
        var session = InThePlane();
        PressAndAdvance(session, BiosKeys.CtrlS);
        double land = LandIdlePassMicroseconds(session.Speed);

        // Act: the wait that ends it on foot.
        Wait(session, land + 200_000);

        // Assert.
        session.SoundOff.ShouldBeTrue();
        Window(session).ShouldContain("CMD: PASS");
    }

    [Fact]
    public void Advance_GivenTheEnding_ShouldRedrawItsPassesAndThenItsScroll()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        var ending = _store.Files["MAPX30"];
        for (int cell = 0; cell < 64 * 64; cell++)
        {
            ending[cell] = (byte)(cell / 64 % 2 == 0 ? 0x30 : 0x08); // Stripes, so that the scroll can be seen.
        }

        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        int[] start = ViewArea(session);

        // Act.
        Wait(session, 8_000_000);
        int[] stamped = ViewArea(session);
        FinishEnding(session);
        int[] closed = ViewArea(session);
        // The stripes repeat every two rows, so a wait of a fixed length can end on a picture that looks like the closing one.
        RunUntil(session, s => !ViewArea(s).AsSpan().SequenceEqual(closed));

        // Assert.
        stamped.ShouldNotBe(start);
        ViewArea(session).ShouldNotBe(closed);
    }

    [Fact]
    public void Advance_GivenTheEnding_ShouldSoundAToneForEveryPassAndTheWarbleTwiceBeforeTheClosingText()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        var heard = Listen(session);

        // Act.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, 10_000_000);
        bool closingEarly = InkIn(session, 0, 23);
        RunUntil(session, s => InkIn(s, 0, 23));

        // Assert: the 64 tones take 16 seconds, so after 10 the closing text is not up yet.
        closingEarly.ShouldBeFalse();
        InkIn(session, 0, 23).ShouldBeTrue();
        heard.Count.ShouldBe(66);
        heard[0].ShouldBe(["Sweep5fe0", "Sweep5ed7"]);
        heard.Skip(1).Take(64).ShouldAllBe(action => action.Count == 1 && action[0] == "Sweep5ed7");
        heard[^1].ShouldBe(["Sweep5fa6", "Sweep5fa6"]);
    }

    [Fact]
    public void Advance_GivenThePromptInThePlane_ShouldWaitForTheEngineSoundOfEachPass()
    {
        // Arrange.
        var session = InThePlane();
        double land = LandIdlePassMicroseconds(session.Speed);

        // Act: the wait that would end it on foot.
        Wait(session, land + 200_000);
        string[] early = Window(session);
        Wait(session, 900_000);

        // Assert.
        early.ShouldNotContain("CMD: PASS");
        Window(session).ShouldContain("CMD: PASS");
    }

    [Fact]
    public void Advance_GivenAMissingMapFile_ShouldShowWrongDiskAndReturnToTheTitleOnAnyKey()
    {
        // Arrange.
        _file.Current = Character(era: 2, map: 0, x: 20, y: 20);
        var session = NewSession();
        ToTitle(session);

        // Act.
        Type(session, 'p');
        bool messageShown = InkIn(session, 0, 11);
        Type(session, ' ');

        // Assert.
        messageShown.ShouldBeTrue();
        session.Phase.ShouldBe(BootPhase.Title);
        session.World.ShouldBeNull();
    }

    [Theory]
    [InlineData('S')]
    [InlineData('T')]
    [InlineData('U')]
    [InlineData('O')]
    public void Advance_GivenNoDirectionInADungeon_ShouldPassAndRunTheTurn(char letter)
    {
        // Arrange.
        var session = InTheDungeon();
        PressAndAdvance(session, BiosKeys.Character(letter));

        // Act.
        Wait(session, CommandTiming.DirectionMicroseconds + 100_000);

        // Assert.
        Window(session)[3].ShouldBe("CMD:");
        Window(session)[1].ShouldEndWith("PASS");
    }

    [Fact]
    public void Advance_GivenTheEndingWithTheSoundOff_ShouldNotWaitForTones()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        PressAndAdvance(session, BiosKeys.CtrlS);
        var heard = Listen(session);

        // Act: the 64 passes at one frame each and no tones.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, 2_000_000);

        // Assert.
        InkIn(session, 0, 23).ShouldBeTrue();
        heard.ShouldBeEmpty();
    }

    [Fact]
    public void Advance_GivenTheEnding_ShouldHoldTheClosingTextWhileTheTwoWarblesSound()
    {
        // Arrange: run to the frame that asks for the warbles (the swing, 64 tones, then they): in 250 ms steps to the last
        // tone, then in 50 ms steps, which overshoot the warbles by less than the 200 ms margin below.
        var session = StartedMinaxFight(health: 0x08);
        var heard = Listen(session);
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        RunUntil(session, _ => heard.Count >= 65);
        heard.Count.ShouldBe(65); // One 250 ms step past the last tone would also pass the warbles and lose the 50 ms precision.
        for (int step = 0; heard.Count < 66 && step < 100; step++)
        {
            session.Advance(TimeSpan.FromMilliseconds(50));
        }

        heard.Count.ShouldBe(66);

        double warbles = 2 * SpeakerRoutines.Play(SpeakerSound.Sweep5fa6, SpeakerConditions.From(session.Speed, false)).TotalMicroseconds;

        // Act.
        Wait(session, warbles - 200_000);
        string early = Screen(session);
        Wait(session, 400_000);

        // Assert.
        early.ShouldContain("STRANGE FORCE");
        early.ShouldNotContain("SAVED THE UNIVERSE");
        Screen(session).ShouldContain("SAVED THE UNIVERSE");
    }

    [Fact]
    public void Advance_GivenTheEnding_ShouldHoldTheFirstPassWhileTheSwingSounds()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        var heard = Listen(session);

        // Act: less than the swing and its hit take.
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        Wait(session, 300_000);

        // Assert: no pass has asked for its tone yet.
        heard.Count.ShouldBe(1);
    }

    [Fact]
    public void Advance_GivenTheEnding_ShouldStampTheRubbleOnePassPerFrameAndEndOnTheMapOf30()
    {
        // Arrange: every draw is 5 after the swing, so each stamp lands on (5, 5).
        var session = StartedMinaxFight(health: 0x08);
        var world = session.World!;
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Act: a few frames show only a few of the 64 passes; the stamps are on the map in memory (the domain ran the whole sequence) and the map of 30 is not shown yet.
        for (int i = 0; i < 10; i++)
        {
            session.Advance(Frame);
        }

        bool midway = Row(session, 23).Trim().Length == 0;
        FinishEnding(session);

        // Assert: the closing text is up (rows 20-23) and the map of the ending (all tile 0x30) replaced the world.
        midway.ShouldBeTrue();
        world.Map.TileAt(5, 5).ShouldBe((byte)0x30);
        InkIn(session, 0, 23).ShouldBeTrue();
        InkIn(session, 0, 20).ShouldBeTrue();
        Status(session).ShouldAllBe(row => row.Length == 0); // The 40-column scroll took the status panel with it.
    }

    [Fact]
    public void Advance_GivenTheScroll_ShouldMoveTheViewAndReturnToTheTitleOnAKey()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08);
        var world = session.World!;
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);
        FinishEnding(session);

        // Act: a frame is at most one scroll step (73e1-7409): y moves on by 1 and x by 1 whenever the new y is a multiple of 4.
        int steps = 0;
        bool rule = true;
        for (int i = 0; i < 12; i++)
        {
            (byte x0, byte y0) = (world.X, world.Y);
            session.Advance(Frame);
            if (world.Y != y0)
            {
                steps++;
                byte expectedY = (byte)((y0 + 1) & 0x3f);
                byte expectedX = (byte)((expectedY & 3) == 0 ? (x0 + 1) & 0x3f : x0);
                rule &= world.Y == expectedY && world.X == expectedX;
            }
        }
        session.Press(BiosKeys.Character(' '));
        session.Advance(Frame);

        // Assert.
        steps.ShouldBeGreaterThan(8);
        rule.ShouldBeTrue();
        session.Phase.ShouldBe(BootPhase.Title);
        session.World.ShouldBeNull();
    }

    [Fact]
    public void Advance_GivenTheEndingWithoutTheMapOf30_ShouldShowWrongDiskAndReturnToTheTitleOnAnyKey()
    {
        // Arrange.
        var session = StartedMinaxFight(health: 0x08, withEndingMap: false);
        PressAndAdvance(session, BiosKeys.Character('A'));
        PressAndAdvance(session, BiosKeys.Right);

        // Act.
        FinishEnding(session);

        bool messageShown = InkIn(session, 0, 11);
        Type(session, ' ');

        // Assert.
        messageShown.ShouldBeTrue();
        session.Phase.ShouldBe(BootPhase.Title);
    }
}
