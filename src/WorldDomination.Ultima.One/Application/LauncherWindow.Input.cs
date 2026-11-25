using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

// What the InputRouter asks of the window: the live sessions (held in the scene) and the effects, which run in the GameRunner.
internal sealed partial class LauncherWindow
{
    LauncherSession IInputHost.Launcher => _session;

    GenSession? IInputHost.Gen => _scene.Gen;

    OutSession? IInputHost.Out => _scene.Out;

    MondainSession? IInputHost.Mondain => _scene.Mondain;

    MondainIntro? IInputHost.MondainIntro => _scene.MondainIntro;

    bool IInputHost.SpaceLoadFailed => _scene.SpaceLoadError is not null;

    long? IInputHost.MondainEndingTicks => _runner.MondainEndingTicks;

    void IInputHost.SkipLoading() => _runner.SkipLoading();

    void IInputHost.AdvanceOut(OutSession session) => _runner.AdvanceOut(session);

    void IInputHost.Redraw() => DrawFrame();

    void IInputHost.StartOut(GenSession gen, OutHandoff handoff) => StartOut(gen, handoff);

    void IInputHost.GenChanged(GenSession gen) => UpdateGenTitle(gen);

    void IInputHost.ShowOutSaveError(string problem)
    {
        DrawFrame();
        _dialogs.ShowError("Ultima I - OUT save error", problem);
    }

    void IInputHost.RestartMondainPollClock() => _runner.ResetMondainPollClock();

    void IInputHost.StartMondainFlash(MondainSession encounter) => _runner.StartMondainFlash(encounter);

    void IInputHost.RestartMondainEndingClock() => _runner.RestartMondainEndingClock();
}
