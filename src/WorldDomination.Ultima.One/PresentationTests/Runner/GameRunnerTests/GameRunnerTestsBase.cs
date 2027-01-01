using WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

namespace WorldDomination.Ultima.One.PresentationTests.Runner.GameRunnerTests;

public abstract class GameRunnerTestsBase : IDisposable
{
    internal const VideoAdapter Adapter = VideoAdapter.Ega;

    protected readonly DirectoryInfo _scratch = ScratchFolder.Create("u1-presentation-runner-");

    private protected readonly FakeTime _time = new();

    private protected readonly Host _host;

    protected readonly LauncherSession _session = new(Adapter);

    protected readonly FrameScene _scene;

    protected readonly GameRunner _runner;

    protected readonly InputRouter _input;

    public GameRunnerTestsBase()
    {
        _scene = new FrameScene(_session);
        _host = new Host(this);
        _input = new InputRouter(_host);
        _runner = new GameRunner(_session, _scene, _time, _host, _input, new PcSpeakerQueue(), (_, size) => new byte[size]);
    }

    public void Dispose() => _scratch.Delete(recursive: true);

    internal static TimeSpan Seconds(double seconds) => TimeSpan.FromSeconds(seconds);

    protected void Step(TimeSpan span)
    {
        _time.Advance(span);
        _runner.Advance();
    }

    protected void StartOut(OutSession session)
    {
        _scene.Gen = SyntheticScenes.Gen(Adapter, _scratch);
        _scene.Out = session;
        _runner.RestartOutClock();
    }

    protected void StepUntil(Func<bool> done, int limit = 600, double step = 0.05)
    {
        for (int i = 0; i < limit && !done(); i++)
        {
            Step(Seconds(step));
        }

        done().ShouldBeTrue();
    }

    // Boards the shuttle and runs the countdown to the start of flight; the flight session is in the scene.
    protected SpaceFlightSession StartFlight()
    {
        StartOut(FrameComposerTestsBase.Shuttle());
        for (int i = 0; i < 400 && _scene.Space is null; i++)
        {
            Step(Seconds(0.5));
        }

        var space = _scene.Space.ShouldNotBeNull();
        space.IsFrontView.ShouldBeFalse();
        return space;
    }

    protected void StartArena()
    {
        StartOut(FrameComposerTestsBase.TimeMachine());
        Step(Seconds(0.1));
        _scene.Mondain.ShouldNotBeNull();
    }

    protected void CompleteIntro()
    {
        var intro = _scene.MondainIntro.ShouldNotBeNull();
        for (int i = 0; i < 20 && !intro.IsComplete; i++)
        {
            _ = intro.Press(' ');
        }

        intro.IsComplete.ShouldBeTrue();
        _runner.ResetMondainPollClock();
    }

    protected void Key(HostKey key) => _input.PressKey(new HostKeyEvent(key)).ShouldBeTrue();

    internal sealed class Host(GameRunnerTestsBase owner) : IGameHost, IInputHost
    {
        public int Redraws { get; private set; }

        public List<bool> Presents { get; } = [];

        public int CastleReads { get; private set; }

        public int GenStarts { get; private set; }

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
