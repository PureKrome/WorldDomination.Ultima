namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

public abstract class GameRunnerGenTestsBase : IDisposable
{
    internal const VideoAdapter Adapter = VideoAdapter.Ega;

    internal const double TickSeconds = 65_536.0 / 1_193_182;

    protected readonly DirectoryInfo _scratch = ScratchFolder.Create("u1-presentation-gen-");

    private protected readonly FakeTime _time = new();

    private protected readonly Host _host;

    protected readonly FrameScene _scene = new(new LauncherSession(Adapter));

    protected readonly GameRunner _runner;

    protected readonly InputRouter _input;

    protected TimeSpan _elapsed;

    public GameRunnerGenTestsBase()
    {
        _host = new Host(this);
        _input = new InputRouter(_host);
        _runner = new GameRunner(_scene.Session, _scene, _time, _host, _input, new PcSpeakerQueue(), (_, size) => new byte[size]);
        _scene.Gen = SyntheticScenes.Gen(Adapter, _scratch);
        _scene.GenText = new GenText(Adapter);
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    protected GenSession Gen => _scene.Gen!;

    // Moves the clock to a whole BIOS tick (plus a sliver, so rounding never lands before it) and runs what is due.
    protected void AtTick(long tick)
    {
        var target = tick == 0 ? TimeSpan.Zero : TimeSpan.FromSeconds((tick * TickSeconds) + 0.001);
        _time.Advance(target - _elapsed);
        _elapsed = target;
        _runner.Advance();
    }

    protected void Type(char key) => _input.PressText(key, HostModifiers.None).ShouldBeTrue();

    protected void ToSavePrompt()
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

    internal sealed class Host(GameRunnerGenTestsBase owner) : IGameHost, IInputHost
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

        public byte[] ReadCastleFile(VideoAdapter adapter) => new byte[64_000];

        public void StartGen(GenHandoff handoff)
        {
        }
    }
}
