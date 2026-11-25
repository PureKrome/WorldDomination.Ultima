using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.PresentationTests;

/// <summary>GEN key wait (39c5, 413c): cursor frames every three ticks, one key per poll, type-ahead flush, the Yes echo.</summary>
public sealed class GameRunnerGenTests : IDisposable
{
    private const VideoAdapter Adapter = VideoAdapter.Ega;
    private const double TickSeconds = 65_536.0 / 1_193_182;
    private readonly DirectoryInfo _scratch = Directory.CreateTempSubdirectory("u1-presentation-gen-");
    private readonly FakeTime _time = new();
    private readonly Host _host;
    private readonly FrameScene _scene = new(new LauncherSession(Adapter));
    private readonly GameRunner _runner;
    private readonly InputRouter _input;
    private TimeSpan _elapsed;

    public GameRunnerGenTests()
    {
        _host = new Host(this);
        _input = new InputRouter(_host);
        _runner = new GameRunner(_scene.Session, _scene, _time, _host, _input, new PcSpeakerQueue(), (_, size) => new byte[size]);
        _scene.Gen = SyntheticScenes.Gen(Adapter, _scratch);
        _scene.GenText = new GenText(Adapter);
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    private GenSession Gen => _scene.Gen!;

    // Moves the clock to a whole BIOS tick (plus a sliver, so rounding never lands before it) and runs what is due.
    private void AtTick(long tick)
    {
        var target = tick == 0 ? TimeSpan.Zero : TimeSpan.FromSeconds((tick * TickSeconds) + 0.001);
        _time.Advance(target - _elapsed);
        _elapsed = target;
        _runner.Advance();
    }

    private void Type(char key) => _input.PressText(key, HostModifiers.None).ShouldBeTrue();

    private void ToSavePrompt()
    {
        Gen.PressKey('a');
        for (int i = 0; i < 15; i++)
        {
            Gen.PressKey(GenCreation.Right);
        }

        Gen.PressKey(GenCreation.Down);
        for (int i = 0; i < 15; i++)
        {
            Gen.PressKey(GenCreation.Right);
        }

        foreach (char key in " aaaZ\r")
        {
            Gen.PressKey(key);
        }
    }

    [Fact]
    public void Advance_Gen_DrawsTheNextCursorFrameEveryThreeTicks()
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
    public void Advance_Gen_CatchesUpWholePollsAfterALongGap()
    {
        AtTick(0);

        AtTick(9); // Polls at ticks 3, 6 and 9 run: frames 1, 2 and 3.

        _scene.GenCursorShape.ShouldBe(3);
    }

    [Fact]
    public void Advance_Gen_ReadsAKeyAtTheNextPollThenDeliversItOneTickLater()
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
    public void Advance_Gen_DropsTheTypeAheadAfterTheKeyItReads()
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
    public void Advance_Gen_KeepsAKeyTypedAfterThePollThatFlushed()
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
    public void Advance_Gen_TheBiosBufferHoldsFifteenKeys()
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
    public void Advance_Gen_NoCursorWhereThePromptPassesColourZero()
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
    public void Advance_Gen_TheFirstFrameAfterAColourZeroPromptIsBlank()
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
    public void Advance_Gen_ShowsYesBeforeTheCharacterIsWritten()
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
    public void Advance_Gen_ANewSessionRestartsTheClockAndCursor()
    {
        AtTick(0);
        AtTick(4);

        _scene.Gen = SyntheticScenes.Gen(Adapter, _scratch);
        AtTick(5);

        _runner.ProcessedGenTicks.ShouldBe(0);
        _scene.GenCursorShape.ShouldBe(0);
    }

    [Fact]
    public void Advance_Gen_PausedRunsNothingAndWithoutTextThereIsNoCursor()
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
    public void Advance_Gen_AHandoffToOutStopsThePolling()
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

    private sealed class Host(GameRunnerGenTests owner) : IGameHost, IInputHost
    {
        public int Redraws { get; private set; }

        public int Presents { get; private set; }

        public int GenChanges { get; private set; }

        public int OutStarts { get; private set; }

        public LauncherSession Launcher => owner._scene.Session;

        public GenSession? Gen => owner._scene.Gen;

        public OutSession? Out => owner._scene.Out;

        public MondainSession? Mondain => null;

        public MondainIntro? MondainIntro => null;

        public bool SpaceLoadFailed => false;

        public long? MondainEndingTicks => null;

        public void SkipLoading()
        {
        }

        public void AdvanceOut(OutSession session)
        {
        }

        public void Redraw() => Redraws++;

        public void Present() => Presents++;

        public void StartOut(GenSession gen, OutHandoff handoff) => OutStarts++;

        public void GenChanged(GenSession gen) => GenChanges++;

        public void ShowOutSaveError(string problem)
        {
        }

        public void RestartMondainPollClock()
        {
        }

        public void StartMondainFlash(MondainSession encounter)
        {
        }

        public void RestartMondainEndingClock()
        {
        }

        public void SetTitle(string title)
        {
        }

        public byte[] ReadCastleFile(VideoAdapter adapter) => new byte[64_000];

        public void StartGen(GenHandoff handoff)
        {
        }
    }
}
