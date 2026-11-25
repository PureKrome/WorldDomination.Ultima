using WorldDomination.Ultima.One.Domain.Gen;
using WorldDomination.Ultima.One.Domain.Launcher;
using WorldDomination.Ultima.One.Domain.Mondain;
using WorldDomination.Ultima.One.Domain.Out;
using WorldDomination.Ultima.One.Presentation;

namespace WorldDomination.Ultima.One.Application;

// What the InputRouter asks of the window: the live sessions and the effects that belong to WinForms.
internal sealed partial class LauncherWindow
{
    LauncherSession IInputHost.Launcher => _session;

    GenSession? IInputHost.Gen => _gen;

    OutSession? IInputHost.Out => _out;

    MondainSession? IInputHost.Mondain => _mondain;

    MondainIntro? IInputHost.MondainIntro => _mondainIntro;

    bool IInputHost.SpaceLoadFailed => _spaceLoadError is not null;

    long? IInputHost.MondainEndingTicks => _mondainEndingClock is { } started ? BiosTicksSince(started) : null;

    void IInputHost.SkipLoading() => _loadingSkipped = true;

    void IInputHost.AdvanceOut(OutSession session) => AdvanceOut(session);

    void IInputHost.Redraw() => DrawFrame();

    void IInputHost.StartOut(GenSession gen, OutHandoff handoff) => StartOut(gen, handoff);

    void IInputHost.GenChanged(GenSession gen) => UpdateGenTitle(gen);

    void IInputHost.ShowOutSaveError(string problem)
    {
        DrawFrame();
        MessageBox.Show(
            this,
            problem,
            "Ultima I - OUT save error",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }

    void IInputHost.RestartMondainPollClock() => ResetMondainPollClock();

    void IInputHost.StartMondainFlash(MondainSession encounter) => StartMondainFlash(encounter);

    void IInputHost.RestartMondainEndingClock() => _mondainEndingClock = System.Diagnostics.Stopwatch.GetTimestamp();
}
