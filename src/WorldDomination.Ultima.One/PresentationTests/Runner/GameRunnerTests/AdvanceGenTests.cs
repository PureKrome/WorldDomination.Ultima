namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

/// <summary>GEN key wait (39c5, 413c): cursor frames every three ticks, one key per poll, type-ahead flush, the Yes echo.</summary>
public sealed class AdvanceGenTests : GameRunnerGenTestsBase
{
    [Fact]
    public void AdvanceGen_GivenAPrompt_ShouldDrawTheNextCursorFrameEveryThreeTicks()
    {
        // Act. The first poll is at once; the menu has a cursor (077b).
        var shapes = new List<int>();
        for (int tick = 0; tick <= 12; tick++)
        {
            AtTick(tick);
            shapes.Add(_scene.GenCursorShape);
        }

        // Assert.
        shapes.ShouldBe([0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 0]);
        _runner.ProcessedGenTicks.ShouldBe(12);
    }

    [Fact]
    public void AdvanceGen_GivenALongGap_ShouldCatchUpWholePolls()
    {
        AtTick(0);

        AtTick(9); // Polls at ticks 3, 6 and 9 run: frames 1, 2 and 3.

        _scene.GenCursorShape.ShouldBe(3);
    }

    [Fact]
    public void AdvanceGen_GivenAKey_ShouldReadItAtTheNextPollThenDeliverItOneTickLater()
    {
        // Arrange.
        AtTick(0);
        Type('b');
        Gen.Screen.ShouldBe(GenScreen.MainMenu);

        // Act and assert. The poll at tick 3 reads it and erases the cursor; the screen changes at tick 4.
        AtTick(2);
        Gen.Screen.ShouldBe(GenScreen.MainMenu);
        AtTick(3);
        Gen.Screen.ShouldBe(GenScreen.MainMenu);
        _scene.GenCursorShape.ShouldBe(GenCursor.BlankShape);
        AtTick(4);
        Gen.Screen.ShouldBe(GenScreen.CharacterSelection);
        _host.GenChanges.ShouldBe(1);

        // The new prompt polls at once: the second frame follows the erase (413c, 41c3).
        _scene.GenCursorShape.ShouldBe(1);
        AtTick(6);
        _scene.GenCursorShape.ShouldBe(1);
        AtTick(7);
        _scene.GenCursorShape.ShouldBe(2);
    }

    [Fact]
    public void AdvanceGen_GivenTypeAhead_ShouldDropItAfterTheKeyItReads()
    {
        // Arrange. The letter z is no menu choice; b typed with it waits in the same buffer.
        AtTick(0);
        Type('z');
        Type('b');

        // Act.
        AtTick(30);

        // Assert. FUN_1000_4234 flushed b when the poll read z.
        Gen.Screen.ShouldBe(GenScreen.MainMenu);
    }

    [Fact]
    public void AdvanceGen_GivenAKeyTypedAfterThePollThatFlushed_ShouldKeepIt()
    {
        // Arrange.
        AtTick(0);
        Type('z');
        AtTick(3);
        Type('b');

        // Act.
        AtTick(30);

        // Assert.
        Gen.Screen.ShouldBe(GenScreen.CharacterSelection);
    }

    [Fact]
    public void AdvanceGen_GivenAFullBiosBuffer_ShouldHoldFifteenKeys()
    {
        // Arrange. A sixteenth key is refused; reading one key flushes the other fourteen.
        AtTick(0);
        for (int i = 0; i < 16; i++)
        {
            Type('z');
        }

        AtTick(4);

        // Act.
        Type('b');
        AtTick(20);

        // Assert.
        Gen.Screen.ShouldBe(GenScreen.CharacterSelection);
    }

    [Fact]
    public void AdvanceGen_GivenAPromptThatPassesColourZero_ShouldShowNoCursor()
    {
        // Arrange. A reaches the attribute allocation (10b8), which has no cursor.
        AtTick(0);
        Type('a');
        AtTick(4);
        Gen.Screen.ShouldBe(GenScreen.Creation);
        int before = _scene.GenCursorShape;
        int redraws = _host.Redraws;

        // Act.
        AtTick(30);

        // Assert. Nothing is drawn or advanced there.
        _scene.GenCursorShape.ShouldBe(before);
        _host.Redraws.ShouldBe(redraws);
    }

    [Fact]
    public void AdvanceGen_GivenAColourZeroPromptBefore_ShouldMakeTheFirstFrameBlank()
    {
        // Arrange. Leave the allocation with the space bar: the key's erase found no cursor to draw.
        AtTick(0);
        Type('a');
        AtTick(4);
        for (int i = 0; i < 15; i++)
        {
            Gen.PressKey(GenCreation.Right);
        }

        Gen.PressKey(GenCreation.Down);
        for (int i = 0; i < 15; i++)
        {
            Gen.PressKey(GenCreation.Right);
        }

        AtTick(10);
        Type(' ');

        // Act. A poll reads it by tick 13 and the screen changes a tick later.
        AtTick(14);

        // Assert. The race prompt's first draw is shape 4, then frame 1 three ticks later.
        Gen.Creation.Step.ShouldBe(GenCreationStep.Race);
        _scene.GenCursorShape.ShouldBe(GenCursor.BlankShape);
        AtTick(17);
        _scene.GenCursorShape.ShouldBe(1);
    }

    [Fact]
    public void AdvanceGen_GivenTheCharacterIsNotYetWritten_ShouldShowYes()
    {
        // Arrange. Reach the save prompt; the slot file does not exist yet.
        AtTick(0);
        ToSavePrompt();
        Gen.Creation.Step.ShouldBe(GenCreationStep.Confirmation);
        AtTick(1);
        Type('y');
        int presents = _host.Presents;

        // Act. The poll at tick 3 reads Y; one tick later 0d50 echoes before it saves.
        AtTick(4);
        bool echoed = _scene.GenEcho;
        var screenWhenEchoed = Gen.Screen;
        _runner.Advance();

        // Assert.
        echoed.ShouldBeTrue();
        screenWhenEchoed.ShouldBe(GenScreen.Creation);
        _host.Presents.ShouldBe(presents + 1); // The Yes frame is shown at once, before the write.
        _scene.GenEcho.ShouldBeFalse();
        Gen.Screen.ShouldBe(GenScreen.MainMenu);
        Gen.Slots.ToArray().ShouldNotBeEmpty();
    }

    [Fact]
    public void AdvanceGen_GivenANewSession_ShouldRestartTheClockAndCursor()
    {
        AtTick(0);
        AtTick(4);

        _scene.Gen = SyntheticScenes.Gen(Adapter, _scratch);
        AtTick(5);

        _runner.ProcessedGenTicks.ShouldBe(0);
        _scene.GenCursorShape.ShouldBe(0);
    }

    [Fact]
    public void AdvanceGen_GivenPausedOrNoText_ShouldRunNothingAndShowNoCursor()
    {
        // Arrange.
        AtTick(0);
        _runner.Pause();
        AtTick(10);
        long paused = _runner.ProcessedGenTicks;
        _runner.Resume();
        _scene.GenText = null;

        // Act.
        AtTick(20);

        // Assert.
        paused.ShouldBe(0);
        _runner.ProcessedGenTicks.ShouldBeGreaterThan(0);
        _scene.GenCursorShape.ShouldBe(0);
    }

    [Fact]
    public void AdvanceGen_GivenAHandoffToOut_ShouldStopThePolling()
    {
        // Arrange. A saved character in slot 1 lets the menu continue into OUT.
        var gen = new GenSession(new(Adapter, null), _ => new SaveSlot("Ann", null));
        _scene.Gen = gen;
        AtTick(0);
        Type('b');
        AtTick(4);
        Type('1');

        // Act.
        AtTick(8);
        AtTick(9);

        // Assert.
        _host.OutStarts.ShouldBe(1);
        gen.Screen.ShouldBe(GenScreen.OutHandoff);
    }
}
