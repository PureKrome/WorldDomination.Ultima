using WorldDomination.Ultima.One.PresentationTests.Frames.FrameComposerTests;

namespace WorldDomination.Ultima.One.PresentationTests.Input.InputRouterTests;

public abstract class InputRouterTestsBase : IDisposable
{
    internal const HostModifiers Shift = HostModifiers.Shift, Ctrl = HostModifiers.Control, Alt = HostModifiers.Alt;

    protected readonly DirectoryInfo _scratch = ScratchFolder.Create("u1-presentation-input-");

    public void Dispose() => _scratch.Delete(recursive: true);

    internal static HostKeyEvent K(HostKey key, HostModifiers modifiers = HostModifiers.None) => new(key, modifiers);

    private protected (FakeHost Host, InputRouter Router) Routed(Action<FakeHost>? setup = null)
    {
        var host = new FakeHost();
        setup?.Invoke(host);
        if (host.Out is not null && host.Gen is null)
        {
            host.Gen = SyntheticScenes.Gen(VideoAdapter.Ega, _scratch); // OUT only ever runs under a GEN session.
        }

        return (host, new InputRouter(host));
    }

    internal static OutSession Overworld() => SyntheticScenes.Out(SyntheticScenes.Record(39, 39));

    internal static OutSession ShootingWalker()
    {
        byte[] record = SyntheticScenes.Record(57, 22);
        SyntheticScenes.Word(record, 0x38, 1); // A readied weapon with range.
        SyntheticScenes.Word(record, 0xaa, 2);
        SyntheticScenes.Word(record, 0xc4, 19);
        SyntheticScenes.Word(record, 0xc8, 58);
        SyntheticScenes.Word(record, 0xca, 22);
        SyntheticScenes.Word(record, 0xcc, 1);
        return SyntheticScenes.Out(record);
    }

    private protected (FakeHost Host, InputRouter Router) Dungeon(HostKey? facing = null)
    {
        byte[] record = SyntheticScenes.Record(48, 11);
        SyntheticScenes.Word(record, 0x32, 0);
        var outSession = SyntheticScenes.Out(record);
        outSession.EnterDungeon();
        return Routed(h => h.Out = outSession);
    }

    private protected (FakeHost Host, InputRouter Router) Space()
    {
        var outSession = FrameComposerTestsBase.Shuttle();
        outSession.PendingSpaceDeparture.ShouldNotBeNull();
        return Routed(h => h.Out = outSession);
    }

    private protected (FakeHost Host, InputRouter Router) Mondain(bool intro = false)
    {
        var outSession = FrameComposerTestsBase.TimeMachine();
        var assets = MondainAssets.Load(VideoAdapter.Ega, (_, limit) => new byte[limit]);
        var encounter = MondainSession.StartAt(
            outSession.PendingMondainDeparture.ShouldNotBeNull(), assets.Arena, DateTimeOffset.UnixEpoch);
        return Routed(h =>
        {
            h.Out = outSession;
            h.Mondain = encounter;
            h.MondainIntro = intro ? new MondainIntro(VideoAdapter.Ega) : null;
        });
    }

    internal sealed class FakeHost : IInputHost
    {
        public LauncherSession Launcher { get; init; } = new(VideoAdapter.Ega);

        public GenSession? Gen { get; set; }

        public OutSession? Out { get; set; }

        public MondainSession? Mondain { get; set; }

        public MondainIntro? MondainIntro { get; set; }

        public bool SpaceLoadFailed { get; set; }

        public long? MondainEndingTicks { get; set; }

        public int Skips, Redraws, Advances, OutStarts, GenChanges, PollRestarts, Flashes, EndingRestarts;

        public string? SaveError { get; private set; }

        public void SkipLoading() => Skips++;

        public void AdvanceOut(OutSession session) => Advances++;

        public void Redraw() => Redraws++;

        public void StartOut(GenSession gen, OutHandoff handoff) => OutStarts++;

        public void GenChanged(GenSession gen) => GenChanges++;

        public void ShowOutSaveError(string problem) => SaveError = problem;

        public void RestartMondainPollClock() => PollRestarts++;

        public void StartMondainFlash(MondainSession encounter) => Flashes++;

        public void RestartMondainEndingClock() => EndingRestarts++;
    }
}
